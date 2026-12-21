using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ai;

/// <summary>
/// Chuyển giọng nói (GĐ7 Task 6) với <c>ISpeechToText</c> giả: nhận WAV 16 kHz mono PCM16, không lưu âm thanh, 503 khi thiếu model,
/// kiểm tiêu đề, phân quyền (Admin 403), hạn mức transcribe, status báo <c>speech</c>.
/// </summary>
public class AiSpeechTests(ApiFactory factory) : AiTestBase(factory)
{
    private static MultipartFormDataContent Form(byte[]? bytes, string fileName = "cau-hoi.wav")
    {
        var form = new MultipartFormDataContent { { new StringContent("x"), "ghiChu" } };
        if (bytes is not null)
        {
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
            form.Add(file, "file", fileName);
        }

        return form;
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, byte[]? bytes)
    {
        var form = Form(bytes);
        return client.PostAsync("/api/ai/transcriptions", form, Ct);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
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

    private static int FileCount(string root) =>
        Directory.Exists(root)
            ? Directory.GetFiles(root, "*", SearchOption.AllDirectories).Length
            : 0;

    [Fact]
    public async Task Transcribe_ValidWav_ReturnsTextAndDuration_AndPassesOnlyPcmToEngine()
    {
        Factory.FakeAi.SpeechText = "Đạo hàm của x bình phương là gì?";
        using var student = await NewUserAsync();

        using var response = await PostAsync(student.Client, TestWav.Wav(seconds: 3));

        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync(Ct)
        );
        var json = await ReadAsync(response);
        json.GetProperty("text").GetString().ShouldBe("Đạo hàm của x bình phương là gì?");
        json.GetProperty("durationMs").GetInt64().ShouldBe(3000);
        Factory.FakeAi.SpeechCalls.ShouldBe(1);
        Factory.FakeAi.LastSpeechBytes.ShouldBe(96_000);
        // Đợt 15: câu hỏi bằng giọng nói có câu mồi thuật ngữ (không biết môn ⇒ thuật ngữ Toán).
        Factory.FakeAi.LastSpeechPrompt.ShouldBe(
            TutorPlatform.Application.Ai.Speech.WhisperPrompts.ForQuestion()
        );
        (await QuotaAsync(student.Id)).TranscribeRemaining.ShouldBe(
            (await QuotaAsync(student.Id)).TranscribeLimit - 1
        );
    }

    [Fact]
    public async Task Transcribe_TutorAlsoAllowed_AdminForbidden_AnonymousUnauthorized()
    {
        using var tutor = await NewUserAsync("Tutor");
        using var admin = await NewUserAsync("Admin");
        using var anonymous = Factory.CreateClient();

        using var ok = await PostAsync(tutor.Client, TestWav.Wav());
        using var forbidden = await PostAsync(admin.Client, TestWav.Wav());
        using var unauthorized = await PostAsync(anonymous, TestWav.Wav());

        ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        unauthorized.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Transcribe_DoesNotWriteAnyFile()
    {
        using var student = await NewUserAsync();
        var before = FileCount(Factory.UploadRoot);

        using var response = await PostAsync(student.Client, TestWav.Wav(seconds: 2));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        FileCount(Factory.UploadRoot).ShouldBe(before);
    }

    [Fact]
    public async Task Transcribe_WhenSpeechUnavailable_Returns503_AndStatusSaysSo_WithoutChargingQuota()
    {
        Factory.FakeAi.SpeechAvailable = false;
        using var student = await NewUserAsync();

        using var response = await PostAsync(student.Client, TestWav.Wav());
        using var status = await student.Client.GetAsync("/api/ai/status", Ct);

        await ShouldBeProblemAsync(
            response,
            HttpStatusCode.ServiceUnavailable,
            "ai.speech_unavailable"
        );
        (await ReadAsync(status)).GetProperty("speech").GetBoolean().ShouldBeFalse();
        var quota = await QuotaAsync(student.Id);
        quota.TranscribeRemaining.ShouldBe(quota.TranscribeLimit);
        Factory.FakeAi.SpeechCalls.ShouldBe(0);
    }

    [Fact]
    public async Task Status_ReportsSpeechAvailable_WhenEngineReady()
    {
        using var student = await NewUserAsync();

        using var status = await student.Client.GetAsync("/api/ai/status", Ct);

        (await ReadAsync(status)).GetProperty("speech").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Transcribe_ChatStillWorks_WhenSpeechUnavailable()
    {
        Factory.FakeAi.SpeechAvailable = false;
        using var student = await NewUserAsync();
        var conversation = await CreateConversationAsync(student.Client);

        var events = await AskAsync(student.Client, conversation, "Đạo hàm là gì?");

        events.ShouldContain(e => e.Name == "done");
    }

    [Theory]
    [InlineData("stereo")]
    [InlineData("rate44100")]
    [InlineData("notwav")]
    [InlineData("liedLength")]
    public async Task Transcribe_InvalidFormat_Returns400_WithoutChargingQuota(string kind)
    {
        using var student = await NewUserAsync();
        var bytes = kind switch
        {
            "stereo" => TestWav.Wav(channels: 2),
            "rate44100" => TestWav.Wav(rate: 44_100),
            "liedLength" => TestWav.Wav(declaredData: 5_000_000),
            _ => "đây không phải âm thanh"u8.ToArray(),
        };

        using var response = await PostAsync(student.Client, bytes);

        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "ai.audio_invalid_format");
        var quota = await QuotaAsync(student.Id);
        quota.TranscribeRemaining.ShouldBe(quota.TranscribeLimit);
        Factory.FakeAi.SpeechCalls.ShouldBe(0);
    }

    [Fact]
    public async Task Transcribe_MissingFile_Returns400()
    {
        using var student = await NewUserAsync();

        using var response = await PostAsync(student.Client, null);

        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "ai.audio_invalid_format");
    }

    [Fact]
    public async Task Transcribe_LongerThan60Seconds_Returns400AudioTooLong()
    {
        using var student = await NewUserAsync();

        // 61 giây = 1 952 000 byte dữ liệu: còn dưới 2,5 MB nên bị chặn bởi thời lượng, không phải dung lượng.
        using var response = await PostAsync(student.Client, TestWav.Wav(seconds: 61));

        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "ai.audio_too_long");
        Factory.FakeAi.SpeechCalls.ShouldBe(0);
    }

    [Fact]
    public async Task Transcribe_BodyOverLimit_Returns413()
    {
        using var student = await NewUserAsync();

        using var response = await PostAsync(student.Client, TestWav.Wav(dataBytes: 3_000_000));

        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task Transcribe_ExceedingDailyQuota_Returns429()
    {
        using var student = await NewUserAsync();
        var limit = (await QuotaAsync(student.Id)).TranscribeLimit;
        for (var i = 0; i < limit; i++)
        {
            using var ok = await PostAsync(student.Client, TestWav.Wav());
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var response = await PostAsync(student.Client, TestWav.Wav());

        await ShouldBeProblemAsync(response, HttpStatusCode.TooManyRequests, "ai.quota_exceeded");
        (await QuotaAsync(student.Id)).TranscribeRemaining.ShouldBe(0);
    }
}
