using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>
/// <see cref="INotificationDelivery"/> xếp việc vào <see cref="PostCommitActions"/> của DbContext trong scope (chạy sau
/// commit, bỏ khi rollback). Số chưa đọc đếm bằng scope/DbContext MỚI sau commit nên phản ánh đúng dữ liệu đã lưu (kể cả
/// nhiều thông báo cùng giao dịch).
/// </summary>
public sealed partial class NotificationDelivery(
    AppDbContext dbContext,
    IServiceScopeFactory scopeFactory,
    IRealtimeTransport transport,
    IPushSender push,
    ILogger<NotificationDelivery> logger
) : INotificationDelivery
{
    public void UnreadCountChanged(Guid userId) =>
        dbContext.PostCommit.Enqueue(async ct =>
        {
            int count;
            await using (var scope = scopeFactory.CreateAsyncScope())
            {
                count = await scope
                    .ServiceProvider.GetRequiredService<AppDbContext>()
                    .Notifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, ct);
            }

            await transport.SendToUsersAsync(
                RealtimeEvents.UnreadCountChanged.Hub,
                [userId.ToString("D", CultureInfo.InvariantCulture)],
                RealtimeEvents.UnreadCountChanged.Name,
                count,
                ct
            );
        });

    public void Push(Guid userId, NotificationDto notification)
    {
        ArgumentNullException.ThrowIfNull(notification);
        var message = new PushMessage(
            notification.Id,
            notification.Type,
            notification.Title,
            notification.Body,
            notification.Data
        );
        dbContext.PostCommit.Enqueue(async ct =>
        {
            try
            {
                await push.SendAsync(userId, message, ct);
            }
#pragma warning disable CA1031 // Dữ liệu đã commit: push lỗi chỉ ghi log.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogPushFailed(logger, ex.GetType().Name, notification.Id);
            }
        });
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Gửi push cho thông báo {NotificationId} lỗi: {ErrorType}"
    )]
    private static partial void LogPushFailed(
        ILogger logger,
        string errorType,
        Guid notificationId
    );
}

/// <summary>Push cục bộ: không gửi gì (FCM ở GD6/GD8). Chỉ ghi log mức Debug (không ghi nội dung).</summary>
public sealed partial class NoOpPushSender(ILogger<NoOpPushSender> logger) : IPushSender
{
    public Task SendAsync(
        Guid userId,
        PushMessage message,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(message);
        LogSkipped(logger, message.NotificationId);
        return Task.CompletedTask;
    }

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Bỏ qua push thông báo {NotificationId} (chưa cấu hình nhà cung cấp push)"
    )]
    private static partial void LogSkipped(ILogger logger, Guid notificationId);
}
