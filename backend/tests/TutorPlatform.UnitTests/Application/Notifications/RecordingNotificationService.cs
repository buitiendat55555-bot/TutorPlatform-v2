using NSubstitute;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.UnitTests.Application.Notifications;

/// <summary>Một lần gọi <see cref="INotificationService"/> đã ghi lại.</summary>
internal sealed record SentNotification(Guid UserId, NotificationType Type, NotificationArgs Args);

/// <summary>
/// <see cref="INotificationService"/> giả cho test handler: ghi lại người nhận, loại và tham số (không chạm CSDL/realtime).
/// </summary>
internal sealed class RecordingNotificationService : INotificationService
{
    public List<SentNotification> Sent { get; } = [];

    public NotificationDto Notify(Guid userId, NotificationType type, NotificationArgs args)
    {
        Sent.Add(new SentNotification(userId, type, args));
        return new NotificationDto(
            Guid.CreateVersion7(),
            type,
            type.ToString(),
            type.ToString(),
            NotificationDataDto.From(args),
            DateTimeOffset.UnixEpoch,
            null,
            DateTimeOffset.UnixEpoch
        );
    }

    public Task<NotificationDto> NotifyNewMessageAsync(
        Guid recipientId,
        NewMessageNotice message,
        CancellationToken cancellationToken = default
    ) =>
        Task.FromResult(
            Notify(
                recipientId,
                NotificationType.NewMessage,
                new NotificationArgs
                {
                    ActorName = message.SenderName,
                    ConversationId = message.ConversationId,
                    MessageId = message.MessageId,
                }
            )
        );

    /// <summary>Các lần gọi theo loại.</summary>
    public List<SentNotification> OfType(NotificationType type) =>
        Sent.Where(s => s.Type == type).ToList();

    /// <summary><see cref="BookingNotifier"/> trên dữ liệu cho trước (mặc định rỗng — tên/môn không tra được).</summary>
    public BookingNotifier Notifier(
        IAppDbContext? db = null,
        IUserDirectory? users = null,
        IQueryExecutor? executor = null
    )
    {
        if (db is null)
        {
            db = Substitute.For<IAppDbContext>();
            db.TutorProfiles.Returns(_ => Array.Empty<TutorProfile>().AsQueryable());
            db.Subjects.Returns(_ => Array.Empty<Subject>().AsQueryable());
        }

        if (users is null)
        {
            users = Substitute.For<IUserDirectory>();
            users.Users.Returns(_ => Array.Empty<DirectoryUser>().AsQueryable());
        }

        return new BookingNotifier(db, users, executor ?? new EfQueryExecutor(), this);
    }
}
