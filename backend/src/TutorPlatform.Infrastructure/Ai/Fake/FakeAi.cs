using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.AI;

namespace TutorPlatform.Infrastructure.Ai.Fake;

/// <summary>
/// Hành vi điều khiển được của provider <c>Fake</c> (test/CI/E2E): độ trễ từng từ, nội dung trả lời, lỗi, trạng thái thăm dò,
/// và các số liệu để test kiểm (tin đã nhận, số lần bị huỷ). Singleton; test phải gọi <see cref="Reset"/> trước khi dùng.
/// </summary>
public sealed class FakeAiBehavior
{
    public const string DefaultReply =
        "Đây là câu trả lời mẫu từ trợ giảng giả lập, dựa trên tài liệu của bạn [1]. Hãy thử viết lại bài toán từng bước nhé.";

    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _replies = new();
    private readonly TimeSpan _defaultTokenDelay;
    private int _cancelled;
    private int _calls;

    public FakeAiBehavior(TimeSpan defaultTokenDelay = default)
    {
        _defaultTokenDelay = defaultTokenDelay;
        TokenDelay = defaultTokenDelay;
    }

    /// <summary>Độ trễ giữa các từ.</summary>
    public TimeSpan TokenDelay { get; set; }

    /// <summary>Nội dung trả lời; <c>null</c> = <see cref="DefaultReply"/>.</summary>
    public string? Reply { get; set; }

    /// <summary>Xếp hàng các câu trả lời cho lần gọi chat kế tiếp (mỗi lần gọi lấy một câu; hết hàng thì dùng <see cref="Reply"/>) — dùng cho test thử lại JSON.</summary>
    public void EnqueueReplies(params string[] replies)
    {
        foreach (var r in replies)
        {
            _replies.Enqueue(r);
        }
    }

    internal string? DequeueReply() => _replies.TryDequeue(out var r) ? r : null;

    /// <summary>Nếu đặt, ném ngay khi bắt đầu stream (vd. <see cref="HttpRequestException"/> = mất kết nối).</summary>
    public Exception? ThrowOnStart { get; set; }

    /// <summary>Nếu đặt, mọi lần embedding đều ném lỗi này (vd. <see cref="HttpRequestException"/> = máy chạy mô hình tắt).</summary>
    public Exception? ThrowOnEmbed { get; set; }

    /// <summary>Chuyển giọng nói giả lập dùng được không (<c>false</c> ⇒ 503 <c>ai.speech_unavailable</c>).</summary>
    public bool SpeechAvailable { get; set; } = true;

    /// <summary>Văn bản trả về cho mọi đoạn âm thanh.</summary>
    public string SpeechText { get; set; } = "Đạo hàm của x bình phương bằng bao nhiêu?";

    /// <summary>Số đoạn PCM đã nhận và số byte của đoạn gần nhất (để test kiểm đã cắt đúng khối data).</summary>
    public int SpeechCalls { get; set; }

    public int LastSpeechBytes { get; set; }

    /// <summary>Câu mồi Whisper của lần chuyển giọng gần nhất (Đợt 15), để test kiểm lời giảng mang môn của buổi.</summary>
    public string? LastSpeechPrompt { get; set; }

    /// <summary>Chữ đọc được từ ảnh đề bài (bộ đọc ảnh giả).</summary>
    public string ImageText { get; set; } = DefaultImageText;

    /// <summary>Lỗi trả về khi đọc ảnh (vd. <c>ai.vision_unavailable</c>); <c>null</c> = đọc được.</summary>
    public TutorPlatform.Application.Common.Results.Error? ImageError { get; set; }

    public int ImageCalls { get; set; }

    public const string DefaultImageText = "Bài 3. Giải phương trình: $2x^2 - 7x + 3 = 0$";

    /// <summary>Kết quả thăm dò giả lập.</summary>
    public bool Reachable { get; set; } = true;

    public bool ChatModelReady { get; set; } = true;

    public bool EmbeddingModelReady { get; set; } = true;

