using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Notifications;

/// <summary>Lỗi của thông báo (<c>notification.*</c>). Thông báo của người khác ⇒ như không tồn tại (chống IDOR).</summary>
public static class NotificationErrors
{
    public static Error NotFound { get; } =
        Error.NotFound("notification.not_found", Messages.NotificationNotFound);
}

// ---------- Danh sách ----------

/// <summary>Thông báo của tôi, mới nhất trước; <paramref name="UnreadOnly"/> chỉ lấy chưa đọc.</summary>
public sealed record ListNotificationsQuery(
    bool UnreadOnly = false,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<NotificationDto>>>;

public sealed class ListNotificationsQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<ListNotificationsQuery, Result<PagedResult<NotificationDto>>>
{
    public async ValueTask<Result<PagedResult<NotificationDto>>> Handle(
        ListNotificationsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var notifications = db.Notifications.Where(n => n.UserId == userId);
        if (query.UnreadOnly)
        {
            notifications = notifications.Where(n => n.ReadAt == null);
        }

        var page = await notifications
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
        return new PagedResult<NotificationDto>(
            page.Items.Select(NotificationDto.From).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }
}

// ---------- Số chưa đọc ----------

public sealed record GetUnreadNotificationCountQuery : IQuery<Result<UnreadCountDto>>;

public sealed class GetUnreadNotificationCountQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<GetUnreadNotificationCountQuery, Result<UnreadCountDto>>
{
    public async ValueTask<Result<UnreadCountDto>> Handle(
        GetUnreadNotificationCountQuery query,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var count = await executor.CountAsync(
            db.Notifications.Where(n => n.UserId == userId && n.ReadAt == null),
            cancellationToken
        );
        return new UnreadCountDto(count);
    }
}

// ---------- Đánh dấu đã đọc ----------

/// <summary>Đánh dấu một thông báo của tôi đã đọc (idempotent). Của người khác/không có → 404.</summary>
public sealed record MarkNotificationReadCommand(Guid NotificationId)
    : ICommand<Result<NotificationDto>>;

public sealed class MarkNotificationReadCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    INotificationDelivery delivery,
    TimeProvider time
) : ICommandHandler<MarkNotificationReadCommand, Result<NotificationDto>>
{
    public async ValueTask<Result<NotificationDto>> Handle(
        MarkNotificationReadCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var notification = await executor.FirstOrDefaultAsync(
            db.Notifications.Where(n => n.Id == command.NotificationId && n.UserId == userId),
            cancellationToken
        );
        if (notification is null)
        {
            return NotificationErrors.NotFound;
        }

        if (notification.MarkRead(time.GetUtcNow()))
        {
            delivery.UnreadCountChanged(userId);
            await db.SaveChangesAsync(cancellationToken);
        }

        return NotificationDto.From(notification);
    }
}

/// <summary>Đánh dấu mọi thông báo chưa đọc của tôi đã đọc; trả số chưa đọc còn lại (0).</summary>
public sealed record MarkAllNotificationsReadCommand : ICommand<Result<UnreadCountDto>>;

public sealed class MarkAllNotificationsReadCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    INotificationDelivery delivery,
    TimeProvider time
) : ICommandHandler<MarkAllNotificationsReadCommand, Result<UnreadCountDto>>
{
    public async ValueTask<Result<UnreadCountDto>> Handle(
        MarkAllNotificationsReadCommand command,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var unread = await executor.ToListAsync(
            db.Notifications.Where(n => n.UserId == userId && n.ReadAt == null),
            cancellationToken
        );
        if (unread.Count > 0)
        {
            var now = time.GetUtcNow();
            foreach (var notification in unread)
            {
                notification.MarkRead(now);
            }

            delivery.UnreadCountChanged(userId);
            await db.SaveChangesAsync(cancellationToken);
        }

        return new UnreadCountDto(0);
    }
}
