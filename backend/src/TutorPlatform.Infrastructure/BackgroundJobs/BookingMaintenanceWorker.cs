using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai.Conversations;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Bookings.AutoComplete;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Bookings.Reminders;
using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Payouts;

namespace TutorPlatform.Infrastructure.BackgroundJobs;

/// <summary>
/// Job nền bảo trì lịch đặt (D9): chạy ngay khi khởi động rồi mỗi <see cref="ReminderOptions.Interval"/> (đồng hồ
/// <see cref="TimeProvider"/> — test tiến giờ được), mỗi vòng gửi <see cref="SendSessionRemindersCommand"/>,
/// <see cref="ExpirePendingBookingsCommand"/> (kèm hoàn tiền), <see cref="AutoCompleteSessionsCommand"/> (tự hoàn thành buổi gia sư không chốt), <see cref="ReleaseDuePayoutsCommand"/> (giải ngân), <see cref="CleanupOrphanChatAttachmentsCommand"/> (dọn đính kèm chat mồ côi) và <see cref="SweepExpiredClassroomsCommand"/> (dọn phòng học quá giờ, lưu ảnh chụp). Mỗi command một scope DI riêng (DbContext riêng: lô bị bỏ qua vì
/// xung đột không để lại thay đổi dở cho command sau). Exception chỉ được log, worker không dừng.
/// </summary>
public sealed partial class BookingMaintenanceWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<ReminderOptions> options,
    TimeProvider timeProvider,
    ILogger<BookingMaintenanceWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            LogDisabled(logger);
            return;
        }

        using var timer = new PeriodicTimer(settings.Interval, timeProvider);
        try
        {
            do
            {
                await RunOnceAsync(stoppingToken);
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Đang tắt ứng dụng.
        }
    }

    /// <summary>Một vòng: nhắc lịch rồi hết hạn lịch chờ; lỗi của bước này không chặn bước kia.</summary>
    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        await RunSafelyAsync(
            "SendSessionReminders",
            async sender =>
            {
                var result = await sender.Send(
                    new SendSessionRemindersCommand(settings.LeadTime, settings.BatchSize),
                    cancellationToken
                );
                if (result.Reminded + result.Failed > 0)
                {
                    LogReminders(logger, result.Reminded, result.Failed);
                }
            },
            cancellationToken
        );
        await RunSafelyAsync(
            "ExpirePendingBookings",
            async sender =>
            {
                var expired = await sender.Send(
                    new ExpirePendingBookingsCommand(settings.BatchSize),
                    cancellationToken
                );
                if (expired > 0)
                {
                    LogExpired(logger, expired);
                }
            },
            cancellationToken
        );
        await RunSafelyAsync(
            "AutoCompleteSessions",
            async sender =>
            {
                var completed = await sender.Send(
                    new AutoCompleteSessionsCommand(settings.BatchSize),
                    cancellationToken
                );
                if (completed > 0)
                {
                    LogAutoCompleted(logger, completed);
                }
            },
            cancellationToken
        );
        await RunSafelyAsync(
            "ReleaseDuePayouts",
            async sender =>
            {
                // Cỡ lô lấy từ Payments:ReleaseBatchSize (PayoutSettings).
                var released = await sender.Send(new ReleaseDuePayoutsCommand(), cancellationToken);
                if (released > 0)
                {
                    LogReleased(logger, released);
                }
            },
            cancellationToken
        );
        await RunSafelyAsync(
            "CleanupOrphanChatAttachments",
            async sender =>
            {
                var cleaned = await sender.Send(
                    new CleanupOrphanChatAttachmentsCommand(settings.BatchSize),
                    cancellationToken
                );
                if (cleaned > 0)
                {
                    LogChatAttachmentsCleaned(logger, cleaned);
                }
            },
            cancellationToken
        );
        await RunSafelyAsync(
            "CleanupAiConversations",
            async sender =>
            {
                var removed = await sender.Send(
                    new CleanupAiConversationsCommand(settings.BatchSize),
                    cancellationToken
                );
                if (removed > 0)
                {
                    LogAiConversationsCleaned(logger, removed);
                }
            },
            cancellationToken
        );
        await RunSafelyAsync(
            "SweepExpiredClassrooms",
            async sender =>
            {
                var swept = await sender.Send(
                    new SweepExpiredClassroomsCommand(),
                    cancellationToken
                );
                if (swept > 0)
                {
                    LogClassroomsSwept(logger, swept);
                }
            },
            cancellationToken
        );
        await RunSafelyAsync(
            "AutoSummarizeLectures",
            async sender =>
            {
                var created = await sender.Send(
                    new AutoSummarizeLecturesCommand(),
                    cancellationToken
                );
                if (created > 0)
                {
                    LogLectureSummaries(logger, created);
                }
            },
            cancellationToken
        );
        await RunSafelyAsync(
            "PurgeOldLectures",
            async sender =>
            {
                var purged = await sender.Send(new PurgeOldLecturesCommand(), cancellationToken);
                if (purged > 0)
                {
                    LogLecturesPurged(logger, purged);
                }
            },
            cancellationToken
        );
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Đã xoá {Count} cuộc trò chuyện AI quá hạn lưu"
    )]
    private static partial void LogAiConversationsCleaned(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Đã dọn {Count} phòng học quá giờ")]
    private static partial void LogClassroomsSwept(ILogger logger, int count);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Đã tạo {Count} tóm tắt buổi học tự động"
    )]
    private static partial void LogLectureSummaries(ILogger logger, int count);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Đã xoá {Count} đoạn lời giảng quá hạn lưu"
    )]
    private static partial void LogLecturesPurged(ILogger logger, int count);

    private async Task RunSafelyAsync(
        string step,
        Func<ISender, Task> action,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await action(scope.ServiceProvider.GetRequiredService<ISender>());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogStepFailed(logger, ex, step);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Job bảo trì lịch đặt đang tắt (Reminders:Enabled=false)"
    )]
    private static partial void LogDisabled(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Nhắc lịch: {Reminded} buổi đã gửi, {Failed} buổi lỗi"
    )]
    private static partial void LogReminders(ILogger logger, int reminded, int failed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Đã hết hạn {Count} lịch chờ xác nhận")]
    private static partial void LogExpired(ILogger logger, int count);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Đã tự hoàn thành {Count} buổi gia sư không chốt"
    )]
    private static partial void LogAutoCompleted(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Đã giải ngân {Count} buổi học")]
    private static partial void LogReleased(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Đã dọn {Count} đính kèm chat mồ côi")]
    private static partial void LogChatAttachmentsCleaned(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Job bảo trì lịch đặt lỗi ở bước {Step}")]
    private static partial void LogStepFailed(ILogger logger, Exception exception, string step);
}
