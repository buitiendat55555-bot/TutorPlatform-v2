using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai.Matching;

namespace TutorPlatform.Infrastructure.Ai.Matching;

/// <summary>
/// Job nền đồng bộ embedding hồ sơ gia sư (A15): mỗi <c>AI:TutorEmbeddings:IntervalSeconds</c> (mặc định 30 s) gửi
/// <see cref="SyncTutorEmbeddingsCommand"/> trong scope DI riêng; chạy ngay một lần lúc khởi động (hồ sơ seed/đã duyệt trước đó
/// đang chờ). Ollama tắt thì lần sau thử lại. Lỗi chỉ log, worker không dừng. Test tắt worker và gọi command trực tiếp.
/// </summary>
public sealed partial class TutorEmbeddingSyncWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<AiOptions> options,
    TimeProvider timeProvider,
    ILogger<TutorEmbeddingSyncWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value.TutorEmbeddings;
        if (
            !settings.WorkerEnabled
            || options.Value.GetProviderKind() == Application.Ai.AiProviderKind.Disabled
        )
        {
            return;
        }

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(settings.IntervalSeconds),
            timeProvider
        );
        try
        {
            do
            {
                await RunOnceAsync(settings.BatchSize, stoppingToken);
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Đang tắt ứng dụng.
        }
    }

    private async Task RunOnceAsync(int batchSize, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var count = await sender.Send(
                new SyncTutorEmbeddingsCommand(batchSize),
                cancellationToken
            );
            if (count > 0)
            {
                LogSynced(logger, count);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // Job nền không được chết vì một vòng lỗi.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogFailed(logger, ex.GetType().Name);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Đã đồng bộ embedding {Count} hồ sơ gia sư"
    )]
    private static partial void LogSynced(ILogger logger, int count);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Vòng đồng bộ embedding gia sư bị lỗi ({ExceptionType})"
    )]
    private static partial void LogFailed(ILogger logger, string exceptionType);
}
