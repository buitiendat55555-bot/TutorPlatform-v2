using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Speech;
using TutorPlatform.Application.Common.Results;
using Whisper.net;

namespace TutorPlatform.Infrastructure.Ai.Speech;

/// <summary>
/// Whisper.net chạy cục bộ (CPU, <c>Whisper.net.Runtime</c>). <see cref="WhisperFactory"/> là singleton nạp <b>lười</b> ở lần gọi
/// đầu (nạp model tốn vài giây và ~200 MB RAM nên không làm chậm khởi động); mỗi yêu cầu tạo một processor riêng. Chỉ
/// <c>AI:Speech:MaxConcurrent</c> (mặc định 1) yêu cầu chạy cùng lúc, chờ quá <c>GateWaitSeconds</c> thì <c>ai.busy</c>.
/// <see cref="IsAvailable"/> là <c>false</c> khi tính năng tắt, thiếu tệp model, hoặc lần nạp trước thất bại (thiếu DLL native, bị
/// chính sách hệ thống chặn, CPU không hỗ trợ) — khi đó chỉ giọng nói tắt, phần còn lại vẫn chạy.
/// <para>
/// Đợt 15: luôn ép ngôn ngữ <c>AI:Speech:Language</c> (mặc định <c>vi</c>); đưa câu mồi thuật ngữ theo môn
/// (<see cref="WhisperPrompts"/>) nếu <c>PromptEnabled</c>; và nếu có model Silero VAD thì chỉ đưa các đoạn có tiếng người
/// cho Whisper (<see cref="SpeechSpans"/>). Model VAD thiếu hoặc nạp lỗi chỉ bỏ bước VAD.
/// </para>
/// </summary>
public sealed partial class WhisperSpeechToText : ISpeechToText, IDisposable
{
    private readonly AiSpeechOptions _options;
    private readonly AiSettings _settings;
    private readonly string _modelPath;
    private readonly string _vadModelPath;
    private readonly ILogger<WhisperSpeechToText> _logger;
    private readonly SemaphoreSlim _slots;
    private readonly object _loadLock = new();
    private WhisperFactory? _factory;
    private volatile bool _loadFailed;
    private WhisperVadFactory? _vadFactory;
    private volatile bool _vadFailed;

    /// <summary>Lý do lần nạp model/thư viện gần nhất thất bại (loại ngoại lệ + thông điệp, không chứa dữ liệu người dùng) để chẩn đoán.</summary>
    public string? LoadFailure { get; private set; }

