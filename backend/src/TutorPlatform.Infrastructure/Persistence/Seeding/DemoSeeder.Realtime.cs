using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Phần giai đoạn 4 của seed demo (qua Domain API, thời gian tương đối theo <see cref="TimeProvider"/>):
/// <list type="number">
/// <item>Hội thoại + tin nhắn tiếng Việt (<see cref="SeedData.Conversations"/>) — chỉ tạo khi cặp học viên/gia sư chưa
/// có hội thoại (unique theo cặp), mốc đã đọc đặt bằng <see cref="Conversation.MarkRead"/>.</item>
/// <item>Thông báo mẫu dựng từ dữ liệu demo thật (lịch chờ xác nhận, đã xác nhận, buổi đã giải ngân, khiếu nại đang mở,
/// tin nhắn gia sư chưa đọc) với nội dung từ <see cref="NotificationContent"/> như luồng thật, phần đã đọc/chưa đọc —
/// chỉ tạo khi chưa tài khoản demo nào có thông báo. Seed không đẩy realtime.</item>
/// </list>
/// </summary>
public sealed partial class DemoSeeder
{
    private async Task SeedRealtimeDataAsync(
        Dictionary<string, Guid> userIds,
        CancellationToken cancellationToken
    )
    {
        var conversations = await SeedConversationsAsync(userIds, cancellationToken);
        var notifications = await SeedNotificationsAsync(userIds, cancellationToken);
        LogRealtimeSeeded(conversations, notifications);
    }

    private async Task<int> SeedConversationsAsync(
        Dictionary<string, Guid> userIds,
        CancellationToken cancellationToken
    )
    {
        var now = timeProvider.GetUtcNow();
        var created = 0;
        foreach (var seed in SeedData.Conversations)
        {
            if (
                !userIds.TryGetValue(seed.StudentEmail, out var studentId)
                || !userIds.TryGetValue(seed.TutorEmail, out var tutorId)
                || !await db.StudentProfiles.AnyAsync(p => p.UserId == studentId, cancellationToken)
                || !await db.TutorProfiles.AnyAsync(p => p.UserId == tutorId, cancellationToken)
                || await db.Conversations.AnyAsync(
                    c => c.StudentId == studentId && c.TutorId == tutorId,
                    cancellationToken
                )
            )
            {
                continue;
            }

            var ordered = seed.Messages.OrderByDescending(m => m.MinutesAgo).ToList();
            var conversation = Conversation.Start(
                studentId,
                tutorId,
                now.AddMinutes(-ordered[0].MinutesAgo - 1)
            );
            db.Conversations.Add(conversation);

            DateTimeOffset? tutorReadUpTo = null;
            DateTimeOffset last = default;
            foreach (var item in ordered)
            {
                var sentAt = now.AddMinutes(-item.MinutesAgo);
                var message = conversation.PostMessage(
                    item.FromStudent ? studentId : tutorId,
                    MessageType.Text,
                    item.Content,
                    attachment: null,
                    sentAt
                );
                db.Messages.Add(message);
                last = sentAt;
                if (!item.FromStudent)
                {
                    // Gia sư trả lời ⇒ đã đọc mọi tin trước đó.
                    tutorReadUpTo = sentAt;
                }
            }

            conversation.MarkRead(studentId, last);
            if (seed.TutorHasReadAll)
            {
                conversation.MarkRead(tutorId, last);
            }
            else if (tutorReadUpTo is { } readUpTo)
            {
                conversation.MarkRead(tutorId, readUpTo);
            }

            created++;
        }

        await db.SaveChangesAsync(cancellationToken);
        return created;
    }