    /// <summary>Các tin của lần gọi chat gần nhất (để test kiểm prompt, che PII…).</summary>
    public IReadOnlyList<ChatMessage>? LastMessages { get; set; }

    /// <summary>Tuỳ chọn của lần gọi chat gần nhất (để test kiểm model được chọn, định dạng JSON…).</summary>
    public ChatOptions? LastOptions { get; set; }

    /// <summary>Số lần stream bị huỷ giữa chừng.</summary>
    public int CancelledCount => Volatile.Read(ref _cancelled);

    public int CallCount => Volatile.Read(ref _calls);

    internal void NoteCancelled() => Interlocked.Increment(ref _cancelled);

    internal void NoteCall() => Interlocked.Increment(ref _calls);

    public void Reset()
    {
        TokenDelay = _defaultTokenDelay;
        _replies.Clear();
        Reply = null;
        ThrowOnStart = null;
        ThrowOnEmbed = null;
        SpeechAvailable = true;
        SpeechText = "Đạo hàm của x bình phương bằng bao nhiêu?";
        SpeechCalls = 0;
        LastSpeechBytes = 0;
        LastSpeechPrompt = null;
        ImageText = DefaultImageText;
        ImageError = null;
        ImageCalls = 0;
        Reachable = true;
        ChatModelReady = true;
        EmbeddingModelReady = true;
        LastMessages = null;
        LastOptions = null;
        Interlocked.Exchange(ref _cancelled, 0);
        Interlocked.Exchange(ref _calls, 0);
    }
}

/// <summary>Trợ giảng giả lập: stream câu trả lời cố định theo từng từ, tôn trọng huỷ.</summary>
public sealed class FakeChatClient(FakeAiBehavior behavior) : IChatClient
{
    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        var text = new StringBuilder();
        await foreach (
            var update in GetStreamingResponseAsync(messages, options, cancellationToken)
        )
        {
            text.Append(update.Text);
        }

        return new ChatResponse(new ChatMessage(ChatRole.Assistant, text.ToString()));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(messages);
        var list = messages.ToList();
        behavior.LastMessages = list;
        behavior.LastOptions = options;
        behavior.NoteCall();
        if (behavior.ThrowOnStart is { } failure)
        {
            throw failure;
        }

        var reply =
            behavior.DequeueReply()
            ?? behavior.Reply
            ?? FakeStructuredReplies.For(options, list)
            ?? FakeAiBehavior.DefaultReply;
        var words = reply.Split(' ');
        var inputTokens = list.Sum(m => (m.Text?.Length ?? 0) + 2) / 3;
        for (var i = 0; i < words.Length; i++)
        {
            try
            {
                if (behavior.TokenDelay > TimeSpan.Zero)
                {
                    await Task.Delay(behavior.TokenDelay, cancellationToken);
                }
                else
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }
            }
            catch (OperationCanceledException)
            {
                behavior.NoteCancelled();
                throw;
            }

            yield return new ChatResponseUpdate(
                ChatRole.Assistant,
                i == 0 ? words[i] : " " + words[i]
            );
        }

        yield return new ChatResponseUpdate
        {
            Role = ChatRole.Assistant,
            FinishReason = ChatFinishReason.Stop,
            Contents =
            [
                new UsageContent(
                    new UsageDetails
                    {
                        InputTokenCount = inputTokens,
                        OutputTokenCount = words.Length,
                    }
                ),
            ],
        };
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}

