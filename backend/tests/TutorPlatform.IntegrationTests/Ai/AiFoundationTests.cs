using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using TutorPlatform.Domain.Users;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ai;

/// <summary>
/// Hạ tầng AI (GĐ7 Task 1): trạng thái, luồng SSE (thứ tự sự kiện, huỷ, nhả quyền sinh), lỗi 401/400/409/503 dạng ProblemDetails,
/// health Degraded khi Ollama tắt, từ chối endpoint không cục bộ. Chạy với <c>AI:Provider=Fake</c>.
/// </summary>
public class AiFoundationTests(ApiFactory factory) : AiTestBase(factory)
{
    // ---------- Trạng thái ----------

    [Fact]
    public async Task Status_RequiresLogin()
    {
        using var anonymous = Factory.CreateClient();

        using var response = await anonymous.GetAsync("/api/ai/status", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("Student")]
    [InlineData("Tutor")]
    public async Task Status_ForStudentAndTutor_ReportsLocalAvailableAndQuota(string role)
    {
        using var user = await NewUserAsync(role);

        using var response = await user.Client.GetAsync("/api/ai/status", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        var root = json.RootElement;
        root.GetProperty("available").GetBoolean().ShouldBeTrue();
        root.GetProperty("local").GetBoolean().ShouldBeTrue();
        root.GetProperty("chat").GetBoolean().ShouldBeTrue();
        root.GetProperty("embeddings").GetBoolean().ShouldBeTrue();
        root.GetProperty("model").GetString().ShouldNotBeNullOrEmpty();
        var quota = root.GetProperty("quota");
        quota.GetProperty("chatLimit").GetInt32().ShouldBe(80);
        quota.GetProperty("chatRemaining").GetInt32().ShouldBe(80);
        quota.GetProperty("outputTokenLimit").GetInt32().ShouldBe(60000);
    }

    [Fact]
    public async Task Status_Admin_Forbidden()
    {
        using var client = ClientWithoutUser(Roles.Admin);

        using var response = await client.GetAsync("/api/ai/status", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Status_WhenOllamaDown_Returns200WithAvailableFalse()
    {
        Factory.FakeAi.Reachable = false;
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        using var user = await NewUserAsync();

        using var response = await user.Client.GetAsync("/api/ai/status", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        json.RootElement.GetProperty("available").GetBoolean().ShouldBeFalse();
        json.RootElement.GetProperty("enabled").GetBoolean().ShouldBeTrue();
    }

    // ---------- Luồng SSE ----------

    [Fact]
    public async Task Send_StreamsMetaCitationsDeltasDone_InOrder()
    {
        Factory.FakeAi.Reply = "Một hai ba bốn";
        using var user = await NewUserAsync();
        var conversation = await CreateConversationAsync(user.Client);

        using var response = await user.Client.SendAsync(
            Send(conversation, "Đạo hàm là gì?", "Explain"),
            HttpCompletionOption.ResponseHeadersRead,
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/event-stream");
        response.Headers.CacheControl?.NoCache.ShouldBeTrue();
        response.Headers.GetValues("X-Accel-Buffering").ShouldContain("no");
        var events = await SseReader.ReadAllAsync(response, Ct);

        events[0].Name.ShouldBe("meta");
        events[1].Name.ShouldBe("citations");
        events[^1].Name.ShouldBe("done");
        events
            .Where(e => e.Name == "delta")
            .Select(e => e.Data.GetProperty("text").GetString())
            .ShouldBe(["Một hai ba bốn"]); // bộ lọc đầu ra giữ lại 40 ký tự cuối nên câu ngắn tới một lượt
        events
            .Select(e => int.Parse(e.Id!, System.Globalization.CultureInfo.InvariantCulture))
            .ShouldBe(Enumerable.Range(1, events.Count));
        events.Count(e => e.Data.TryGetProperty("name", out _)).ShouldBe(0);

        var meta = events[0].Data;
        meta.GetProperty("mode").GetString().ShouldBe("Explain");
        meta.GetProperty("promptVersion").GetString()!.ShouldContain("mode-explain@");
        meta.GetProperty("grounded").GetBoolean().ShouldBeFalse();
        meta.GetProperty("conversationId").GetGuid().ShouldBe(conversation);
        events[1].Data.GetProperty("items").GetArrayLength().ShouldBe(0);
        var done = events[^1].Data;
        done.GetProperty("finishReason").GetString().ShouldBe("stop");
        done.GetProperty("usage").GetProperty("outputTokens").GetInt32().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Send_ClientDisconnect_CancelsUpstream_AndReleasesGenerationSlot()
    {
        Factory.FakeAi.TokenDelay = TimeSpan.FromMilliseconds(40);
        Factory.FakeAi.Reply = string.Join(' ', Enumerable.Repeat("từ", 300));
        using var user = await NewUserAsync();
        var conversation = await CreateConversationAsync(user.Client);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);

        var response = await user.Client.SendAsync(
            Send(conversation, "Hỏi dài"),
            HttpCompletionOption.ResponseHeadersRead,
            cts.Token
        );
        var seenDeltas = 0;
        try
        {
            await foreach (var e in SseReader.ReadAsync(response, cts.Token))
            {
                if (e.Name == "delta" && ++seenDeltas == 3)
                {
                    await cts.CancelAsync();
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Dự kiến: client ngắt giữa chừng.
        }

        response.Dispose();

        await WaitUntilAsync(() => Factory.FakeAi.CancelledCount == 1);
        await WaitForMessagesAsync(conversation, 2);

        // Quyền sinh đã nhả: cùng người hỏi lại được (không bị 409).
        Factory.FakeAi.TokenDelay = TimeSpan.Zero;
        Factory.FakeAi.Reply = "Xong";
        await WaitUntilAsync(async () =>
        {
            using var again = await user.Client.SendAsync(
                Send(conversation, "Hỏi lại"),
                HttpCompletionOption.ResponseHeadersRead,
                Ct
            );
            if (again.StatusCode == HttpStatusCode.Conflict)
            {
                return false;
            }

            again.StatusCode.ShouldBe(HttpStatusCode.OK);
            await SseReader.ReadAllAsync(again, Ct);
            return true;
        });
    }

    [Fact]
    public async Task Send_SecondRequestWhileGenerating_Returns409()
    {
        Factory.FakeAi.TokenDelay = TimeSpan.FromMilliseconds(50);
        Factory.FakeAi.Reply = string.Join(' ', Enumerable.Repeat("từ", 100));
        using var user = await NewUserAsync();
        var conversation = await CreateConversationAsync(user.Client);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var first = await user.Client.SendAsync(
            Send(conversation, "Câu một"),
            HttpCompletionOption.ResponseHeadersRead,
            cts.Token
        );
        first.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var second = await user.Client.SendAsync(Send(conversation, "Câu hai"), Ct);

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await AuthApi.ReadProblemCodeAsync(second)).ShouldBe("ai.generation_in_progress");
        await cts.CancelAsync();
        await WaitForMessagesAsync(conversation, 2);
    }

    // ---------- Lỗi trước khi mở luồng ----------

    [Fact]
    public async Task Send_Anonymous_Returns401()
    {
        using var anonymous = Factory.CreateClient();

        using var response = await anonymous.SendAsync(Send(Guid.NewGuid(), "xin chào"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Send_Admin_Returns403()
    {
        using var client = ClientWithoutUser(Roles.Admin);

        using var response = await client.SendAsync(Send(Guid.NewGuid(), "xin chào"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Send_EmptyContent_Returns400Validation(string content)
    {
        using var user = await NewUserAsync();
        var conversation = await CreateConversationAsync(user.Client);

        using var response = await user.Client.SendAsync(Send(conversation, content), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("validation_failed");
    }

    [Fact]
    public async Task Send_TooLongContent_Returns400()
    {
        using var user = await NewUserAsync();
        var conversation = await CreateConversationAsync(user.Client);

        using var response = await user.Client.SendAsync(
            Send(conversation, new string('a', 2001)),
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Send_WhenOllamaDown_Returns503ProblemWithRetryAfter()
    {
        Factory.FakeAi.Reachable = false;
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        using var user = await NewUserAsync();
        var conversation = await CreateConversationAsync(user.Client);

        using var response = await user.Client.SendAsync(Send(conversation, "xin chào"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("ai.unavailable");
        response.Headers.RetryAfter!.Delta.ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task Send_ModelMissing_Returns503()
    {
        Factory.FakeAi.ChatModelReady = false;
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        using var user = await NewUserAsync();
        var conversation = await CreateConversationAsync(user.Client);

        using var response = await user.Client.SendAsync(Send(conversation, "xin chào"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("ai.unavailable");
    }

    [Fact]
    public async Task Send_ConnectionFailureMidRequest_IsErrorEvent_AndOpensCircuitAfterThree()
    {
        Factory.FakeAi.ThrowOnStart = new HttpRequestException("refused");
        using var user = await NewUserAsync();
        var conversation = await CreateConversationAsync(user.Client);

        for (var i = 0; i < 3; i++)
        {
            var events = await AskAsync(user.Client, conversation, "xin chào");
            events[^1].Name.ShouldBe("error");
            events[^1].Data.GetProperty("code").GetString().ShouldBe("ai.unavailable");
        }

        // Mạch mở: từ chối ngay bằng 503 thay vì mở luồng.
        using var rejected = await user.Client.SendAsync(Send(conversation, "xin chào"), Ct);
        rejected.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await AuthApi.ReadProblemCodeAsync(rejected)).ShouldBe("ai.unavailable");
        Factory.FakeAi.CallCount.ShouldBe(3);
    }

    // ---------- Cờ cấu hình ----------

    [Fact]
    public async Task Send_ProviderDisabled_Returns503Disabled()
    {
        using var user = await NewUserAsync();
        var conversation = await CreateConversationAsync(user.Client);
        using var disabled = Factory.WithWebHostBuilder(b =>
            b.UseSetting("AI:Provider", "Disabled")
        );
        using var client = disabled.CreateClient();
        client.DefaultRequestHeaders.Authorization = user.Client
            .DefaultRequestHeaders
            .Authorization;

        using var response = await client.SendAsync(Send(conversation, "xin chào"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("ai.disabled");
    }

    [Fact]
    public void Startup_OllamaWithRemoteEndpoint_Fails()
    {
        using var remote = Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("AI:Provider", "Ollama");
            builder.UseSetting("AI:Endpoint", "http://example.com");
        });

        Should.Throw<Exception>(() => remote.CreateClient());
    }

    [Fact]
    public void Startup_UnknownProvider_Fails()
    {
        using var unknown = Factory.WithWebHostBuilder(builder =>
            builder.UseSetting("AI:Provider", "OpenAI")
        );

        Should.Throw<Exception>(() => unknown.CreateClient());
    }

    // ---------- Health ----------

    [Fact]
    public async Task Health_WhenOllamaDown_StaysHttp200ButDegraded()
    {
        Factory.FakeAi.Reachable = false;
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        using var client = Factory.CreateClient();

        using var response = await client.GetAsync("/health", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("Degraded");
    }

    [Fact]
    public async Task HealthReady_ListsAiCheck_WithoutLeakingEndpoint()
    {
        Factory.FakeAi.Reachable = false;
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        using var client = Factory.CreateClient();

        using var response = await client.GetAsync("/health/ready", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var text = await response.Content.ReadAsStringAsync(Ct);
        using var json = JsonDocument.Parse(text);
        json.RootElement.GetProperty("status").GetString().ShouldBe("Degraded");
        var checks = json
            .RootElement.GetProperty("checks")
            .EnumerateArray()
            .ToDictionary(
                c => c.GetProperty("name").GetString()!,
                c => c.GetProperty("status").GetString()
            );
        checks["ai"].ShouldBe("Degraded");
        text.ShouldNotContain("11434");
        text.ShouldNotContain("localhost");
    }
}
