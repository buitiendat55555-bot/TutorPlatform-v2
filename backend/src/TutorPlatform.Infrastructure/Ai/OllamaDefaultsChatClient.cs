using Microsoft.Extensions.AI;
using OllamaSharp;
using OllamaSharp.Models;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Gắn mặc định riêng của Ollama vào mọi yêu cầu chat: <c>num_ctx</c> (kích thước ngữ cảnh), <c>keep_alive</c> (giữ model trong
/// bộ nhớ) và tên model. Tách khỏi Application để Application không biết khoá của Ollama.
/// </summary>
public sealed class OllamaDefaultsChatClient(
    IChatClient inner,
    string model,
    int contextTokens,
    string keepAlive
) : DelegatingChatClient(inner)
{
    /// <summary>Khoá <c>keep_alive</c> trong <see cref="ChatOptions.AdditionalProperties"/> mà OllamaSharp đọc.</summary>
    public const string KeepAliveKey = "keep_alive";

    public override Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    ) => base.GetResponseAsync(messages, WithDefaults(options), cancellationToken);

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    ) => base.GetStreamingResponseAsync(messages, WithDefaults(options), cancellationToken);

    private ChatOptions WithDefaults(ChatOptions? options)
    {
        var clone = options?.Clone() ?? new ChatOptions();
        clone.ModelId ??= model;
        clone.AddOllamaOption(OllamaOption.NumCtx, contextTokens);
        clone.AdditionalProperties ??= [];
        // Người gọi đã đặt (vd. model thị giác dỡ ngay sau khi đọc ảnh, Đợt 10) ⇒ giữ nguyên.
        clone.AdditionalProperties.TryAdd(KeepAliveKey, keepAlive);
        return clone;
    }
}
