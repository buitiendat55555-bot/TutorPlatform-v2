using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Notifications.Abstractions;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Notifications;

/// <summary>Cài <see cref="INotificationService"/>: thêm vào DbContext hiện tại, xếp hàng đẩy realtime/push sau commit.</summary>
public sealed class NotificationService(
    IAppDbContext db,
    IQueryExecutor executor,
    IRealtimePublisher realtime,
    INotificationDelivery delivery,
    BookingSettings settings,
    TimeProvider time,
    INotificationRepository repository
) : INotificationService
{
    public NotificationDto Notify(Guid userId, NotificationType type, NotificationArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var (title, body) = NotificationContent.Build(type, args, settings.TimeZone);
        var notification = Notification.Create(
            userId,
            type,
            title,
            body,
            NotificationDataDto.From(args).ToJson(),
            time.GetUtcNow()
        );
        db.Add(notification);
        return Publish(notification);
    }

    public async Task<NotificationDto> NotifyNewMessageAsync(
        Guid recipientId,
        NewMessageNotice message,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(message);

        // Thông báo NewMessage chưa đọc của người nhận ít (mỗi hội thoại tối đa một nhờ gộp) ⇒ lọc hội thoại ở bộ nhớ.
        var unread = await executor.ToListAsync(
            db.Notifications.Where(n =>
                    n.UserId == recipientId
                    && n.Type == NotificationType.NewMessage
                    && n.ReadAt == null
                )
                .OrderByDescending(n => n.CreatedAt),
            cancellationToken
        );
        var existing = unread.FirstOrDefault(n =>
            NotificationDataDto.Parse(n.Data).ConversationId == message.ConversationId
        );

        var args = new NotificationArgs
        {
            ActorName = message.SenderName,
            Preview = NotificationContent.Preview(message.Type, message.Content, message.FileName),
            ConversationId = message.ConversationId,
            MessageId = message.MessageId,
            Count = existing is null
                ? 1
                : (NotificationDataDto.Parse(existing.Data).Count ?? 1) + 1,
        };
        if (existing is null)
        {
            return Notify(recipientId, NotificationType.NewMessage, args);
        }

        var (title, body) = NotificationContent.Build(
            NotificationType.NewMessage,
            args,
            settings.TimeZone
        );
        existing.Refresh(title, body, NotificationDataDto.From(args).ToJson(), time.GetUtcNow());
        if (await repository.TryRefreshUnreadAsync(existing, cancellationToken))
        {
            return Publish(existing);
        }

        // Người nhận vừa đánh dấu đã đọc song song: không gộp vào thông báo đã đọc, tạo bản mới đếm lại từ 1.
        return Notify(recipientId, NotificationType.NewMessage, args with { Count = 1 });
    }

    private NotificationDto Publish(Notification notification)
    {
        var dto = NotificationDto.From(notification);
        realtime.ToUser(notification.UserId, RealtimeEvents.NotificationReceived, dto);
        delivery.UnreadCountChanged(notification.UserId);
        delivery.Push(notification.UserId, dto);
        return dto;
    }
}