    private async Task<int> SeedNotificationsAsync(
        Dictionary<string, Guid> userIds,
        CancellationToken cancellationToken
    )
    {
        var demoUsers = userIds.Values.ToList();
        if (
            demoUsers.Count == 0
            || await db.Notifications.AnyAsync(n => demoUsers.Contains(n.UserId), cancellationToken)
        )
        {
            return 0;
        }

        var now = timeProvider.GetUtcNow();
        var names = await db
            .Users.Where(u => demoUsers.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);
        var subjects = await db.Subjects.ToDictionaryAsync(
            s => s.Id,
            s => s.Name,
            cancellationToken
        );
        var tutorUsers = await db
            .TutorProfiles.Where(t => demoUsers.Contains(t.UserId))
            .ToDictionaryAsync(t => t.Id, t => t.UserId, cancellationToken);
        var tutorProfileIds = tutorUsers.Keys.ToList();
        var bookings = await db
            .Bookings.AsNoTracking()
            .Include(b => b.Sessions)
            .Where(b =>
                demoUsers.Contains(b.StudentId) && tutorProfileIds.Contains(b.TutorProfileId)
            )
            .OrderBy(b => b.CreatedAt)
            .ToListAsync(cancellationToken);
        var disputes = await db
            .SessionDisputes.AsNoTracking()
            .Where(d => d.Status == DisputeStatus.Open && demoUsers.Contains(d.StudentId))
            .ToListAsync(cancellationToken);

        var created = 0;
        void Add(
            Guid userId,
            NotificationType type,
            NotificationArgs args,
            DateTimeOffset at,
            bool read
        )
        {
            var createdAt = at > now ? now : at;
            var (title, body) = NotificationContent.Build(type, args, bookingSettings.TimeZone);
            var notification = Notification.Create(
                userId,
                type,
                title,
                body,
                NotificationDataDto.From(args).ToJson(),
                createdAt
            );
            if (read)
            {
                var readAt = createdAt.AddMinutes(30);
                notification.MarkRead(readAt > now ? now : readAt);
            }

            db.Notifications.Add(notification);
            created++;
        }

        foreach (var booking in bookings)
        {
            var tutorUserId = tutorUsers[booking.TutorProfileId];
            var first = booking.Sessions.OrderBy(s => s.StartsAt).First();
            var paidAt = booking.PaidAt ?? booking.CreatedAt;
            var args = new NotificationArgs
            {
                SubjectName = subjects.GetValueOrDefault(booking.SubjectId),
                StartsAt = first.StartsAt,
                BookingId = booking.Id,
            };

            switch (booking.Status)
            {
                case BookingStatus.Pending:
                    Add(
                        tutorUserId,
                        NotificationType.BookingPaid,
                        args with
                        {
                            ActorName = names.GetValueOrDefault(booking.StudentId),
                        },
                        paidAt,
                        read: false
                    );
                    break;
                case BookingStatus.Confirmed:
                    Add(
                        tutorUserId,
                        NotificationType.BookingPaid,
                        args with
                        {
                            ActorName = names.GetValueOrDefault(booking.StudentId),
                        },
                        paidAt,
                        read: true
                    );
                    Add(
                        booking.StudentId,
                        NotificationType.BookingConfirmed,
                        args with
                        {
                            ActorName = names.GetValueOrDefault(tutorUserId),
                        },
                        paidAt.AddMinutes(10),
                        read: true
                    );
                    break;
            }

            foreach (
                var session in booking.Sessions.Where(s => s.PayoutStatus == PayoutStatus.Released)
            )
            {
                Add(
                    tutorUserId,
                    NotificationType.PayoutReleased,
                    args with
                    {
                        StartsAt = session.StartsAt,
                        SessionId = session.Id,
                        Amount = session.Amount - payoutSettings.PlatformFee(session.Amount),
                    },
                    session.ReleaseAfter ?? now,
                    read: true
                );
            }

            foreach (var dispute in disputes.Where(d => d.BookingId == booking.Id))
            {
                var session = booking.Sessions.Single(s => s.Id == dispute.SessionId);
                Add(
                    tutorUserId,
                    NotificationType.DisputeOpened,
                    args with
                    {
                        ActorName = names.GetValueOrDefault(booking.StudentId),
                        StartsAt = session.StartsAt,
                        SessionId = session.Id,
                        DisputeId = dispute.Id,
                    },
                    now,
                    read: false
                );
            }
        }

        foreach (var seed in SeedData.Conversations.Where(c => !c.TutorHasReadAll))
        {
            if (
                !userIds.TryGetValue(seed.StudentEmail, out var studentId)
                || !userIds.TryGetValue(seed.TutorEmail, out var tutorId)
            )
            {
                continue;
            }

            var conversation = await db
                .Conversations.AsNoTracking()
                .Include(c => c.Participants)
                .SingleOrDefaultAsync(
                    c => c.StudentId == studentId && c.TutorId == tutorId,
                    cancellationToken
                );
            if (conversation is null)
            {
                continue;
            }

            var readUpTo = conversation.Participants.Single(p => p.UserId == tutorId).LastReadAt;
            var unread = await db
                .Messages.AsNoTracking()
                .Where(m =>
                    m.ConversationId == conversation.Id
                    && m.SenderId == studentId
                    && (readUpTo == null || m.SentAt > readUpTo)
                )
                .OrderBy(m => m.SentAt)
                .ToListAsync(cancellationToken);
            if (unread.Count == 0)
            {
                continue;
            }

            var latest = unread[^1];
            Add(
                tutorId,
                NotificationType.NewMessage,
                new NotificationArgs
                {
                    ActorName = names.GetValueOrDefault(studentId),
                    Preview = NotificationContent.Preview(latest.Type, latest.Content, null),
                    ConversationId = conversation.Id,
                    MessageId = latest.Id,
                    Count = unread.Count,
                },
                latest.SentAt,
                read: false
            );
        }

        await db.SaveChangesAsync(cancellationToken);
        return created;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: thêm {Conversations} hội thoại mẫu, {Notifications} thông báo mẫu."
    )]
    private partial void LogRealtimeSeeded(int conversations, int notifications);
}
