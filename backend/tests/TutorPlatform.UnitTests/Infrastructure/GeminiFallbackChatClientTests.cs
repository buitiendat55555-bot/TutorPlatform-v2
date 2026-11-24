using Microsoft.Extensions.AI;
using TutorPlatform.Infrastructure.Ai;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>Chuỗi model Gemini dự phòng: lỗi tạm thời trước token đầu ⇒ model kế; lỗi khác ném ra.</summary>
public class GeminiFallbackChatClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class StubClient(Func<Exception?> fail, string text) : IChatClient
    {
        public int Calls { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            Calls++;
            return fail() is { } ex
                ? Task.FromException<ChatResponse>(ex)
                : Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, text)));
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation]
                CancellationToken cancellationToken = default
        )
        {
            Calls++;
            await Task.Yield();
            if (fail() is { } ex)
            {
                throw ex;
            }

            yield return new ChatResponseUpdate(ChatRole.Assistant, text);
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }

    private static readonly ChatMessage[] Input = [new(ChatRole.User, "hi")];

    [Fact]
    public async Task Response_TransientFailure_FallsBackToNextModel()
    {
        var first = new StubClient(() => new HttpRequestException("503"), "a");
        var second = new StubClient(() => null, "b");
        var client = new GeminiFallbackChatClient([first, second]);

        var response = await client.GetResponseAsync(Input, cancellationToken: Ct);

        response.Text.ShouldBe("b");
        first.Calls.ShouldBe(1);
        second.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task Streaming_TransientFailureBeforeFirstToken_FallsBack()
    {
        var first = new StubClient(() => new HttpRequestException("503"), "a");
        var second = new StubClient(() => null, "b");
        var client = new GeminiFallbackChatClient([first, second]);

        var text = new List<string>();
        await foreach (var u in client.GetStreamingResponseAsync(Input, cancellationToken: Ct))
        {
            text.Add(u.Text);
        }

        text.ShouldBe(["b"]);
    }

    [Fact]
    public async Task NonTransientFailure_IsThrown_WithoutTryingNextModel()
    {
        var first = new StubClient(() => new InvalidOperationException("lỗi logic"), "a");
        var second = new StubClient(() => null, "b");
        var client = new GeminiFallbackChatClient([first, second]);

        await Should.ThrowAsync<InvalidOperationException>(() =>
            client.GetResponseAsync(Input, cancellationToken: Ct)
        );
        second.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task AllModelsFailTransiently_ThrowsAfterTwoRounds()
    {
        var first = new StubClient(() => new HttpRequestException("503"), "a");
        var second = new StubClient(() => new HttpRequestException("503"), "b");
        var client = new GeminiFallbackChatClient([first, second]);

        await Should.ThrowAsync<HttpRequestException>(() =>
            client.GetResponseAsync(Input, cancellationToken: Ct)
        );
        first.Calls.ShouldBe(2);
        second.Calls.ShouldBe(2);
    }
}
