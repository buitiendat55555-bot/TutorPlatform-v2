using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TutorPlatform.Domain.QuizBattle;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Persistence.Seeding;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.QuizBattle;

/// <summary>Admin CRUD ngân hàng câu hỏi và seed câu hỏi mẫu (idempotent, đủ số lượng, hợp lệ).</summary>
public class QuizBattleAdminAndSeedTests(ApiFactory factory) : QuizBattleTestBase(factory)
{
    private static readonly System.Globalization.CultureInfo Inv = System
        .Globalization
        .CultureInfo
        .InvariantCulture;

    private string AdminToken => Factory.TokenFor(Guid.CreateVersion7(), Roles.Admin);

    private static object Body(
        string text = "Thủ đô của Pháp là gì?",
        string subject = "dia-ly",
        string[]? options = null,
        int correct = 1,
        bool? isActive = null
    ) =>
        new
        {
            subjectKey = subject,
            gradeLevelKey = "thcs",
            text,
            options = options ?? ["Lyon", "Paris", "Nice", "Marseille"],
            correctIndex = correct,
            explanation = "Paris là thủ đô nước Pháp.",
            isActive,
        };

    // ---------- Admin CRUD ----------

    [Fact]
    public async Task Create_ReturnsFullQuestion_WithCorrectAnswerForAdmin()
    {
        using var response = await SendAsync(HttpMethod.Post, AdminRest, AdminToken, Body());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var json = await ReadAsync(response);
        json.GetProperty("subjectKey").GetString().ShouldBe("dia-ly");
        json.GetProperty("correctIndex").GetInt32().ShouldBe(1);
        json.GetProperty("options").GetArrayLength().ShouldBe(4);
        json.GetProperty("isActive").GetBoolean().ShouldBeTrue();
        response
            .Headers.Location!.ToString()
            .ShouldEndWith(json.GetProperty("id").GetGuid().ToString());
    }

    [Fact]
    public async Task Create_DuplicateText_Returns409()
    {
        await OkOrCreatedAsync(Body());

        var code = await ErrorCodeAsync(
            HttpMethod.Post,
            AdminRest,
            AdminToken,
            HttpStatusCode.Conflict,
            Body(subject: "lich-su")
        );

        code.ShouldBe("quiz_battle.question_duplicate");
    }

    private static readonly string[] FourOptions = ["a", "b", "c", "d"];

    public static TheoryData<string> InvalidCases =>
        [
            "ít hơn 4 lựa chọn",
            "nhiều hơn 4 lựa chọn",
            "đáp án ngoài 0-3",
            "đáp án âm",
            "thiếu đáp án",
            "lựa chọn trùng",
            "thiếu nội dung",
            "thiếu giải thích",
            "môn sai dạng",
        ];

    private static object InvalidBody(string name) =>
        name switch
        {
            "ít hơn 4 lựa chọn" => new
            {
                subjectKey = "toan",
                text = "Q?",
                options = new[] { "a", "b", "c" },
                correctIndex = 0,
                explanation = "e",
            },
            "nhiều hơn 4 lựa chọn" => new
            {
                subjectKey = "toan",
                text = "Q?",
                options = new[] { "a", "b", "c", "d", "e" },
                correctIndex = 0,
                explanation = "e",
            },
            "đáp án ngoài 0-3" => new
            {
                subjectKey = "toan",
                text = "Q?",
                options = FourOptions,
                correctIndex = 4,
                explanation = "e",
            },
            "đáp án âm" => new
            {
                subjectKey = "toan",
                text = "Q?",
                options = FourOptions,
                correctIndex = -1,
                explanation = "e",
            },
            "thiếu đáp án" => new
            {
                subjectKey = "toan",
                text = "Q?",
                options = FourOptions,
                explanation = "e",
            },
            "lựa chọn trùng" => new
            {
                subjectKey = "toan",
                text = "Q?",
                options = new[] { "a", "A", "c", "d" },
                correctIndex = 0,
                explanation = "e",
            },
            "thiếu nội dung" => new
            {
                subjectKey = "toan",
                text = "",
                options = FourOptions,
                correctIndex = 0,
                explanation = "e",
            },
            "thiếu giải thích" => new
            {
                subjectKey = "toan",
                text = "Q?",
                options = FourOptions,
                correctIndex = 0,
                explanation = "",
            },
            _ => new
            {
                subjectKey = "Toán học",
                text = "Q?",
                options = FourOptions,
                correctIndex = 0,
                explanation = "e",
            },
        };

