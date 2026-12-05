using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai.Study;

namespace TutorPlatform.Infrastructure.BackgroundJobs;

/// <summary>
/// Soạn bài ôn chạy nền (Đợt 8): đọc tuần tự <see cref="SessionReviewJobs"/>, mỗi việc chạy
/// <see cref="SessionReviewJobRunner"/> trong một scope DI riêng. Tuần tự vì GPU chỉ chạy một model một lúc; lỗi một việc
/// chỉ được log (không chứa nội dung lời giảng), worker không dừng.
/// </summary>
public sealed partial class SessionReviewWorker(
    SessionReviewJobs jobs,
    IServiceScopeFactory scopeFactory,
    ILogger<SessionReviewWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var jobId in jobs.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    await scope
                        .ServiceProvider.GetRequiredService<SessionReviewJobRunner>()
                        .RunAsync(jobId, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogJobCrashed(logger, jobId, ex.GetType().Name);
                    await NotifyCrashedAsync(jobId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Dừng ứng dụng: việc đang chờ bị bỏ (trạng thái chỉ nằm trong bộ nhớ).
        }
    }

    /// <summary>Scope mới: DbContext của việc vừa sập có thể còn giữ thực thể lưu hỏng.</summary>
    private async Task NotifyCrashedAsync(Guid jobId)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope
                .ServiceProvider.GetRequiredService<SessionReviewJobRunner>()
                .NotifyCrashedAsync(jobId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogNotifyFailed(logger, jobId, ex.GetType().Name);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Không lưu được thông báo lỗi của bài ôn {JobId}: {ExceptionType}"
    )]
    private static partial void LogNotifyFailed(ILogger logger, Guid jobId, string exceptionType);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Lỗi khi soạn bài ôn {JobId}: {ExceptionType}"
    )]
    private static partial void LogJobCrashed(ILogger logger, Guid jobId, string exceptionType);
}
