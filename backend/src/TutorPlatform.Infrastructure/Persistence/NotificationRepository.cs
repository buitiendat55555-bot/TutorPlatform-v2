using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Notifications.Abstractions;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary><see cref="INotificationRepository"/> bằng <c>ExecuteUpdateAsync</c> có điều kiện <c>read_at IS NULL</c>.</summary>
public sealed class NotificationRepository(AppDbContext db) : INotificationRepository
{
    public async Task<bool> TryRefreshUnreadAsync(
        Notification notification,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(notification);
        var entry = db.Entry(notification);
        if (entry.State == EntityState.Modified)
        {
            // Nội dung đi qua UPDATE có điều kiện bên dưới, không qua SaveChanges (UPDATE vô điều kiện theo id). Chấp nhận giá
            // trị hiện tại làm gốc TRƯỚC khi đặt Unchanged — nếu không EF hoàn nguyên các thuộc tính về giá trị cũ.
            entry.OriginalValues.SetValues(entry.CurrentValues);
            entry.State = EntityState.Unchanged;
        }

        var (id, title, body, data, createdAt, updatedAt) = (
            notification.Id,
            notification.Title,
            notification.Body,
            notification.Data,
            notification.CreatedAt,
            notification.UpdatedAt
        );
        var rows = await db
            .Notifications.Where(n => n.Id == id && n.ReadAt == null)
            .ExecuteUpdateAsync(
                s =>
                    s.SetProperty(n => n.Title, title)
                        .SetProperty(n => n.Body, body)
                        .SetProperty(n => n.Data, data)
                        .SetProperty(n => n.CreatedAt, createdAt)
                        .SetProperty(n => n.UpdatedAt, updatedAt),
                cancellationToken
            );
        return rows > 0;
    }

    public Task<int> MarkAllReadAsync(
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default
    )
    {
        var utc = now.ToUniversalTime();
        return db
            .Notifications.Where(n => n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, utc), cancellationToken);
    }
}