    [Theory]
    [MemberData(nameof(InvalidCases))]
    public async Task Create_Invalid_Returns400(string name)
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            AdminRest,
            AdminToken,
            InvalidBody(name)
        );

        response.StatusCode.ShouldBe(
            HttpStatusCode.BadRequest,
            await response.Content.ReadAsStringAsync(Ct)
        );
        (await WithDbAsync(db => db.QuizBattleQuestions.CountAsync(Ct))).ShouldBe(0);
    }

    [Fact]
    public async Task List_FiltersBySubjectAndActive_AndPaginates()
    {
        await OkOrCreatedAsync(Body("Câu A?", "toan"));
        await OkOrCreatedAsync(Body("Câu B?", "toan"));
        var inactive = await OkOrCreatedAsync(Body("Câu C?", "toan", isActive: false));
        await OkOrCreatedAsync(Body("Câu D?", "ngu-van"));

        var toan = await OkAsync(HttpMethod.Get, $"{AdminRest}?subjectKey=toan", AdminToken);
        var off = await OkAsync(HttpMethod.Get, $"{AdminRest}?isActive=false", AdminToken);
        var paged = await OkAsync(HttpMethod.Get, $"{AdminRest}?page=2&pageSize=3", AdminToken);

        toan.GetProperty("totalCount").GetInt32().ShouldBe(3);
        off.GetProperty("items")
            .EnumerateArray()
            .Single()
            .GetProperty("id")
            .GetGuid()
            .ShouldBe(inactive.GetProperty("id").GetGuid());
        paged.GetProperty("items").GetArrayLength().ShouldBe(1);
        paged.GetProperty("totalCount").GetInt32().ShouldBe(4);
    }

    [Fact]
    public async Task Update_ChangesContent_AndCanReactivate_Duplicate409_Unknown404()
    {
        var a = await OkOrCreatedAsync(Body("Câu A?"));
        await OkOrCreatedAsync(Body("Câu B?"));
        var id = a.GetProperty("id").GetGuid();

        var updated = await OkAsync(
            HttpMethod.Put,
            $"{AdminRest}/{id}",
            AdminToken,
            Body("Câu A sửa?", correct: 3, isActive: false)
        );

        updated.GetProperty("text").GetString().ShouldBe("Câu A sửa?");
        updated.GetProperty("correctIndex").GetInt32().ShouldBe(3);
        updated.GetProperty("isActive").GetBoolean().ShouldBeFalse();
        var back = await OkAsync(
            HttpMethod.Put,
            $"{AdminRest}/{id}",
            AdminToken,
            Body("Câu A sửa?", correct: 3, isActive: true)
        );
        back.GetProperty("isActive").GetBoolean().ShouldBeTrue();
        var kept = await OkAsync(
            HttpMethod.Put,
            $"{AdminRest}/{id}",
            AdminToken,
            Body("Câu A sửa?", correct: 3)
        );
        kept.GetProperty("isActive").GetBoolean().ShouldBeTrue();
        (
            await ErrorCodeAsync(
                HttpMethod.Put,
                $"{AdminRest}/{id}",
                AdminToken,
                HttpStatusCode.Conflict,
                Body("Câu B?")
            )
        ).ShouldBe("quiz_battle.question_duplicate");
        (
            await ErrorCodeAsync(
                HttpMethod.Put,
                $"{AdminRest}/{Guid.CreateVersion7()}",
                AdminToken,
                HttpStatusCode.NotFound,
                Body()
            )
        ).ShouldBe("quiz_battle.question_not_found");
    }

    [Fact]
    public async Task Deactivate_RemovesQuestionFromPlay_ButKeepsRow()
    {
        await Factory.SeedReferenceDataAsync();
        var student = await StudentAsync();
        var before = await OkAsync(HttpMethod.Get, $"{Rest}/subjects", student.Token);
        var count = before
            .EnumerateArray()
            .Single(s => s.GetProperty("key").GetString() == "toan")
            .GetProperty("questionCount")
            .GetInt32();
        var someToan = await WithDbAsync(db =>
            db.QuizBattleQuestions.Where(q => q.SubjectKey == "toan")
                .Select(q => q.Id)
                .FirstAsync(Ct)
        );

        var deactivated = await OkAsync(
            HttpMethod.Post,
            $"{AdminRest}/{someToan}/deactivate",
            AdminToken
        );

        deactivated.GetProperty("isActive").GetBoolean().ShouldBeFalse();
        var after = await OkAsync(HttpMethod.Get, $"{Rest}/subjects", student.Token);
        after
            .EnumerateArray()
            .Single(s => s.GetProperty("key").GetString() == "toan")
            .GetProperty("questionCount")
            .GetInt32()
            .ShouldBe(count - 1);
        (
            await WithDbAsync(db => db.QuizBattleQuestions.CountAsync(q => q.Id == someToan, Ct))
        ).ShouldBe(1);
        (
            await ErrorCodeAsync(
                HttpMethod.Post,
                $"{AdminRest}/{Guid.CreateVersion7()}/deactivate",
                AdminToken,
                HttpStatusCode.NotFound
            )
        ).ShouldBe("quiz_battle.question_not_found");
    }

    private async Task<JsonElement> OkOrCreatedAsync(object body)
    {
        using var response = await SendAsync(HttpMethod.Post, AdminRest, AdminToken, body);
        response.StatusCode.ShouldBe(
            HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync(Ct)
        );
        return await ReadAsync(response);
    }

    // ---------- Seed ----------

    [Fact]
    public async Task Seed_IsIdempotent_AndDoesNotOverwriteAdminEdits()
    {
        await Factory.SeedReferenceDataAsync();
        var first = await WithDbAsync(db => db.QuizBattleQuestions.CountAsync(Ct));
        var edited = await WithDbAsync(async db =>
        {
            var q = await db.QuizBattleQuestions.FirstAsync(Ct);
            q.Deactivate();
            await db.SaveChangesAsync(Ct);
            return q.Id;
        });

        await Factory.SeedReferenceDataAsync();
        await Factory.SeedReferenceDataAsync();

        (await WithDbAsync(db => db.QuizBattleQuestions.CountAsync(Ct))).ShouldBe(first);
        first.ShouldBe(QuizBattleSeedData.Questions.Count);
        (
            await WithDbAsync(db => db.QuizBattleQuestions.SingleAsync(q => q.Id == edited, Ct))
        ).IsActive.ShouldBeFalse();
    }

    [Fact]
    public void SeedData_HasAtLeast40Questions_AllWellFormed_NoDuplicates()
    {
        var questions = QuizBattleSeedData.Questions;

        questions.Count.ShouldBeGreaterThanOrEqualTo(40);
        questions.Select(q => q.Text).Distinct().Count().ShouldBe(questions.Count);
        var subjects = SeedData.Subjects.Select(s => s.Slug).ToHashSet();
        foreach (var q in questions)
        {
            // Đi qua chính bất biến miền: 4 lựa chọn khác nhau, đáp án 0-3, độ dài.
            var entity = QuizBattleQuestion.Create(
                q.SubjectKey,
                q.GradeLevelKey,
                q.Text,
                q.Options,
                q.CorrectIndex,
                q.Explanation
            );
            entity.Options.Length.ShouldBe(4);
            subjects.ShouldContain(q.SubjectKey, q.Text);
        }

        // Có đủ môn lớn để chơi theo môn (mỗi môn ≥ 5 câu).
        foreach (var subject in new[] { "toan", "tieng-anh", "vat-ly", "hoa-hoc", "ngu-van" })
        {
            questions.Count(q => q.SubjectKey == subject).ShouldBeGreaterThanOrEqualTo(5, subject);
        }
    }

    [Fact]
    public void SeedData_SpotCheckedAnswers_AreCorrect()
    {
        // Kiểm lại vài đáp án bằng tính toán độc lập với dữ liệu seed.
        string Answer(string startsWith)
        {
            var q = QuizBattleSeedData.Questions.Single(x =>
                x.Text.StartsWith(startsWith, StringComparison.Ordinal)
            );
            return q.Options[q.CorrectIndex];
        }

        Answer("Giá trị của phép tính 7 × 8").ShouldBe((7 * 8).ToString(Inv));
        Answer("Phương trình 2x + 6 = 14").ShouldBe("x = " + ((14 - 6) / 2));
        Answer("Giá trị của biểu thức 3² + 4²").ShouldBe((3 * 3 + 4 * 4).ToString(Inv));
        Answer("Căn bậc hai số học của 144").ShouldBe(((int)Math.Sqrt(144)).ToString(Inv));
        Answer("Tam giác vuông có hai cạnh góc vuông dài 3 cm và 4 cm")
            .ShouldBe(((int)Math.Sqrt(3 * 3 + 4 * 4)) + " cm");
        Answer("Diện tích hình tròn bán kính 3 cm")
            .ShouldBe(
                (3.14 * 9)
                    .ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                    .Replace('.', ',') + " cm²"
            );
        Answer("Công thức hoá học của nước").ShouldBe("H₂O");
        Answer("Muối ăn có công thức hoá học").ShouldBe("NaCl");
        Answer("Chiến dịch Điện Biên Phủ kết thúc").ShouldBe("1954");
        Answer("Chiến dịch Hồ Chí Minh toàn thắng").ShouldBe("1975");
        Answer("Tác giả của tác phẩm \"Truyện Kiều\"").ShouldBe("Nguyễn Du");
    }
}
