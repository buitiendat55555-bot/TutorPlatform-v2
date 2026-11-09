using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>Kết quả một lần thăm dò máy chạy mô hình.</summary>
public sealed record AiProbeResult(bool Reachable, bool ChatModelReady, bool EmbeddingModelReady);

/// <summary>Thăm dò máy chạy mô hình (Ollama thật hoặc giả lập).</summary>
public interface IAiProbe
{
    Task<AiProbeResult> ProbeAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Tình trạng AI = kết quả thăm dò (đệm 15 giây) + ngắt mạch: 3 lỗi kết nối liên tiếp ⇒ mở 30 giây, trong thời gian đó từ
/// chối ngay (503) thay vì để mỗi yêu cầu chờ hết timeout. Hết 30 giây thì thăm dò lại; thành công mới đóng mạch.
/// </summary>
public sealed class AiAvailability(
    AiSettings settings,
    IAiProbe probe,
    TimeProvider time,
    ILogger<AiAvailability> logger
) : IAiAvailability, IDisposable
{
    public const int FailureThreshold = 3;
    public static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan CircuitOpenDuration = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _probeLock = new(1, 1);
    private readonly Lock _stateLock = new();
    private AiAvailabilitySnapshot? _last;
    private int _failures;
    private DateTimeOffset? _circuitOpenUntil;

    public async Task<AiAvailabilitySnapshot> GetAsync(
        CancellationToken cancellationToken = default
    )
    {
        var now = time.GetUtcNow();
        if (settings.Provider == AiProviderKind.Disabled)
        {
            return Build(now, enabled: false, new AiProbeResult(false, false, false), false);
        }

        lock (_stateLock)
        {
            if (_circuitOpenUntil is { } until && now < until)
            {
                return Build(now, true, new AiProbeResult(false, false, false), true);
            }
        }

        var cached = _last;
        if (cached is not null && now - cached.CheckedAt < CacheDuration)
        {
            return cached;
        }

        await _probeLock.WaitAsync(cancellationToken);
        try
        {
            now = time.GetUtcNow();
            cached = _last;
            if (cached is not null && now - cached.CheckedAt < CacheDuration)
            {
                return cached;
            }

            AiProbeResult result;
            try
            {
                result = await probe.ProbeAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                AiLog.ProbeFailed(logger, ex.GetType().Name);
                result = new AiProbeResult(false, false, false);
            }

            if (result.Reachable)
            {
                ReportSuccess();
            }

            var snapshot = Build(now, true, result, false);
            _last = snapshot;
            return snapshot;
        }
        finally
        {
            _probeLock.Release();
        }
    }

    public void ReportSuccess()
    {
        lock (_stateLock)
        {
            _failures = 0;
            _circuitOpenUntil = null;
        }
    }

    public void Dispose() => _probeLock.Dispose();

    public void ReportConnectionFailure()
    {
        lock (_stateLock)
        {
            _failures++;
            if (_failures >= FailureThreshold)
            {
                _circuitOpenUntil = time.GetUtcNow() + CircuitOpenDuration;
                _failures = 0;
                _last = null;
                AiLog.CircuitOpened(logger, CircuitOpenDuration.TotalSeconds, FailureThreshold);
            }
        }
    }

    private AiAvailabilitySnapshot Build(
        DateTimeOffset now,
        bool enabled,
        AiProbeResult result,
        bool circuitOpen
    ) =>
        new(
            enabled,
            result.Reachable,
            result.ChatModelReady,
            result.EmbeddingModelReady,
            circuitOpen,
            settings.Provider.ToString(),
            settings.ChatModel,
            settings.EmbeddingModel,
            now
        );
}