    public WhisperSpeechToText(
        IOptions<AiOptions> options,
        AiSettings settings,
        ILogger<WhisperSpeechToText> logger
    )
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value.Speech;
        _settings = settings;
        _logger = logger;
        _modelPath = AiPaths.ResolveFile(_options.ModelPath);
        _vadModelPath = string.IsNullOrWhiteSpace(_options.VadModelPath)
            ? string.Empty
            : AiPaths.ResolveFile(_options.VadModelPath);
        _slots = new SemaphoreSlim(_options.MaxConcurrent, _options.MaxConcurrent);
    }

    public bool IsAvailable =>
        _options.Enabled
        && _settings.Provider != AiProviderKind.Disabled
        && !_loadFailed
        && (_factory is not null || File.Exists(_modelPath));

    /// <summary><c>true</c> nếu bước lọc VAD đang dùng được (bật, có tệp model, chưa nạp lỗi).</summary>
    public bool VadActive =>
        _options.VadEnabled
        && !_vadFailed
        && _vadModelPath.Length > 0
        && (_vadFactory is not null || File.Exists(_vadModelPath));

    public async Task<Result<string>> TranscribeAsync(
        ReadOnlyMemory<byte> pcm16,
        string? prompt,
        CancellationToken cancellationToken
    )
    {
        if (!IsAvailable)
        {
            return AiErrors.SpeechUnavailable;
        }

        if (!await _slots.WaitAsync(_settings.GateWaitTimeout, cancellationToken))
        {
            return AiErrors.Busy;
        }

        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
            try
            {
                return await RunAsync(pcm16, prompt, deadline.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                Log.TimedOut(_logger, _options.TimeoutSeconds);
                return AiErrors.Timeout;
            }
        }
        finally
        {
            _slots.Release();
        }
    }

    private async Task<Result<string>> RunAsync(
        ReadOnlyMemory<byte> pcm16,
        string? prompt,
        CancellationToken cancellationToken
    )
    {
        var factory = TryGetFactory();
        if (factory is null)
        {
            return AiErrors.SpeechUnavailable;
        }

        // Đợt 10: khúc im lặng (micro máy ảo, mic tắt) không chạy Whisper — Whisper gặp im lặng hay bịa câu cuối video.
        // Đợt 15: có VAD thì chỉ chặn khúc gần như im hẳn (giọng nói nhỏ/điện thoại để xa vẫn được chép), VAD lọc phần còn lại.
        if (
            SpeechGuards.IsNearSilent(
                pcm16.Span,
                VadActive ? SpeechGuards.SilenceRmsWithVad : SpeechGuards.SilenceRms
            )
        )
        {
            return string.Empty;
        }

        var samples = ToFloatSamples(pcm16.Span);
        if (VadActive && DetectSpeech(samples) is { } spans)
        {
            // Đợt 15: chỉ giữ đoạn có tiếng người; cả khúc chỉ có ồn/lặng thì không chạy Whisper (tránh câu bịa).
            samples = SpeechSpans.Extract(
                samples,
                spans,
                TimeSpan.FromMilliseconds(_options.VadPaddingMs)
            );
            if (samples.Length == 0)
            {
                return string.Empty;
            }
        }

        var text = new StringBuilder();
        try
        {
            var builder = factory.CreateBuilder().WithLanguage(_options.Language);
            if (_options.Threads > 0)
            {
                builder = builder.WithThreads(_options.Threads);
            }

            if (_options.PromptEnabled && !string.IsNullOrWhiteSpace(prompt))
            {
                builder = builder.WithPrompt(prompt);
            }

            await using var processor = builder.Build();
            await foreach (var segment in processor.ProcessAsync(samples, cancellationToken))
            {
                var part = CleanSegment(segment.Text);
                if (part.Length > 0 && !SpeechGuards.IsPhantom(part))
                {
                    if (text.Length > 0)
                    {
                        text.Append(' ');
                    }

                    text.Append(part);
                }
            }
        }
        catch (Exception ex)
            when (ex
                    is DllNotFoundException
                        or BadImageFormatException
                        or EntryPointNotFoundException
                        or WhisperModelLoadException
            )
        {
            // Thư viện native hoặc model nạp lỗi ở lần chạy đầu (tuỳ môi trường, lỗi ném ở FromPath hoặc muộn hơn ở
            // CreateBuilder): tắt tính năng cho tới khi khởi động lại.
            _loadFailed = true;
            LoadFailure = ex.GetType().Name + ": " + ex.Message;
            Log.NativeFailed(_logger, ex.GetType().Name);
            return AiErrors.SpeechUnavailable;
        }

        return text.ToString();
    }

    /// <summary>Nạp model một lần (an toàn đa luồng); lỗi nạp đánh dấu không dùng được, không ném ra ngoài.</summary>
    private WhisperFactory? TryGetFactory()
    {
        if (_factory is not null)
        {
            return _factory;
        }

        lock (_loadLock)
        {
            if (_factory is not null)
            {
                return _factory;
            }

            if (_loadFailed)
            {
                return null;
            }

            try
            {
                _factory = WhisperFactory.FromPath(_modelPath);
                var modelName = Path.GetFileName(_modelPath);
                Log.Loaded(_logger, modelName);
                return _factory;
            }
#pragma warning disable CA1031 // Mọi lỗi nạp (thiếu DLL native, tệp hỏng, CPU không hỗ trợ, chính sách chặn) chỉ tắt giọng nói.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                _loadFailed = true;
                LoadFailure = ex.GetType().Name + ": " + ex.Message;
                Log.LoadFailed(_logger, ex.GetType().Name);
                return null;
            }
        }
    }

    /// <summary>
    /// Các đoạn có tiếng người theo Silero VAD, hoặc <c>null</c> nếu không chạy được VAD (khi đó dùng nguyên khúc). Lỗi nạp
    /// model/thư viện VAD chỉ tắt bước VAD cho tới khi khởi động lại, không tắt chuyển giọng nói.
    /// </summary>
    private List<(TimeSpan Start, TimeSpan End)>? DetectSpeech(float[] samples)
    {
        var vad = TryGetVadFactory();
        if (vad is null)
        {
            return null;
        }

        try
        {
            using var processor = vad.CreateBuilder().WithThreshold(_options.VadThreshold).Build();
            var spans = new List<(TimeSpan Start, TimeSpan End)>();
            foreach (var segment in processor.DetectSpeech(samples))
            {
                spans.Add((segment.Start, segment.End));
            }

            return spans;
        }
#pragma warning disable CA1031 // VAD chỉ là bước phụ: lỗi bất kỳ thì bỏ VAD, vẫn chép nguyên khúc.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _vadFailed = true;
            Log.VadFailed(_logger, ex.GetType().Name);
            return null;
        }
    }

    private WhisperVadFactory? TryGetVadFactory()
    {
        if (_vadFactory is not null)
        {
            return _vadFactory;
        }

        lock (_loadLock)
        {
            if (_vadFactory is not null || _vadFailed)
            {
                return _vadFactory;
            }

            try
            {
                _vadFactory = WhisperVadFactory.FromPath(_vadModelPath);
                var vadName = Path.GetFileName(_vadModelPath);
                Log.Loaded(_logger, vadName);
                return _vadFactory;
            }
#pragma warning disable CA1031 // Lỗi nạp VAD chỉ tắt bước VAD.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                _vadFailed = true;
                Log.VadFailed(_logger, ex.GetType().Name);
                return null;
            }
        }
    }

    /// <summary>PCM 16-bit little-endian sang float [-1, 1) như Whisper cần.</summary>
    public static float[] ToFloatSamples(ReadOnlySpan<byte> pcm16)
    {
        var samples = new float[pcm16.Length / 2];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = (short)(pcm16[2 * i] | (pcm16[(2 * i) + 1] << 8)) / 32768f;
        }

        return samples;
    }

    /// <summary>Bỏ ký hiệu không phải lời nói Whisper hay chèn: <c>[BLANK_AUDIO]</c>, <c>(âm nhạc)</c>, <c>*tiếng ồn*</c>.</summary>
    public static string CleanSegment(string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        return
            trimmed.Length >= 2
            && (
                (trimmed[0] == '[' && trimmed[^1] == ']')
                || (trimmed[0] == '(' && trimmed[^1] == ')')
                || (trimmed[0] == '*' && trimmed[^1] == '*')
            )
            ? string.Empty
            : trimmed;
    }

    public void Dispose()
    {
        _factory?.Dispose();
        _vadFactory?.Dispose();
        _slots.Dispose();
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Information, Message = "Đã nạp model Whisper {Model}")]
        public static partial void Loaded(ILogger logger, string model);

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Không nạp được model Whisper ({ExceptionType}); tắt chuyển giọng nói"
        )]
        public static partial void LoadFailed(ILogger logger, string exceptionType);

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Thư viện native Whisper lỗi khi chạy ({ExceptionType}); tắt chuyển giọng nói"
        )]
        public static partial void NativeFailed(ILogger logger, string exceptionType);

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Không chạy được Silero VAD ({ExceptionType}); chép nguyên khúc, bỏ bước lọc tiếng nói"
        )]
        public static partial void VadFailed(ILogger logger, string exceptionType);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Chuyển giọng nói quá {Seconds} giây")]
        public static partial void TimedOut(ILogger logger, int seconds);
    }
}
