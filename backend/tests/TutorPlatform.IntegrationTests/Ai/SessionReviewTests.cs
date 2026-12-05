using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ai;

/// <summary>
/// Đợt 7 — "Tạo bài ôn từ buổi này" (<c>POST /api/ai/session-reviews</c>) với AI giả: chỉ học viên của buổi, chỉ sau giờ
/// học, cần lời giảng hoặc tóm tắt; sinh thẻ rồi quiz từ lời giảng (prompt chứa lời giảng + tóm tắt), lưu như mục ôn tập thường.
/// </summary>
public class SessionReviewTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Api = "/api/ai/session-reviews";

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
        Factory.FakeAi.Reset();
    }

    public override ValueTask DisposeAsync()
    {
        Factory.FakeAi.Reset();
        GC.SuppressFinalize(this);
        return base.DisposeAsync();
    }

    private void MoveTo(DateTimeOffset target)
    {
        var now = Factory.Time.GetUtcNow();
        if (target > now)
        {
            Factory.Time.Advance(target - now);
        }
    }

    private async Task<(BookingSession Session, Guid Student)> LessonAsync()
    {
        var student = await _s.StudentAsync("Học viên Lan");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        MoveTo(session.StartsAt + TimeSpan.FromMinutes(2));
        return (session, student);
    }

    private async Task AddLectureAsync(ClassroomRoomRef room, string text)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = Factory.Time.GetUtcNow();
        db.LectureSegments.Add(
            LectureSegment.Create(room, _s.Tutor.UserId, now, now.AddSeconds(20), text, now)
        );
        await db.SaveChangesAsync(Ct);
    }

    private Task<HttpResponseMessage> PostAsync(Guid session, string token) =>
        _s.SendAsync(HttpMethod.Post, Api, token, new { sessionId = session });

    private async Task<int> StudyItemCountAsync(Guid owner)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.StudyItems.CountAsync(i => i.OwnerId == owner, Ct);
    }

    [Fact]
    public async Task OneToOne_AfterLesson_CardsThenQuiz_FromLectureAndSummary_SavedForStudent()
    {
        var (session, student) = await LessonAsync();
        await AddLectureAsync(
            ClassroomRoomRef.Session(session.Id),
            "Hôm nay ta học biệt thức delta bằng b bình phương trừ bốn ac."
        );

        // Bản tóm tắt tự động của buổi (sau giờ học) cũng là nguồn.
        MoveTo(session.EndsAt.AddMinutes(1));
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.StudyItems.Add(
                StudyItem.Create(
                    student,
                    StudyItemKind.Summary,
                    session.BookingId,
                    [],
                    "Tóm tắt: Toán",
                    """{"keyPoints":["Vi-ét: tổng hai nghiệm bằng âm b chia a"],"terms":[{"term":"Nghiệm kép","meaning":"Hai nghiệm trùng nhau khi delta bằng 0"}],"homework":["Làm bài 5 trang 40"],"citations":[1]}""",
                    "summary@3",
                    "fake",
                    Factory.Time.GetUtcNow()
                )
            );
            await db.SaveChangesAsync(Ct);
        }

        var calls = Factory.FakeAi.CallCount;
        var review = await _s.SendOkAsync(
            HttpMethod.Post,
            Api,
            _s.StudentToken(student),
            new { sessionId = session.Id },
            HttpStatusCode.Created
        );
        (Factory.FakeAi.CallCount - calls).ShouldBeGreaterThanOrEqualTo(2);

        var cards = review.GetProperty("flashcards");
        cards.GetProperty("kind").GetString().ShouldBe("Flashcards");
        cards.GetProperty("title").GetString().ShouldStartWith("Thẻ ôn buổi học");
        cards.GetProperty("flashcards").GetProperty("cards").GetArrayLength().ShouldBeInRange(3, 8);
        var quiz = review.GetProperty("quiz");
        quiz.ValueKind.ShouldBe(JsonValueKind.Object);
        quiz.GetProperty("kind").GetString().ShouldBe("Quiz");
        quiz.GetProperty("quiz").GetProperty("questions").GetArrayLength().ShouldBeInRange(3, 4);
        review.GetProperty("durationMs").GetInt64().ShouldBeGreaterThanOrEqualTo(0);

        // Lượt cuối (quiz) đọc lời giảng + tóm tắt; bài tập về nhà không phải kiến thức để ôn.
        var prompt = Factory.FakeAi.LastMessages![^1].Text;
        prompt.ShouldContain("biệt thức Δ bằng b² trừ bốn ac"); // chuẩn hoá thuật ngữ (Đợt 8)
        prompt.ShouldContain("Vi-ét: tổng hai nghiệm");
        prompt.ShouldContain("Nghiệm kép: Hai nghiệm trùng nhau");
        prompt.ShouldNotContain("Làm bài 5 trang 40");

        // Mở bằng API mục ôn tập sẵn có.
        var id = cards.GetProperty("id").GetGuid();
        var fetched = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/ai/study-items/{id}",
            _s.StudentToken(student)
        );
        fetched.GetProperty("bookingId").GetGuid().ShouldBe(session.BookingId);
        (await StudyItemCountAsync(student)).ShouldBe(3);
    }

    [Fact]
    public async Task Recurring_ReviewOfWeek1_UsesWeek1Summary_NotTheNewerWeek2One()
    {
        // Đợt 9 (code-review): trước đây lấy tóm tắt MỚI NHẤT của booking tạo sau giờ kết thúc ⇒ ôn tuần 1 lấy nhầm tuần 2.
        var student = await _s.StudentAsync("Học viên định kỳ");
        var booking = await _s.BookPaidAsync(student, weeks: 2);
        await _s.ConfirmAsync(booking);
        var sessions = (await _s.BookingAsync(booking)).Sessions.OrderBy(x => x.StartsAt).ToList();
        sessions.Count.ShouldBe(2);

        async Task SummaryAsync(BookingSession session, string point)
        {
            MoveTo(session.EndsAt.AddMinutes(5));
            await using var scope = Factory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.StudyItems.Add(
                StudyItem.Create(
                    student,
                    StudyItemKind.Summary,
                    booking,
                    [],
                    "Tóm tắt: Toán",
                    $$"""{"keyPoints":["{{point}}"],"terms":[],"homework":[],"citations":[1]}""",
                    "summary@3",
                    "fake",
                    Factory.Time.GetUtcNow()
                )
            );
            await db.SaveChangesAsync(Ct);
        }

        MoveTo(sessions[0].StartsAt.AddMinutes(2));
        await AddLectureAsync(
            ClassroomRoomRef.Session(sessions[0].Id),
            "Hôm nay học hệ thức Vi-ét."
        );
        await SummaryAsync(sessions[0], "Tuần 1: hệ thức Vi-ét");
        await SummaryAsync(sessions[1], "Tuần 2: hệ phương trình bậc nhất");

        await _s.SendOkAsync(
            HttpMethod.Post,
            Api,
            _s.StudentToken(student),
            new { sessionId = sessions[0].Id },
            HttpStatusCode.Created
        );

        var prompt = Factory.FakeAi.LastMessages![^1].Text;
        prompt.ShouldContain("Tuần 1: hệ thức Vi-ét");
        prompt.ShouldNotContain("Tuần 2");
    }

    [Fact]
    public async Task Rules_NotEnded409_NoLecture400_TutorAndOutsider_NotFoundOrForbidden()
    {
        var (session, student) = await LessonAsync();

        // Chưa hết giờ.
        await PaymentScenario.ShouldBeProblemAsync(
            await PostAsync(session.Id, _s.StudentToken(student)),
            HttpStatusCode.Conflict,
            "ai.review_not_ended"
        );

        // Hết giờ nhưng chưa có lời giảng/tóm tắt (ghi chú hay bảng trắng không đủ).
        MoveTo(session.EndsAt.AddMinutes(1));
        var calls = Factory.FakeAi.CallCount;
        await PaymentScenario.ShouldBeProblemAsync(
            await PostAsync(session.Id, _s.StudentToken(student)),
            HttpStatusCode.BadRequest,
            "ai.review_no_lecture"
        );
        Factory.FakeAi.CallCount.ShouldBe(calls);

        // Người ngoài: như không tồn tại (IDOR). Gia sư: route chỉ cho học viên.
        var outsider = await _s.StudentAsync("Người ngoài");
        await PaymentScenario.ShouldBeProblemAsync(
            await PostAsync(session.Id, _s.StudentToken(outsider)),
            HttpStatusCode.NotFound,
            "classroom.session_not_found"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await PostAsync(session.Id, _s.TutorToken()),
            HttpStatusCode.Forbidden
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await PostAsync(Guid.Empty, _s.StudentToken(student)),
            HttpStatusCode.BadRequest
        );
        (await StudyItemCountAsync(student)).ShouldBe(0);
    }

    [Fact]
    public async Task QuizFails_CardsStillReturned_QuizNull()
    {
        var (session, student) = await LessonAsync();
        await AddLectureAsync(
            ClassroomRoomRef.Session(session.Id),
            "Đạo hàm của x mũ n bằng n nhân x mũ n trừ một."
        );
        MoveTo(session.EndsAt.AddMinutes(1));

        // Lượt thẻ dùng câu trả lời mặc định; mọi lượt quiz trả JSON sai schema ⇒ quiz null.
        var deck = JsonSerializer.Serialize(
            new
            {
                cards = Enumerable
                    .Range(1, 8)
                    .Select(i => new { front = $"Đạo hàm của x^{i + 1}?", back = $"{i + 1}x^{i}" }),
            },
            Web
        );
        Factory.FakeAi.EnqueueReplies(deck);
        Factory.FakeAi.Reply = "{\"questions\": []}";

        var review = await _s.SendOkAsync(
            HttpMethod.Post,
            Api,
            _s.StudentToken(student),
            new { sessionId = session.Id },
            HttpStatusCode.Created
        );
        review
            .GetProperty("flashcards")
            .GetProperty("flashcards")
            .GetProperty("cards")
            .GetArrayLength()
            .ShouldBe(8);
        review.GetProperty("quiz").ValueKind.ShouldBe(JsonValueKind.Null);
        (await StudyItemCountAsync(student)).ShouldBe(1);
    }

    [Fact]
    public async Task GroupClass_EnrolledStudentGetsReview_FromGroupLecture()
    {
        var group = await _s.SendOkAsync(
            HttpMethod.Post,
            "/api/group-classes",
            _s.TutorToken(),
            new
            {
                title = "Ôn tập hệ thức Vi-ét",
                description = "Lớp nhóm nhỏ",
                subjectId = _s.MathId,
                startsAt = _s.Start(),
                durationMinutes = 60,
                capacity = 3,
                pricePerStudent = 100_000m,
            },
            HttpStatusCode.Created
        );
        var id = group.GetProperty("id").GetGuid();
        var student = await _s.StudentAsync("Học viên nhóm");
        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/group-classes/{id}/enroll",
                _s.StudentToken(student)
            )
        );
        var endsAt = group.GetProperty("endsAt").GetDateTimeOffset();
        MoveTo(group.GetProperty("startsAt").GetDateTimeOffset().AddMinutes(2));
        await AddLectureAsync(
            ClassroomRoomRef.Group(id),
            "Tổng hai nghiệm bằng trừ b chia a, tích hai nghiệm bằng c chia a."
        );
        MoveTo(endsAt.AddMinutes(1));

        var review = await _s.SendOkAsync(
            HttpMethod.Post,
            Api,
            _s.StudentToken(student),
            new { sessionId = id },
            HttpStatusCode.Created
        );
        review
            .GetProperty("flashcards")
            .GetProperty("title")
            .GetString()!
            .ShouldContain("Ôn tập hệ thức Vi-ét");
        Factory.FakeAi.LastMessages![^1].Text.ShouldContain("tích hai nghiệm bằng c chia a");

        // Học viên không giữ chỗ ⇒ 404.
        var other = await _s.StudentAsync("Không ghi danh");
        await PaymentScenario.ShouldBeProblemAsync(
            await PostAsync(id, _s.StudentToken(other)),
            HttpStatusCode.NotFound,
            "classroom.session_not_found"
        );
    }
}
