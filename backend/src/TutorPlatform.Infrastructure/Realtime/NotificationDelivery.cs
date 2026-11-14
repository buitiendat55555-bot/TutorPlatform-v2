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
    private readonly HashSet<Guid> _pendingUnread = [];

    /// <summary>
    /// Gom theo người nhận (M3): mỗi lần gọi xếp một việc sau commit, nhưng việc đầu tiên chạy sẽ "rút" toàn bộ người nhận
    /// đang chờ — một scope, một truy vấn <c>GROUP BY</c>, mỗi người đúng một lần đẩy; các việc còn lại thấy hàng đợi rỗng và
    /// bỏ qua. Rollback chỉ để lại vài người nhận dư (lần sau đếm lại vẫn đúng số thật).
    /// </summary>
    public void UnreadCountChanged(Guid userId)
    {
        _pendingUnread.Add(userId);
        dbContext.PostCommit.Enqueue(async ct =>
        {
            if (_pendingUnread.Count == 0)
            {
                return;
            }

            var userIds = _pendingUnread.ToList();
            _pendingUnread.Clear();
            Dictionary<Guid, int> counts;
            await using (var scope = scopeFactory.CreateAsyncScope())
            {
                counts = await scope
                    .ServiceProvider.GetRequiredService<AppDbContext>()
                    .Notifications.Where(n => userIds.Contains(n.UserId) && n.ReadAt == null)
                    .GroupBy(n => n.UserId)
                    .Select(g => new { UserId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.UserId, x => x.Count, ct);
            }

            foreach (var id in userIds)
            {
                await transport.SendToUsersAsync(
                    RealtimeEvents.UnreadCountChanged.Hub,
                    [id.ToString("D", CultureInfo.InvariantCulture)],
                    RealtimeEvents.UnreadCountChanged.Name,
                    counts.GetValueOrDefault(id),
                    ct
                );
            }
        });
    }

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
