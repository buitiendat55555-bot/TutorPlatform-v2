using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai.Documents;

namespace TutorPlatform.Infrastructure.Ai.Documents;

/// <summary>
/// Job nền xử lý tài liệu học (ADR 0005 mẫu): mỗi <c>AI:Documents:WorkerIntervalSeconds</c> gửi
/// <see cref="ProcessPendingDocumentsCommand"/> trong scope DI riêng. Lỗi chỉ được log, worker không dừng. Test tắt worker
/// (<c>AI:Documents:WorkerEnabled=false</c>) và gọi command trực tiếp.
/// </summary>
public sealed partial class DocumentIngestionWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<AiOptions> options,
    TimeProvider timeProvider,
    ILogger<DocumentIngestionWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value.Documents;
        if (
            !settings.WorkerEnabled
            || options.Value.GetProviderKind() == Application.Ai.AiProviderKind.Disabled
        )
        {
            return;
        }

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(settings.WorkerIntervalSeconds),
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
                new ProcessPendingDocumentsCommand(batchSize),
                cancellationToken
            );
            if (count > 0)
            {
                LogProcessed(logger, count);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Đã xử lý {Count} tài liệu học")]
    private static partial void LogProcessed(ILogger logger, int count);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Vòng xử lý tài liệu học bị lỗi ({ExceptionType})"
    )]
    private static partial void LogFailed(ILogger logger, string exceptionType);
}
