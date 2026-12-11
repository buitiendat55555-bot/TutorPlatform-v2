using Microsoft.Extensions.AI;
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
}