/// <summary>
/// Embedding giả lập 768 chiều, xác định: băm từng từ vào vector rồi chuẩn hoá L2, nên văn bản chia sẻ nhiều từ thì gần nhau.
/// </summary>
public sealed class FakeEmbeddingGenerator(FakeAiBehavior? behavior = null)
    : IEmbeddingGenerator<string, Embedding<float>>
{
    public const int Dimensions = 768;

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        if (behavior?.ThrowOnEmbed is { } failure)
        {
            throw failure;
        }

        ArgumentNullException.ThrowIfNull(values);
        var result = new GeneratedEmbeddings<Embedding<float>>();
        foreach (var value in values)
        {
            result.Add(new Embedding<float>(Embed(value)));
        }

        return Task.FromResult(result);
    }

    public static float[] Embed(string text)
    {
        var vector = new float[Dimensions];
        var token = new StringBuilder();
        foreach (var ch in text.ToLowerInvariant().Normalize(NormalizationForm.FormC) + " ")
        {
            if (char.IsLetterOrDigit(ch))
            {
                token.Append(ch);
                continue;
            }

            if (token.Length > 0)
            {
                var hash = Fnv1a(token.ToString());
                vector[(int)(hash % Dimensions)] += (hash & 0x80000000u) == 0 ? 1f : -1f;
                token.Clear();
            }
        }

        var norm = MathF.Sqrt(vector.Sum(v => v * v));
        if (norm > 0)
        {
            for (var i = 0; i < vector.Length; i++)
            {
                vector[i] /= norm;
            }
        }
        else
        {
            vector[0] = 1f;
        }

        return vector;
    }

    private static uint Fnv1a(string text)
    {
        var hash = 2166136261u;
        foreach (var ch in text)
        {
            hash = (hash ^ ch) * 16777619u;
        }

        return hash;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}

/// <summary>Thăm dò giả lập, theo <see cref="FakeAiBehavior"/>.</summary>
public sealed class FakeAiProbe(FakeAiBehavior behavior) : IAiProbe
{
    public Task<AiProbeResult> ProbeAsync(CancellationToken cancellationToken) =>
        Task.FromResult(
            new AiProbeResult(
                behavior.Reachable,
                behavior.Reachable && behavior.ChatModelReady,
                behavior.Reachable && behavior.EmbeddingModelReady
            )
        );
}

/// <summary>Client khi <c>AI:Provider=Disabled</c>: không bao giờ được gọi (use case kiểm trước), gọi nhầm thì ném lỗi.</summary>
public sealed class DisabledChatClient : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    ) => throw new InvalidOperationException("Trợ giảng AI đang tắt (AI:Provider=Disabled).");

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    ) => throw new InvalidOperationException("Trợ giảng AI đang tắt (AI:Provider=Disabled).");

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}

/// <summary>Embedding khi <c>AI:Provider=Disabled</c>.</summary>
public sealed class DisabledEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null,
        CancellationToken cancellationToken = default
    ) => throw new InvalidOperationException("Trợ giảng AI đang tắt (AI:Provider=Disabled).");

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}

/// <summary>Chuyển giọng nói giả lập (test/CI/E2E): trả văn bản cố định, không cần model Whisper.</summary>
public sealed class FakeSpeechToText(FakeAiBehavior behavior)
    : TutorPlatform.Application.Ai.Speech.ISpeechToText
{
    public bool IsAvailable => behavior.SpeechAvailable;

    public Task<TutorPlatform.Application.Common.Results.Result<string>> TranscribeAsync(
        ReadOnlyMemory<byte> pcm16,
        string? prompt,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        behavior.SpeechCalls++;
        behavior.LastSpeechBytes = pcm16.Length;
        behavior.LastSpeechPrompt = prompt;
        return Task.FromResult<TutorPlatform.Application.Common.Results.Result<string>>(
            behavior.SpeechText
        );
    }
}

/// <summary>Bộ đọc ảnh giả: trả <see cref="FakeAiBehavior.ImageText"/> hoặc <see cref="FakeAiBehavior.ImageError"/>.</summary>
public sealed class FakeImageTextReader(FakeAiBehavior behavior)
    : TutorPlatform.Application.Ai.Homework.IImageTextReader
{
    public Task<TutorPlatform.Application.Common.Results.Result<string>> ReadAsync(
        ReadOnlyMemory<byte> image,
        string mediaType,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        behavior.ImageCalls++;
        return Task.FromResult(
            behavior.ImageError is { } error
                ? (TutorPlatform.Application.Common.Results.Result<string>)error
                : behavior.ImageText
        );
    }
}
