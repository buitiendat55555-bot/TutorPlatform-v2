using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Fake;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>Cấu hình <c>AI:*</c>, chốt chặn cục bộ, ngắt mạch và cổng sinh đồng thời (A2, A3, A9, A22).</summary>
public class AiInfrastructureTests
{
    private static readonly AiOptionsValidator Validator = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---------- AiOptions ----------

    [Fact]
    public void Options_Gemini_WithoutApiKey_Fails_WithoutLeakingValues()
    {
        var result = Validator.Validate(null, new AiOptions { Provider = "Gemini" });

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("AI:Gemini:ApiKey");
    }

    [Fact]
    public void Options_Gemini_WithKey_Succeeds_AndSkipsOllamaEndpointRules()
    {
        var options = new AiOptions
        {
            Provider = "Gemini",
            Endpoint = "http://khong-phai-may-cuc-bo.example",
            Gemini = { ApiKey = "k" },
        };

        Validator.Validate(null, options).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void Options_Gemini_HttpBaseUrl_Fails()
    {
        var options = new AiOptions
        {
            Provider = "Gemini",
            Gemini = { ApiKey = "k", BaseUrl = "http://generativelanguage.googleapis.com/" },
        };

        Validator.Validate(null, options).Failed.ShouldBeTrue();
    }

    [Theory]
    [InlineData("OpenAI")]
    [InlineData("Groq")]
    [InlineData("ollama")]
    [InlineData("")]
    public void Options_UnknownProvider_Fails(string provider)
    {
        var result = Validator.Validate(null, new AiOptions { Provider = provider });

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("AI:Provider");
    }

    [Theory]
    [InlineData("http://localhost:11434")]
    [InlineData("http://127.0.0.1:11434")]
    [InlineData("http://[::1]:11434")]
    [InlineData("http://host.docker.internal:11434")]
    [InlineData("http://ollama:11434")]
    [InlineData("https://LOCALHOST:11434")]
    public void Options_LocalEndpoint_Passes(string endpoint)
    {
        Validator.Validate(null, new AiOptions { Endpoint = endpoint }).Succeeded.ShouldBeTrue();
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("https://api.openai.com")]
    [InlineData("http://192.168.1.50:11434")]
    [InlineData("http://localhost.evil.com:11434")]
    public void Options_RemoteEndpoint_Fails_UnlessAllowed(string endpoint)
    {
        var result = Validator.Validate(null, new AiOptions { Endpoint = endpoint });
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("AI:Endpoint");

        var headers = new Dictionary<string, string> { ["CF-Access-Client-Id"] = "id.access" };
        Validator
            .Validate(
                null,
                new AiOptions
                {
                    Endpoint = endpoint,
                    AllowRemoteEndpoint = true,
                    EndpointHeaders = headers,
                }
            )
            .Succeeded.ShouldBeTrue();
    }

    [Theory]
    [InlineData("", "v")]
    [InlineData("CF-Access-Client-Id", " ")]
    public void Options_RemoteEndpoint_RequiresNonEmptyAuthHeaders(string name, string value)
    {
        var noHeaders = Validator.Validate(
            null,
            new AiOptions { Endpoint = "https://ai.example.com", AllowRemoteEndpoint = true }
        );
        var blank = Validator.Validate(
            null,
            new AiOptions
            {
                Endpoint = "https://ai.example.com",
                AllowRemoteEndpoint = true,
                EndpointHeaders = new Dictionary<string, string> { [name] = value },
            }
        );

        noHeaders.Failed.ShouldBeTrue();
        noHeaders.FailureMessage.ShouldContain("AI:EndpointHeaders");
        blank.Failed.ShouldBeTrue();
    }

    [Fact]
    public void Options_LocalEndpoint_DoesNotRequireHeaders() =>
        Validator
            .Validate(null, new AiOptions { Endpoint = "http://localhost:11434" })
            .Succeeded.ShouldBeTrue();

    [Fact]
    public void EndpointHeaders_AreSentOnEveryRequest()
    {
        using var http = new HttpClient();

        AiServiceCollectionExtensions.ApplyEndpointHeaders(
            http,
            new Dictionary<string, string> { ["CF-Access-Client-Id"] = "abc" }
        );

        http.DefaultRequestHeaders.GetValues("CF-Access-Client-Id").ShouldBe(["abc"]);
    }

    [Fact]
    public void FakeProvider_AppliesConfiguredTokenDelay_AndKeepsItAfterReset()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["AI:Provider"] = "Fake",
                    ["AI:Fake:TokenDelayMs"] = "60",
                }
            )
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLocalAi(configuration);
        using var provider = services.BuildServiceProvider();
        var behavior = provider.GetRequiredService<FakeAiBehavior>();

        behavior.TokenDelay.ShouldBe(TimeSpan.FromMilliseconds(60));
        behavior.TokenDelay = TimeSpan.Zero;
        behavior.Reset();
        behavior.TokenDelay.ShouldBe(TimeSpan.FromMilliseconds(60));
    }

    [Fact]
    public void Options_InvalidEndpoint_Fails()
    {
        Validator.Validate(null, new AiOptions { Endpoint = "not a url" }).Failed.ShouldBeTrue();
        Validator
            .Validate(null, new AiOptions { Endpoint = "ftp://localhost" })
            .Failed.ShouldBeTrue();
    }

    [Fact]
    public void Options_FakeAndDisabled_SkipEndpointCheck()
    {
        Validator
            .Validate(null, new AiOptions { Provider = "Fake", Endpoint = "http://example.com" })
            .Succeeded.ShouldBeTrue();
        Validator.Validate(null, new AiOptions { Provider = "Disabled" }).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void Options_FirstTokenTimeout_CannotExceedTotal()
    {
        var result = Validator.Validate(
            null,
            new AiOptions { RequestTimeoutSeconds = 30, FirstTokenTimeoutSeconds = 60 }
        );

        result.Failed.ShouldBeTrue();
    }

    [Fact]
    public void AddLocalAi_BadProvider_StopsAtOptionsResolution()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["AI:Provider"] = "OpenAI" })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLocalAi(configuration);
        using var provider = services.BuildServiceProvider();

        Should.Throw<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<AiOptions>>().Value
        );
    }

    [Fact]
    public void AddLocalAi_RemoteEndpoint_StopsAtOptionsResolution()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?> { ["AI:Endpoint"] = "http://example.com" }
            )
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLocalAi(configuration);
        using var provider = services.BuildServiceProvider();

        Should.Throw<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<AiOptions>>().Value
        );
    }

    [Fact]
    public void Options_ToSettings_CopiesValues()
    {
        var settings = new AiOptions
        {
            ChatModel = "qwen2.5:3b-instruct",
            RequestTimeoutSeconds = 90,
            FirstTokenTimeoutSeconds = 30,
            Quota = new AiQuotaOptions { ChatPerDay = 5 },
        }.ToSettings();

        settings.Provider.ShouldBe(AiProviderKind.Ollama);
        settings.ChatModel.ShouldBe("qwen2.5:3b-instruct");
        settings.RequestTimeout.ShouldBe(TimeSpan.FromSeconds(90));
        settings.FirstTokenTimeout.ShouldBe(TimeSpan.FromSeconds(30));
        settings.Quota.ChatPerDay.ShouldBe(5);
    }

    // ---------- LocalOnlyGuardHandler ----------

    [Fact]
    public async Task Guard_AllowsConfiguredEndpoint_BlocksOthers()
    {
        var inner = new StubHandler();
        using var client = new HttpClient(
            new LocalOnlyGuardHandler(new Uri("http://localhost:11434/")) { InnerHandler = inner }
        );

        using var ok = await client.GetAsync("http://localhost:11434/api/tags", Ct);
        ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        inner.Calls.ShouldBe(1);

        foreach (
            var url in new[] { "http://example.com/api/tags", "http://localhost:9999/api/tags" }
        )
        {
            await Should.ThrowAsync<InvalidOperationException>(() => client.GetAsync(url, Ct));
        }

        inner.Calls.ShouldBe(1);
    }

    // ---------- AiAvailability: thăm dò + ngắt mạch ----------

    [Fact]
    public async Task Availability_Disabled_NeverProbes()
    {
        var behavior = new FakeAiBehavior();
        var availability = NewAvailability(
            AiProviderKind.Disabled,
            behavior,
            new FakeTimeProvider()
        );

        var snapshot = await availability.GetAsync(Ct);

        snapshot.Enabled.ShouldBeFalse();
        snapshot.ChatAvailable.ShouldBeFalse();
    }

    [Fact]
    public async Task Availability_CachesProbeFor15Seconds()
    {
        var behavior = new FakeAiBehavior();
        var time = new FakeTimeProvider();
        var probe = new CountingProbe(behavior);
        var availability = new AiAvailability(
            new AiSettings { Provider = AiProviderKind.Fake },
            probe,
            time,
            NullLogger<AiAvailability>.Instance
        );

        (await availability.GetAsync(Ct)).ChatAvailable.ShouldBeTrue();
        (await availability.GetAsync(Ct)).ChatAvailable.ShouldBeTrue();
        probe.Calls.ShouldBe(1);

        time.Advance(AiAvailability.CacheDuration + TimeSpan.FromSeconds(1));
        behavior.Reachable = false;
        (await availability.GetAsync(Ct)).Reachable.ShouldBeFalse();
        probe.Calls.ShouldBe(2);
    }

    [Fact]
    public async Task Availability_MissingChatModel_NotAvailableButReachable()
    {
        var behavior = new FakeAiBehavior { ChatModelReady = false };
        var availability = NewAvailability(AiProviderKind.Fake, behavior, new FakeTimeProvider());

        var snapshot = await availability.GetAsync(Ct);

        snapshot.Reachable.ShouldBeTrue();
        snapshot.ChatAvailable.ShouldBeFalse();
        snapshot.EmbeddingsAvailable.ShouldBeTrue();
    }

    [Fact]
    public async Task Circuit_OpensAfterThreeFailures_ClosesAfter30Seconds()
    {
        var behavior = new FakeAiBehavior();
        var time = new FakeTimeProvider();
        var probe = new CountingProbe(behavior);
        var availability = new AiAvailability(
            new AiSettings { Provider = AiProviderKind.Fake },
            probe,
            time,
            NullLogger<AiAvailability>.Instance
        );
        (await availability.GetAsync(Ct)).ChatAvailable.ShouldBeTrue();

        availability.ReportConnectionFailure();
        availability.ReportConnectionFailure();
        (await availability.GetAsync(Ct)).CircuitOpen.ShouldBeFalse();
        availability.ReportConnectionFailure();

        var open = await availability.GetAsync(Ct);
        open.CircuitOpen.ShouldBeTrue();
        open.ChatAvailable.ShouldBeFalse();

        // Đang mở: không thăm dò, từ chối ngay.
        var callsWhileOpen = probe.Calls;
        time.Advance(TimeSpan.FromSeconds(29));
        (await availability.GetAsync(Ct)).CircuitOpen.ShouldBeTrue();
        probe.Calls.ShouldBe(callsWhileOpen);

        time.Advance(TimeSpan.FromSeconds(2));
        var closed = await availability.GetAsync(Ct);
        closed.CircuitOpen.ShouldBeFalse();
        closed.ChatAvailable.ShouldBeTrue();
        probe.Calls.ShouldBe(callsWhileOpen + 1);
    }

    [Fact]
    public async Task Circuit_Success_ResetsFailureCounter()
    {
        var behavior = new FakeAiBehavior();
        var availability = NewAvailability(AiProviderKind.Fake, behavior, new FakeTimeProvider());

        availability.ReportConnectionFailure();
        availability.ReportConnectionFailure();
        availability.ReportSuccess();
        availability.ReportConnectionFailure();
        availability.ReportConnectionFailure();

        (await availability.GetAsync(Ct)).CircuitOpen.ShouldBeFalse();
    }

    [Fact]
    public async Task Circuit_StillUnreachableAfterReopen_StaysUnavailable()
    {
        var behavior = new FakeAiBehavior { Reachable = false };
        var time = new FakeTimeProvider();
        var availability = NewAvailability(AiProviderKind.Fake, behavior, time);
        for (var i = 0; i < AiAvailability.FailureThreshold; i++)
        {
            availability.ReportConnectionFailure();
        }

        time.Advance(AiAvailability.CircuitOpenDuration + TimeSpan.FromSeconds(1));
        var snapshot = await availability.GetAsync(Ct);

        snapshot.Reachable.ShouldBeFalse();
        snapshot.ChatAvailable.ShouldBeFalse();
    }

    [Theory]
    [InlineData("qwen2.5:7b-instruct", "qwen2.5:7b-instruct", true)]
    [InlineData("nomic-embed-text", "nomic-embed-text:latest", true)]
    [InlineData("qwen2.5:7b-instruct", "qwen2.5:3b-instruct", false)]
    [InlineData("nomic-embed-text", "nomic-embed-text-v2:latest", false)]
    public void Probe_ModelNameMatching(string configured, string installed, bool expected)
    {
        OllamaProbe.Has([installed], configured).ShouldBe(expected);
    }

    // ---------- AiConcurrencyGate ----------

    [Fact]
    public async Task Gate_SecondRequestFromSameUser_IsRejected409()
    {
        using var gate = new AiConcurrencyGate(new AiSettings { MaxConcurrentGenerations = 2 });
        var user = Guid.NewGuid();

        var first = await gate.AcquireAsync(user, Ct);
        var second = await gate.AcquireAsync(user, Ct);

        first.IsSuccess.ShouldBeTrue();
        second.IsFailure.ShouldBeTrue();
        second.Error.Code.ShouldBe("ai.generation_in_progress");

        first.Value.Dispose();
        var third = await gate.AcquireAsync(user, Ct);
        third.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Gate_QueueFull_ReturnsBusy()
    {
        using var gate = new AiConcurrencyGate(
            new AiSettings
            {
                MaxConcurrentGenerations = 1,
                QueueLimit = 1,
                GateWaitTimeout = TimeSpan.FromSeconds(5),
            }
        );
        var running = await gate.AcquireAsync(Guid.NewGuid(), Ct);
        running.IsSuccess.ShouldBeTrue();

        var waiting = gate.AcquireAsync(Guid.NewGuid(), Ct);
        await Task.Delay(100, Ct);
        var overflow = await gate.AcquireAsync(Guid.NewGuid(), Ct);

        overflow.IsFailure.ShouldBeTrue();
        overflow.Error.Code.ShouldBe("ai.busy");
        overflow.Error.RetryAfterSeconds.ShouldBe(AiErrors.BusyRetryAfterSeconds);

        running.Value.Dispose();
        var admitted = await waiting;
        admitted.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Gate_WaitTooLong_ReturnsBusy_AndFreesUserSlot()
    {
        using var gate = new AiConcurrencyGate(
            new AiSettings
            {
                MaxConcurrentGenerations = 1,
                QueueLimit = 3,
                GateWaitTimeout = TimeSpan.FromMilliseconds(150),
            }
        );
        using var running = (await gate.AcquireAsync(Guid.NewGuid(), Ct)).Value;
        var impatient = Guid.NewGuid();

        var timedOut = await gate.AcquireAsync(impatient, Ct);
        timedOut.IsFailure.ShouldBeTrue();
        timedOut.Error.Code.ShouldBe("ai.busy");

        // Người đó không bị kẹt ở trạng thái "đang chạy" sau khi bỏ cuộc.
        running.Dispose();
        (await gate.AcquireAsync(impatient, Ct)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Gate_LeaseDispose_IsIdempotent()
    {
        using var gate = new AiConcurrencyGate(new AiSettings { MaxConcurrentGenerations = 1 });
        var lease = (await gate.AcquireAsync(Guid.NewGuid(), Ct)).Value;

        lease.Dispose();
        lease.Dispose();

        // Nhả hai lần không làm tăng số chỗ: người kế tiếp vào được, người thứ hai phải chờ.
        var a = await gate.AcquireAsync(Guid.NewGuid(), Ct);
        a.IsSuccess.ShouldBeTrue();
        var b = gate.AcquireAsync(Guid.NewGuid(), Ct);
        await Task.Delay(200, Ct);
        b.IsCompleted.ShouldBeFalse();
        a.Value.Dispose();
        (await b).IsSuccess.ShouldBeTrue();
    }

    // ---------- Fake embedding ----------

    [Fact]
    public async Task FakeEmbedding_IsDeterministic768DimAndNormalized()
    {
        using var generator = new FakeEmbeddingGenerator();

        var result = await generator.GenerateAsync(
            ["Đạo hàm của x bình phương", "Đạo hàm của x bình phương"],
            cancellationToken: Ct
        );

        result.Count.ShouldBe(2);
        result[0].Vector.Length.ShouldBe(768);
        result[0].Vector.ToArray().ShouldBe(result[1].Vector.ToArray());
        Math.Sqrt(result[0].Vector.ToArray().Sum(v => v * v)).ShouldBe(1.0, 1e-4);
    }

    [Fact]
    public void FakeEmbedding_SharedWordsAreCloser()
    {
        var query = FakeEmbeddingGenerator.Embed("đạo hàm của hàm số");
        var near = FakeEmbeddingGenerator.Embed("quy tắc tính đạo hàm của hàm số bậc hai");
        var far = FakeEmbeddingGenerator.Embed("thì hiện tại hoàn thành trong tiếng Anh");

        Dot(query, near).ShouldBeGreaterThan(Dot(query, far));
    }

    private static float Dot(float[] a, float[] b) => a.Zip(b, (x, y) => x * y).Sum();

    private static AiAvailability NewAvailability(
        AiProviderKind kind,
        FakeAiBehavior behavior,
        TimeProvider time
    ) =>
        new(
            new AiSettings { Provider = kind },
            new FakeAiProbe(behavior),
            time,
            NullLogger<AiAvailability>.Instance
        );

    private sealed class CountingProbe(FakeAiBehavior behavior) : IAiProbe
    {
        private readonly FakeAiProbe _inner = new(behavior);

        public int Calls { get; private set; }

        public Task<AiProbeResult> ProbeAsync(CancellationToken cancellationToken)
        {
            Calls++;
            return _inner.ProbeAsync(cancellationToken);
        }
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
