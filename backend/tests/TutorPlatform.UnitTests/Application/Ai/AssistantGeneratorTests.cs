using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Chat;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Fake;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Lõi sinh câu trả lời: thứ tự sự kiện, TTFT, huỷ, timeout, mất kết nối, ngắt mạch (A4, A5, A9, A22).</summary>
public class AssistantGeneratorTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeAiBehavior _behavior = new();
    private readonly FakeTimeProvider _time = new();

    private static GenerationRequest Request(string model = "fake") =>
        new(
            [new ChatMessage(ChatRole.User, "hỏi gì đó")],
            new AiMetaEvent(
                null,
                null,
                null,
                AiMode.Hint,
                "system-tutor@1+mode-hint@1",
                model,
                false
            ),
            []
        );

    private (AssistantGenerator Generator, AiAvailability Availability) Create(
        AiSettings? settings = null,
        TimeProvider? time = null
    )
    {
        settings ??= new AiSettings { Provider = AiProviderKind.Fake };
        var availability = new AiAvailability(
            settings,
            new FakeAiProbe(_behavior),
            time ?? _time,
            NullLogger<AiAvailability>.Instance
        );
        var generator = new AssistantGenerator(
            new FakeChatClient(_behavior),
            availability,
            settings,
            time ?? TimeProvider.System,
            NullLogger<AssistantGenerator>.Instance
        );
        return (generator, availability);
    }

    private static async Task<List<AiStreamEvent>> CollectAsync(
        AssistantGenerator generator,
        GenerationOutcome outcome,
        CancellationToken ct
    )
    {
        var events = new List<AiStreamEvent>();
        await foreach (var e in generator.StreamAsync(Request(), outcome, null, ct))
        {
            events.Add(e);
        }

        return events;
    }

    [Fact]
    public async Task Stream_EmitsMetaCitationsDeltasDone_InOrder()
    {
        _behavior.Reply = "Một hai ba";
        var (generator, _) = Create();
        var outcome = new GenerationOutcome();

        var events = await CollectAsync(generator, outcome, Ct);

        events[0].ShouldBeOfType<AiMetaEvent>();
        events[1].ShouldBeOfType<AiCitationsEvent>().Items.ShouldBeEmpty();
        events.OfType<AiDeltaEvent>().Select(d => d.Text).ShouldBe(["Một", " hai", " ba"]);
        var done = events[^1].ShouldBeOfType<AiDoneEvent>();
        done.FinishReason.ShouldBe("stop");
        done.Usage.OutputTokens.ShouldBe(3);
        outcome.Text.ShouldBe("Một hai ba");
        outcome.Status.ShouldBe(AiMessageStatus.Completed);
        outcome.Finished.ShouldBeTrue();
    }

    [Fact]
    public async Task Stream_MeasuresTtft_AndReportsSuccess()
    {
        _behavior.TokenDelay = TimeSpan.FromMilliseconds(30);
        _behavior.Reply = "a b";
        var (generator, _) = Create(time: TimeProvider.System);
        var outcome = new GenerationOutcome();

        await CollectAsync(generator, outcome, Ct);

        outcome.TtftMs.ShouldNotBeNull();
        outcome.TtftMs.Value.ShouldBeGreaterThanOrEqualTo(20);
        outcome.DurationMs.ShouldBeGreaterThanOrEqualTo(outcome.TtftMs.Value);
    }

    [Fact]
    public async Task Stream_ClientCancels_StopsUpstream_NoTerminalEvent()
    {
        _behavior.TokenDelay = TimeSpan.FromMilliseconds(40);
        _behavior.Reply = string.Join(' ', Enumerable.Repeat("từ", 200));
        var (generator, _) = Create();
        var outcome = new GenerationOutcome();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var events = new List<AiStreamEvent>();

        await foreach (var e in generator.StreamAsync(Request(), outcome, null, cts.Token))
        {
            events.Add(e);
            if (events.OfType<AiDeltaEvent>().Count() == 3)
            {
                await cts.CancelAsync();
            }
        }

        outcome.Status.ShouldBe(AiMessageStatus.Cancelled);
        outcome.Text.ShouldNotBeEmpty();
        outcome.Text.Length.ShouldBeLessThan(200);
        _behavior.CancelledCount.ShouldBe(1);
        events.ShouldNotContain(e => e is AiDoneEvent || e is AiErrorEvent);
    }

    [Fact]
    public async Task Stream_FirstTokenTimeout_YieldsTimeoutError()
    {
        _behavior.TokenDelay = TimeSpan.FromSeconds(5);
        var (generator, _) = Create(
            new AiSettings
            {
                Provider = AiProviderKind.Fake,
                FirstTokenTimeout = TimeSpan.FromMilliseconds(100),
                RequestTimeout = TimeSpan.FromSeconds(30),
            },
            TimeProvider.System
        );
        var outcome = new GenerationOutcome();

        var events = await CollectAsync(generator, outcome, Ct);

        events[^1].ShouldBeOfType<AiErrorEvent>().Code.ShouldBe("ai.timeout");
        outcome.Status.ShouldBe(AiMessageStatus.TimedOut);
        outcome.TtftMs.ShouldBeNull();
    }

    [Fact]
    public async Task Stream_TotalTimeout_KeepsPartialText()
    {
        _behavior.TokenDelay = TimeSpan.FromMilliseconds(60);
        _behavior.Reply = string.Join(' ', Enumerable.Repeat("từ", 100));
        var (generator, _) = Create(
            new AiSettings
            {
                Provider = AiProviderKind.Fake,
                FirstTokenTimeout = TimeSpan.FromSeconds(5),
                RequestTimeout = TimeSpan.FromMilliseconds(400),
            },
            TimeProvider.System
        );
        var outcome = new GenerationOutcome();

        var events = await CollectAsync(generator, outcome, Ct);

        events[^1].ShouldBeOfType<AiErrorEvent>().Code.ShouldBe("ai.timeout");
        outcome.Status.ShouldBe(AiMessageStatus.TimedOut);
        outcome.Text.ShouldNotBeEmpty();
        outcome.TtftMs.ShouldNotBeNull();
    }

    [Fact]
    public async Task Stream_ConnectionFailure_YieldsUnavailable_AndFeedsCircuit()
    {
        _behavior.ThrowOnStart = new HttpRequestException("refused");
        var (generator, availability) = Create();

        for (var i = 0; i < AiAvailability.FailureThreshold; i++)
        {
            var outcome = new GenerationOutcome();
            var events = await CollectAsync(generator, outcome, Ct);
            events[^1].ShouldBeOfType<AiErrorEvent>().Code.ShouldBe("ai.unavailable");
            outcome.Status.ShouldBe(AiMessageStatus.Failed);
        }

        (await availability.GetAsync(Ct)).CircuitOpen.ShouldBeTrue();
    }

    [Fact]
    public async Task Stream_UnexpectedException_YieldsInternal_NotCircuit()
    {
        _behavior.ThrowOnStart = new InvalidOperationException("lỗi lạ");
        var (generator, availability) = Create();
        var outcome = new GenerationOutcome();

        var events = await CollectAsync(generator, outcome, Ct);

        events[^1].ShouldBeOfType<AiErrorEvent>().Code.ShouldBe("ai.internal");
        (await availability.GetAsync(Ct)).CircuitOpen.ShouldBeFalse();
    }

    [Fact]
    public async Task Stream_WithoutUsage_EstimatesOutputTokens()
    {
        var client = new NoUsageClient();
        var availability = new AiAvailability(
            new AiSettings { Provider = AiProviderKind.Fake },
            new FakeAiProbe(_behavior),
            _time,
            NullLogger<AiAvailability>.Instance
        );
        var generator = new AssistantGenerator(
            client,
            availability,
            new AiSettings(),
            TimeProvider.System,
            NullLogger<AssistantGenerator>.Instance
        );
        var outcome = new GenerationOutcome();

        await CollectAsync(generator, outcome, Ct);

        outcome.OutputTokens.ShouldBe(AssistantGenerator.EstimateTokens("Chào bạn"));
    }

    [Fact]
    public async Task Stream_LogsNeverContainContent()
    {
        var logger = new ListLogger<AssistantGenerator>();
        var availability = new AiAvailability(
            new AiSettings { Provider = AiProviderKind.Fake },
            new FakeAiProbe(_behavior),
            _time,
            NullLogger<AiAvailability>.Instance
        );
        _behavior.Reply = "BI-MAT-TRONG-TRA-LOI";
        var generator = new AssistantGenerator(
            new FakeChatClient(_behavior),
            availability,
            new AiSettings(),
            TimeProvider.System,
            logger
        );
        var request = new GenerationRequest(
            [new ChatMessage(ChatRole.User, "BI-MAT-TRONG-CAU-HOI")],
            new AiMetaEvent(null, null, null, AiMode.Hint, "v", "m", false),
            []
        );

        await foreach (var _ in generator.StreamAsync(request, new GenerationOutcome(), null, Ct))
        { }

        logger.Lines.ShouldNotBeEmpty();
        logger.Lines.ShouldNotContain(l => l.Contains("BI-MAT", StringComparison.Ordinal));
    }

    private sealed class NoUsageClient : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation]
                CancellationToken cancellationToken = default
        )
        {
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, "Chào");
            yield return new ChatResponseUpdate(ChatRole.Assistant, " bạn");
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }

    private sealed class ListLogger<T> : Microsoft.Extensions.Logging.ILogger<T>
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;

        public void Log<TState>(
            Microsoft.Extensions.Logging.LogLevel logLevel,
            Microsoft.Extensions.Logging.EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        ) => Lines.Add(formatter(state, exception));
    }
}
