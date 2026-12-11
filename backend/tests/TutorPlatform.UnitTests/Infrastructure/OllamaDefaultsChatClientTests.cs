using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using TutorPlatform.Infrastructure.Ai;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>Mặc định Ollama gắn vào yêu cầu chat; keep_alive do người gọi đặt được giữ nguyên (Đợt 10, model thị giác).</summary>
public class OllamaDefaultsChatClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Capture : IChatClient
    {
        public ChatOptions? Options { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            Options = options;
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }

    [Fact]
    public async Task NoOptions_AddsModelAndDefaultKeepAlive()
    {
        var inner = new Capture();
        using var client = new OllamaDefaultsChatClient(inner, "qwen2.5:7b-instruct", 4096, "30m");

        await client.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], null, Ct);

        inner.Options!.ModelId.ShouldBe("qwen2.5:7b-instruct");
        inner.Options.AdditionalProperties![OllamaDefaultsChatClient.KeepAliveKey].ShouldBe("30m");
    }

    [Fact]
    public async Task CallerKeepAliveAndModel_AreKept()
    {
        var inner = new Capture();
        using var client = new OllamaDefaultsChatClient(inner, "qwen2.5:7b-instruct", 4096, "30m");
        var options = new ChatOptions
        {
            ModelId = "qwen2.5vl:3b",
            AdditionalProperties = new() { [OllamaDefaultsChatClient.KeepAliveKey] = "0" },
        };

        await client.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], options, Ct);

        inner.Options!.ModelId.ShouldBe("qwen2.5vl:3b");
        inner.Options.AdditionalProperties![OllamaDefaultsChatClient.KeepAliveKey].ShouldBe("0");
        // Không sửa đối tượng của người gọi.
        options.AdditionalProperties.Count.ShouldBe(1);
    }

    /// <summary>Ollama giả: <c>api/ps</c> trả <paramref name="loaded"/>, mọi yêu cầu khác 200.</summary>
    private static (OllamaModelSwitcher Switcher, StubHttpHandler Http) Switcher(
        params string[] loaded
    )
    {
        var ps =
            "{\"models\":[" + string.Join(",", loaded.Select(m => $"{{\"name\":\"{m}\"}}")) + "]}";
        var http = new StubHttpHandler(
            (request, _) =>
                StubHttpHandler.Json(
                    System.Net.HttpStatusCode.OK,
                    request.RequestUri!.AbsolutePath == "/api/ps" ? ps : "{}"
                )
        );
        var client = new HttpClient(http) { BaseAddress = new Uri("http://localhost:11434/") };
        return (
            new OllamaModelSwitcher(
                client,
                "nomic-embed-text",
                NullLogger<OllamaModelSwitcher>.Instance
            ),
            http
        );
    }

    private static List<string> Unloaded(StubHttpHandler http) =>
        [
            .. http
                .Calls.Where(c => c.Request.RequestUri!.AbsolutePath == "/api/generate")
                .Select(c => c.Body),
        ];

    /// <summary>Vừa khởi động (warmup đã nạp 7B) mà gọi 3B ⇒ hỏi api/ps, dỡ 7B, giữ model embedding.</summary>
    [Fact]
    public async Task Switcher_UnknownResident_UnloadsOtherLoadedChatModels_KeepsEmbedding()
    {
        var (switcher, http) = Switcher(
            "qwen2.5:7b-instruct",
            "nomic-embed-text:latest",
            "qwen2.5:3b-instruct"
        );
        using var _ = switcher;

        await switcher.BeforeAsync("qwen2.5:3b-instruct", Ct);

        var unloaded = Unloaded(http);
        unloaded.ShouldHaveSingleItem().ShouldContain("\"model\":\"qwen2.5:7b-instruct\"");
        switcher.Resident.ShouldBe("qwen2.5:3b-instruct");
    }

    /// <summary>Đợt 10: trợ giảng 7B rồi chụp bài 3B ⇒ dỡ 7B trước (GPU 4 GB không giữ nổi hai model).</summary>
    [Fact]
    public async Task Switcher_ChangingModel_UnloadsPreviousOnce()
    {
        var (switcher, http) = Switcher();
        using var _ = switcher;
        var inner = new Capture();
        using var client = new OllamaDefaultsChatClient(
            inner,
            "qwen2.5:7b-instruct",
            4096,
            "30m",
            switcher
        );

        await client.GetResponseAsync([new ChatMessage(ChatRole.User, "a")], null, Ct);
        await client.GetResponseAsync([new ChatMessage(ChatRole.User, "b")], null, Ct);
        Unloaded(http).ShouldBeEmpty();

        await client.GetResponseAsync(
            [new ChatMessage(ChatRole.User, "c")],
            new ChatOptions { ModelId = "qwen2.5:3b-instruct" },
            Ct
        );

        var body = Unloaded(http).ShouldHaveSingleItem();
        body.ShouldContain("\"model\":\"qwen2.5:7b-instruct\"");
        body.ShouldContain("\"keep_alive\":0");
        switcher.Resident.ShouldBe("qwen2.5:3b-instruct");
    }

    [Fact]
    public async Task Switcher_KeepAliveZero_NothingLeftToUnload()
    {
        var (switcher, http) = Switcher();
        using var _ = switcher;
        var inner = new Capture();
        using var client = new OllamaDefaultsChatClient(
            inner,
            "qwen2.5:7b-instruct",
            4096,
            "30m",
            switcher
        );

        // Model thị giác tự dỡ sau khi đọc ⇒ lần gọi 7B sau không cần dỡ gì.
        await client.GetResponseAsync(
            [new ChatMessage(ChatRole.User, "ảnh")],
            new ChatOptions
            {
                ModelId = "qwen2.5vl:3b",
                AdditionalProperties = new() { [OllamaDefaultsChatClient.KeepAliveKey] = "0" },
            },
            Ct
        );
        switcher.Resident.ShouldBeNull();
        await client.GetResponseAsync([new ChatMessage(ChatRole.User, "a")], null, Ct);

        Unloaded(http).ShouldBeEmpty();
    }

    [Fact]
    public async Task Switcher_UnloadFails_RequestStillRuns()
    {
        var http = new StubHttpHandler((_, _) => throw new HttpRequestException("refused"));
        using var switcher = new OllamaModelSwitcher(
            new HttpClient(http) { BaseAddress = new Uri("http://localhost:11434/") },
            "nomic-embed-text",
            NullLogger<OllamaModelSwitcher>.Instance
        );
        await switcher.BeforeAsync("a", Ct);

        await switcher.BeforeAsync("b", Ct);

        switcher.Resident.ShouldBe("b");
    }
}
