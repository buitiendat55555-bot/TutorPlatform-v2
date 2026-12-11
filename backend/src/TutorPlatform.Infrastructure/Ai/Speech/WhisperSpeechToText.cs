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
/// </summary>
public sealed partial class WhisperSpeechToText : ISpeechToText, IDisposable
{
    private readonly AiSpeechOptions _options;
    private readonly AiSettings _settings;
    private readonly string _modelPath;
    private readonly ILogger<WhisperSpeechToText> _logger;
    private readonly SemaphoreSlim _slots;
    private readonly object _loadLock = new();
    private WhisperFactory? _factory;
    private volatile bool _loadFailed;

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
        _slots = new SemaphoreSlim(_options.MaxConcurrent, _options.MaxConcurrent);
    }

    public bool IsAvailable =>
        _options.Enabled
        && _settings.Provider != AiProviderKind.Disabled
        && !_loadFailed
        && (_factory is not null || File.Exists(_modelPath));

    public async Task<Result<string>> TranscribeAsync(
        ReadOnlyMemory<byte> pcm16,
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
                return await RunAsync(pcm16, deadline.Token);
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
        CancellationToken cancellationToken
    )
    {
        var factory = TryGetFactory();
        if (factory is null)
        {
            return AiErrors.SpeechUnavailable;
        }

        // Đợt 10: khúc im lặng (micro máy ảo, mic tắt) không chạy Whisper — Whisper gặp im lặng hay bịa câu cuối video.
        if (SpeechGuards.IsNearSilent(pcm16.Span))
        {
            return string.Empty;
        }

        var samples = ToFloatSamples(pcm16.Span);
        var text = new StringBuilder();
        try
        {
            await using var processor = factory
                .CreateBuilder()
                .WithLanguage(_options.Language)
                .Build();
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

        [LoggerMessage(Level = LogLevel.Warning, Message = "Chuyển giọng nói quá {Seconds} giây")]
        public static partial void TimedOut(ILogger logger, int seconds);
    }
}
