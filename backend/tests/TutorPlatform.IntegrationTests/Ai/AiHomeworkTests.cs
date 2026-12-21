using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Fake;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ai;

/// <summary>
/// Chụp bài tập → gợi ý từng bước (Đợt 4) với bộ đọc ảnh và model giả: đọc ảnh JPG/PNG (nhận dạng theo byte, không tin
/// Content-Type), không lưu file, 503 khi thiếu model thị giác (hoàn lượt), ảnh không có đề, gợi ý dạng bước + đáp án riêng,
/// kiểm duyệt, phân quyền.
/// </summary>
public class AiHomeworkTests(ApiFactory factory) : AiTestBase(factory)
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, (byte)'J', (byte)'F'];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0];

    private static Task<HttpResponseMessage> ReadPhotoAsync(
        HttpClient client,
        byte[]? bytes,
        string contentType = "image/jpeg"
    )
    {
        // Trường phụ để form không rỗng (form rỗng bị framework từ chối trước handler).
        var form = new MultipartFormDataContent { { new StringContent("x"), "ghiChu" } };
        if (bytes is not null)
        {
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(file, "image", "bai-tap.jpg");
        }

        return client.PostAsync("/api/ai/homework/read", form, Ct);
    }

    private static Task<HttpResponseMessage> HintsAsync(HttpClient client, string? problem) =>
        client.PostAsJsonAsync("/api/ai/homework/hints", new { problem }, Ct);

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, text);
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    private static async Task ShouldBeProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code
    )
    {
        var text = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(status, text);
        using var json = JsonDocument.Parse(text);
        json.RootElement.GetProperty("code").GetString().ShouldBe(code, text);
    }

    private async Task<AiQuotaDto> QuotaAsync(Guid userId)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AiQuotaService>()
            .GetAsync(userId, Ct);
    }

    [Fact]
    public async Task ReadPhoto_Jpeg_ReturnsCleanedProblem_ChargesTranscribe_WritesNoFile()
    {
        Factory.FakeAi.ImageText = "```\nBài 3. Giải phương trình:\n\n$2x^2 - 7x + 3 = 0$\n```";
        using var student = await NewUserAsync();
        var before = Directory.Exists(Factory.UploadRoot)
            ? Directory.GetFiles(Factory.UploadRoot, "*", SearchOption.AllDirectories).Length
            : 0;

        using var response = await ReadPhotoAsync(student.Client, Jpeg);

        var json = await JsonAsync(response);
        json.GetProperty("problem")
            .GetString()
            .ShouldBe("Bài 3. Giải phương trình:\n$2x^2 - 7x + 3 = 0$");
        json.GetProperty("durationMs").GetInt64().ShouldBeGreaterThanOrEqualTo(0);
        Factory.FakeAi.ImageCalls.ShouldBe(1);
        var quota = await QuotaAsync(student.Id);
        quota.TranscribeRemaining.ShouldBe(quota.TranscribeLimit - 1);
        var after = Directory.Exists(Factory.UploadRoot)
            ? Directory.GetFiles(Factory.UploadRoot, "*", SearchOption.AllDirectories).Length
            : 0;
        after.ShouldBe(before);
    }

    [Fact]
    public async Task ReadPhoto_SniffsBytes_NotContentType()
    {
        using var student = await NewUserAsync();

        using var png = await ReadPhotoAsync(student.Client, Png, "application/octet-stream");
        using var fakeJpeg = await ReadPhotoAsync(
            student.Client,
            "<svg onload=alert(1)>"u8.ToArray(),
            "image/jpeg"
        );
        using var empty = await ReadPhotoAsync(student.Client, null);

        png.StatusCode.ShouldBe(HttpStatusCode.OK);
        await ShouldBeProblemAsync(fakeJpeg, HttpStatusCode.BadRequest, "ai.image_invalid");
        await ShouldBeProblemAsync(empty, HttpStatusCode.BadRequest, "ai.image_invalid");
        Factory.FakeAi.ImageCalls.ShouldBe(1);
    }

    [Fact]
    public async Task ReadPhoto_VisionModelMissing_Returns503_AndRefundsQuota()
    {
        Factory.FakeAi.ImageError = AiErrors.VisionUnavailable;
        using var student = await NewUserAsync();

        using var response = await ReadPhotoAsync(student.Client, Jpeg);

        await ShouldBeProblemAsync(
            response,
            HttpStatusCode.ServiceUnavailable,
            "ai.vision_unavailable"
        );
        var quota = await QuotaAsync(student.Id);
        quota.TranscribeRemaining.ShouldBe(quota.TranscribeLimit);
    }

    [Fact]
    public async Task ReadPhoto_NoProblemInImage_Returns400()
    {
        Factory.FakeAi.ImageText = "KHONG_CO_DE";
        using var student = await NewUserAsync();

        using var response = await ReadPhotoAsync(student.Client, Jpeg);

        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "ai.homework_no_problem");
    }

    [Fact]
    public async Task Hints_ReturnsOrderedSteps_AndSeparateAnswer_ProblemSentAsData()
    {
        using var student = await NewUserAsync();

        using var response = await HintsAsync(
            student.Client,
            "Giải phương trình $2x^2 - 7x + 3 = 0$"
        );

        var json = await JsonAsync(response);
        var steps = json.GetProperty("steps");
        steps.GetArrayLength().ShouldBe(3);
        json.GetProperty("requirements").GetArrayLength().ShouldBe(2);
        steps[0].GetProperty("title").GetString().ShouldBe("Xác định hệ số");
        steps[1].GetProperty("hint").GetString()!.ShouldContain(@"\Delta");
        json.GetProperty("answer").GetString()!.ShouldContain("x_1 = 3");
        json.GetProperty("problem").GetString().ShouldBe("Giải phương trình $2x^2 - 7x + 3 = 0$");
        var messages = Factory.FakeAi.LastMessages!;
        messages[0].Text.ShouldContain("Gợi ý tiếp");
        messages[1].Text.ShouldContain("<de_bai>");
        // Đợt 6–7: ba lượt (lập mô hình → máy giải → đối chiếu đề → viết gợi ý); đáp án của bản giả có đủ nghiệm 3 và 1/2 nên giữ nguyên.
        json.GetProperty("answerChecked").GetBoolean().ShouldBeTrue();
        Factory.FakeAi.CallCount.ShouldBe(3);
        messages[1].Text.ShouldContain("<ket_qua_may_tinh>");
        messages[1].Text.ShouldContain("x = 1/2 hoặc x = 3");
        // Mặc định (AI:Homework:FastDemo tắt): không đổi model, client dùng AI:ChatModel.
        Factory.FakeAi.LastOptions.ShouldNotBeNull().ModelId.ShouldBeNull();
        var quota = await QuotaAsync(student.Id);
        quota.GenerateRemaining.ShouldBe(quota.GenerateLimit - 1);
    }

    /// <summary>
    /// Đợt 5 — chế độ demo nhanh: <c>AI:Homework:FastDemo</c> (chỉ Ollama) đặt <see cref="AiSettings.HomeworkHintsModel"/>.
    /// Provider Fake bỏ qua cờ, nên host riêng đặt thẳng giá trị đó để kiểm đường nối endpoint → handler → client:
    /// gợi ý dùng model nhanh, chat vẫn dùng model mặc định.
    /// </summary>
    [Fact]
    public async Task Hints_WithProgressId_ReportsDone_OnlyToOwner()
    {
        using var student = await NewUserAsync();
        using var other = await NewUserAsync();
        var progressId = Guid.NewGuid();

        using var hints = await student.Client.PostAsJsonAsync(
            "/api/ai/homework/hints",
            new { problem = "Giải phương trình $2x^2 - 7x + 3 = 0$", progressId },
            Ct
        );
        hints.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var mine = await student.Client.GetAsync(
            $"/api/ai/homework/hints/progress/{progressId}",
            Ct
        );
        var json = await JsonAsync(mine);
        json.GetProperty("stage").GetString().ShouldBe("Done");
        json.GetProperty("fastMode").GetBoolean().ShouldBeFalse();
        json.GetProperty("elapsedMs").GetInt64().ShouldBeGreaterThanOrEqualTo(0);

        // Người khác đoán được id vẫn không đọc được (chống IDOR); id lạ cũng 404.
        using var theirs = await other.Client.GetAsync(
            $"/api/ai/homework/hints/progress/{progressId}",
            Ct
        );
        await ShouldBeProblemAsync(
            theirs,
            HttpStatusCode.NotFound,
            "ai.homework_progress_not_found"
        );
        using var unknown = await student.Client.GetAsync(
            $"/api/ai/homework/hints/progress/{Guid.NewGuid()}",
            Ct
        );
        await ShouldBeProblemAsync(
            unknown,
            HttpStatusCode.NotFound,
            "ai.homework_progress_not_found"
        );
    }

    [Fact]
    public async Task Hints_FastDemoModel_UsedForHintsOnly()
    {
        using var host = Factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(services =>
            {
                services.RemoveAll<AiSettings>();
                services.AddSingleton(sp =>
                    sp.GetRequiredService<IOptions<AiOptions>>().Value.ToSettings() with
                    {
                        HomeworkHintsModel = "qwen2.5:3b-instruct",
                    }
                );
            })
        );
        var fake = host.Services.GetRequiredService<FakeAiBehavior>();
        using var student = await NewUserAsync();
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = student
            .Client
            .DefaultRequestHeaders
            .Authorization;

        using var hints = await HintsAsync(client, "Giải phương trình $2x^2 - 7x + 3 = 0$");

        (await JsonAsync(hints)).GetProperty("steps").GetArrayLength().ShouldBe(3);
        fake.LastOptions.ShouldNotBeNull().ModelId.ShouldBe("qwen2.5:3b-instruct");
        // Đợt 10: tiến trình báo đúng chế độ để app ước lượng thời gian của 3B.
        var progressId = Guid.NewGuid();
        using var tracked = await client.PostAsJsonAsync(
            "/api/ai/homework/hints",
            new { problem = "Giải phương trình $x + 1 = 2$", progressId },
            Ct
        );
        tracked.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var progress = await client.GetAsync(
            $"/api/ai/homework/hints/progress/{progressId}",
            Ct
        );
        (await JsonAsync(progress)).GetProperty("fastMode").GetBoolean().ShouldBeTrue();

        var conversation = await CreateConversationAsync(client);
        var events = await AskAsync(client, conversation, "Xin chào");
        events[^1].Name.ShouldBe("done");
        await WaitForMessagesAsync(conversation, 2);
        fake.LastOptions.ShouldNotBeNull().ModelId.ShouldBeNull();
    }

    /// <summary>Đợt 6: model chép sai số ở đáp án ⇒ API trả đáp án dựng từ số máy tính đã thế lại kiểm tra, vẫn tính một lượt hạn mức.</summary>
    [Fact]
    public async Task Hints_WrongModelAnswer_ReplacedByComputedAnswer()
    {
        using var student = await NewUserAsync();
        Factory.FakeAi.EnqueueReplies(
            """{"kind":"equations","unknowns":[{"name":"x","meaning":"chiều rộng (cm)","condition":"positive"}],"equations":["2*(x + x + 3) = 30"],"results":[{"label":"Diện tích hình chữ nhật","expression":"x*(x + 3)","unit":"cm²"}]}""",
            """{"checks":[{"fact":"chu vi 30 cm","check":"2*(6 + 9) = 30"},{"fact":"chiều dài hơn chiều rộng 3 cm","check":"9 - 6 = 3"}],"asked_matches":true}""",
            """{"requirements":["Tính diện tích"],"steps":[{"title":"Đặt ẩn","hint":"Gọi chiều rộng là $x$ (cm)."},{"title":"Lập phương trình","hint":"Chu vi viết theo $x$ thế nào?"}],"answer":"Diện tích là 40 cm²."}"""
        );

        using var response = await HintsAsync(
            student.Client,
            "Một hình chữ nhật có chu vi 30 cm, chiều dài hơn chiều rộng 3 cm. Tính diện tích."
        );

        var json = await JsonAsync(response);
        json.GetProperty("answerChecked").GetBoolean().ShouldBeTrue();
        var answer = json.GetProperty("answer").GetString()!;
        answer.ShouldStartWith("Diện tích hình chữ nhật: $54$ cm².");
        answer.ShouldNotContain("40");
        var quota = await QuotaAsync(student.Id);
        quota.GenerateRemaining.ShouldBe(quota.GenerateLimit - 1);
    }

    /// <summary>
    /// Đợt 7 — lỗ hổng "lập sai phương trình mà vẫn báo đã kiểm": model đọc ngược "dài hơn rộng 3" thành rộng hơn dài; máy giải
    /// đúng hệ sai. Lượt đối chiếu thế số theo đúng câu đề ⇒ máy chấm sai ⇒ answerChecked=false (app: "Em hãy tự kiểm tra lại").
    /// </summary>
    [Fact]
    public async Task Hints_EquationContradictsStatement_NotMarkedChecked()
    {
        using var student = await NewUserAsync();
        Factory.FakeAi.EnqueueReplies(
            """{"kind":"equations","unknowns":[{"name":"x","meaning":"chiều dài (cm)","condition":"positive"}],"equations":["2*(x + x + 3) = 30"],"results":[{"label":"Chiều dài","expression":"x","unit":"cm"}]}""",
            """{"checks":[{"fact":"chu vi 30 cm","check":"2*(6 + 9) = 30"},{"fact":"chiều dài hơn chiều rộng 3 cm","check":"6 - 9 = 3"}],"asked_matches":true}""",
            """{"requirements":["Tính chiều dài"],"steps":[{"title":"Đặt ẩn","hint":"Gọi chiều dài là $x$ (cm)."},{"title":"Lập phương trình","hint":"Chu vi viết theo $x$ thế nào?"}],"answer":"Chiều dài là 6 cm."}"""
        );

        using var response = await HintsAsync(
            student.Client,
            "Một hình chữ nhật có chu vi 30 cm, chiều dài hơn chiều rộng 3 cm. Tính chiều dài."
        );

        var json = await JsonAsync(response);
        json.GetProperty("answerChecked").GetBoolean().ShouldBeFalse();
        Factory.FakeAi.CallCount.ShouldBe(3);
    }

    /// <summary>Đề không ra số (lập mô hình trả "other") ⇒ vẫn có gợi ý nhưng answerChecked=false để app nhắc tự kiểm tra.</summary>
    [Fact]
    public async Task Hints_NonNumericProblem_Unchecked()
    {
        using var student = await NewUserAsync();
        Factory.FakeAi.EnqueueReplies(
            """{"kind":"other","unknowns":[],"equations":[],"results":[]}"""
        );

        using var response = await HintsAsync(student.Client, "Chứng minh tam giác ABC cân tại A.");

        var json = await JsonAsync(response);
        json.GetProperty("answerChecked").GetBoolean().ShouldBeFalse();
        json.GetProperty("steps").GetArrayLength().ShouldBe(3);
        Factory.FakeAi.LastMessages![1].Text.ShouldNotContain("<ket_qua_may_tinh>");
    }

    [Fact]
    public async Task Hints_ValidatesLength_AndModeration_BeforeCallingModel()
    {
        using var student = await NewUserAsync();

        using var shortProblem = await HintsAsync(student.Client, "  x=1 ");
        using var longProblem = await HintsAsync(student.Client, new string('a', 2001));

        await ShouldBeProblemAsync(
            shortProblem,
            HttpStatusCode.BadRequest,
            "ai.homework_problem_invalid"
        );
        await ShouldBeProblemAsync(
            longProblem,
            HttpStatusCode.BadRequest,
            "ai.homework_problem_invalid"
        );
        Factory.FakeAi.CallCount.ShouldBe(0);
    }

    [Fact]
    public async Task Homework_TutorAllowed_AdminForbidden_AnonymousUnauthorized()
    {
        using var tutor = await NewUserAsync("Tutor");
        using var admin = await NewUserAsync("Admin");
        using var anonymous = Factory.CreateClient();

        using var ok = await HintsAsync(tutor.Client, "Tính đạo hàm của $y = 3x^4$");
        using var forbidden = await ReadPhotoAsync(admin.Client, Jpeg);
        using var unauthorized = await HintsAsync(anonymous, "Tính đạo hàm của $y = 3x^4$");

        ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        unauthorized.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
