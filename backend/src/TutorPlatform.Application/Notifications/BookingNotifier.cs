using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Notifications;

/// <summary>Bên nhận thông báo của một lịch đặt.</summary>
[Flags]
public enum BookingRecipients
{
    None = 0,
    Student = 1,
    Tutor = 2,
    Both = Student | Tutor,
}

/// <summary>
/// Thông báo theo lịch đặt: tra id tài khoản gia sư, họ tên hai bên, tên môn rồi gọi
/// <see cref="INotificationService.Notify"/> cho từng bên — tên hiển thị là của <b>bên còn lại</b>. Gọi trong giao dịch
/// nghiệp vụ, trước lần lưu cuối. Thiếu tài khoản (đã xoá) ⇒ bỏ bên đó.
/// </summary>
public sealed class BookingNotifier(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    INotificationService notifications
)
{
    /// <summary>
    /// Báo <paramref name="type"/> cho <paramref name="recipients"/>. <paramref name="extra"/> bổ sung trường (buổi, số
    /// tiền, lý do...); <c>StartsAt</c> mặc định là buổi đầu của lịch; <c>RefundAmount</c> chỉ áp cho học viên.
    /// </summary>
    public async Task NotifyAsync(
        Booking booking,
        NotificationType type,
        BookingRecipients recipients,
        NotificationArgs? extra = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        if (recipients == BookingRecipients.None)
        {
            return;
        }

        var parties = await LoadAsync(booking, cancellationToken);
        var baseArgs = (extra ?? new NotificationArgs()) with
        {
            SubjectName = extra?.SubjectName ?? parties.SubjectName,
            StartsAt = extra?.StartsAt ?? FirstStart(booking),
            BookingId = booking.Id,
        };

        if (recipients.HasFlag(BookingRecipients.Student))
        {
            notifications.Notify(
                booking.StudentId,
                type,
                baseArgs with
                {
                    ActorName = extra?.ActorName ?? parties.TutorName,
                }
            );
        }

        if (recipients.HasFlag(BookingRecipients.Tutor) && parties.TutorUserId is { } tutorUserId)
        {
            notifications.Notify(
                tutorUserId,
                type,
                baseArgs with
                {
                    ActorName = extra?.ActorName ?? parties.StudentName,
                    RefundAmount = null,
                }
            );
        }
    }

    /// <summary>Báo <paramref name="type"/> cho người dùng tuỳ ý (vd. admin) về lịch này; tên hiển thị là học viên.</summary>
    public async Task NotifyUsersAsync(
        Booking booking,
        NotificationType type,
        IReadOnlyCollection<Guid> userIds,
        NotificationArgs? extra = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        ArgumentNullException.ThrowIfNull(userIds);
        if (userIds.Count == 0)
        {
            return;
        }

        var parties = await LoadAsync(booking, cancellationToken);
        var args = (extra ?? new NotificationArgs()) with
        {
            ActorName = extra?.ActorName ?? parties.StudentName,
            SubjectName = extra?.SubjectName ?? parties.SubjectName,
            StartsAt = extra?.StartsAt ?? FirstStart(booking),
            BookingId = booking.Id,
            RefundAmount = null,
        };
        foreach (var userId in userIds.Distinct())
        {
            notifications.Notify(userId, type, args);
        }
    }

    /// <summary>Id tài khoản gia sư của lịch (null nếu hồ sơ không còn).</summary>
    public async Task<BookingParties> LoadAsync(
        Booking booking,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        var tutorUserId = await executor.FirstOrDefaultAsync(
            db.TutorProfiles.Where(p => p.Id == booking.TutorProfileId)
                .Select(p => (Guid?)p.UserId),
            cancellationToken
        );
        var subject = await executor.FirstOrDefaultAsync(
            db.Subjects.Where(s => s.Id == booking.SubjectId).Select(s => s.Name),
            cancellationToken
        );
        var ids = tutorUserId is { } t ? new[] { booking.StudentId, t } : [booking.StudentId];
        var names = await executor.ToListAsync(
            users.Users.Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.FullName }),
            cancellationToken
        );
        return new BookingParties(
            tutorUserId,
            names.FirstOrDefault(n => n.Id == booking.StudentId)?.FullName,
            tutorUserId is null ? null : names.FirstOrDefault(n => n.Id == tutorUserId)?.FullName,
            subject
        );
    }

    private static DateTimeOffset? FirstStart(Booking booking) =>
        booking.Sessions.Count == 0 ? null : booking.FirstStartsAt;
}

/// <summary>Thông tin hai bên của lịch đặt dùng cho nội dung thông báo.</summary>
public sealed record BookingParties(
    Guid? TutorUserId,
    string? StudentName,
    string? TutorName,
    string? SubjectName
);
