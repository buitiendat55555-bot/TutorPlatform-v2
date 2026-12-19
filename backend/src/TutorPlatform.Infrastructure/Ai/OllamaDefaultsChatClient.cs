using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OllamaSharp.Models;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Gắn mặc định riêng của Ollama vào mọi yêu cầu chat: <c>num_ctx</c> (kích thước ngữ cảnh), <c>keep_alive</c> (giữ model trong
/// bộ nhớ) và tên model. Có <see cref="OllamaModelSwitcher"/> ⇒ đổi model thì dỡ model cũ trước (Đợt 10). Tách khỏi Application
/// để Application không biết khoá của Ollama.
/// </summary>
public sealed class OllamaDefaultsChatClient(
    IChatClient inner,
    string model,
    int contextTokens,
    string keepAlive,
    OllamaModelSwitcher? switcher = null
) : DelegatingChatClient(inner)
{
    /// <summary>Khoá <c>keep_alive</c> trong <see cref="ChatOptions.AdditionalProperties"/> mà OllamaSharp đọc.</summary>
    public const string KeepAliveKey = "keep_alive";

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        var effective = WithDefaults(options);
        await BeforeAsync(effective, cancellationToken);
        try
        {
            return await base.GetResponseAsync(messages, effective, cancellationToken);
        }
        finally
        {
            After(effective);
        }
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        var effective = WithDefaults(options);
        await BeforeAsync(effective, cancellationToken);
        try
        {
            await foreach (
                var update in base.GetStreamingResponseAsync(messages, effective, cancellationToken)
            )
            {
                yield return update;
            }
        }
        finally
        {
            After(effective);
        }
    }

    private Task BeforeAsync(ChatOptions options, CancellationToken cancellationToken) =>
        switcher?.BeforeAsync(options.ModelId!, cancellationToken) ?? Task.CompletedTask;

    private void After(ChatOptions options) =>
        switcher?.After(options.ModelId!, options.AdditionalProperties?[KeepAliveKey]);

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
