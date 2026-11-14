using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Jobs;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Bookings.Reminders;

/// <summary>
/// Nhắc lịch (D9): mỗi buổi <see cref="SessionStatus.Scheduled"/> của booking <see cref="BookingStatus.Confirmed"/>
/// bắt đầu trong [bây giờ, bây giờ + <see cref="LeadTime"/>] và chưa nhắc → email cho học viên và gia sư. Xử lý tối đa
/// <see cref="BatchSize"/> buổi mỗi lần gọi (job nền gọi định kỳ).
/// </summary>
public sealed record SendSessionRemindersCommand(TimeSpan LeadTime, int BatchSize = 100)
    : ICommand<SessionRemindersResult>;

/// <summary>Kết quả một lần chạy.</summary>
/// <param name="Reminded">Số buổi đã gửi đủ email cho cả hai bên.</param>
/// <param name="Failed">Số buổi gửi lỗi (bỏ đánh dấu để lần sau thử lại).</param>
/// <param name="Skipped">Có buổi bị bỏ qua vì instance khác/thao tác khác vừa sửa cùng booking.</param>
/// <param name="Abandoned">
/// Số buổi bỏ nhắc hẳn vì thiếu thông tin học viên/gia sư (tài khoản/hồ sơ đã mất): giữ cờ đã nhắc để không thử lại vô hạn.
/// </param>
public sealed record SessionRemindersResult(
    int Reminded,
    int Failed,
    bool Skipped,
    int Abandoned = 0
);

/// <summary>
/// Chống gửi đôi khi chạy nhiều instance: MỖI BUỔI một giao dịch (M4) đánh dấu <see cref="BookingSession.ReminderSent"/> và LƯU TRƯỚC
/// khi gửi. Lưu đi kèm kiểm tra <c>xmin</c> của booking cha (xem <c>AppDbContext.TouchModifiedBookings</c>) nên nếu
/// instance khác đã "giữ chỗ" cùng booking trước, lần lưu này ném <see cref="ConcurrencyConflictException"/> và chỉ buổi đó
/// bị bỏ qua — các buổi khác vẫn được nhắc. Gửi lỗi thì bỏ đánh dấu để lần chạy sau thử lại. Đánh đổi: tiến trình
/// chết giữa "giữ chỗ" và gửi thì buổi đó không được nhắc (at-most-once) — chấp nhận được cho email nhắc.
/// </summary>
public sealed partial class SendSessionRemindersCommandHandler(
    IBookingRepository bookings,
    IUnitOfWork unitOfWork,
    JobFailureTracker failures,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    IEmailTemplates templates,
    IEmailSender emailSender,
    TimeProvider timeProvider,
    BookingSettings settings,
    INotificationService notifications,
    ILogger<SendSessionRemindersCommandHandler> logger
) : ICommandHandler<SendSessionRemindersCommand, SessionRemindersResult>
{
    public const string JobName = "SendSessionReminders";

    public async ValueTask<SessionRemindersResult> Handle(
        SendSessionRemindersCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(command.BatchSize);

        var now = timeProvider.GetUtcNow();
        var until = now + command.LeadTime;
        var due = (
            await bookings.GetDueForReminderAsync(now, until, command.BatchSize, cancellationToken)
        )
            .SelectMany(b =>
                b.Sessions.Where(s => IsDue(b, s, now, until)).Select(s => (Booking: b, Session: s))
            )
            .OrderBy(x => x.Session.StartsAt)
            .Take(command.BatchSize)
            .ToList();
        if (due.Count == 0)
        {
            return new SessionRemindersResult(0, 0, false);
        }

        var details = await LoadDetailsAsync(
            due.Select(x => x.Booking).Distinct().ToList(),
            cancellationToken
        );
        var items = due.Select(x => (BookingId: x.Booking.Id, SessionId: x.Session.Id)).ToList();

        // Mỗi buổi một giao dịch (M4): xmin lệch ở một booking chỉ bỏ buổi đó, không bỏ cả lô.
        var reminded = 0;
        var failed = 0;
        var abandoned = 0;
        var skipped = false;
        await failures.ProcessAsync(
            JobName,
            items,
            item => item.SessionId,
            async (item, ct) =>
            {
                var claim = await unitOfWork.ExecuteInTransactionAsync(
                    inner => ClaimAsync(item.BookingId, item.SessionId, now, until, details, inner),
                    ct
                );
                if (claim.IsFailure)
                {
                    skipped = true;
                    LogBatchSkipped(logger, 1);
                    return claim.Error!;
                }

                if (claim.Value is not { } claimed)
                {
                    return false;
                }

                switch (await SendBothAsync(claimed.Booking, claimed.Session, details, ct))
                {
                    case SendOutcome.Failed:
                        failed++;
                        await unitOfWork.ExecuteInTransactionAsync(
                            inner => ReleaseAsync(item.BookingId, item.SessionId, inner),
                            ct
                        );
                        break;
                    case SendOutcome.MissingParty:
                        // Lần sau cũng không có dữ liệu: giữ cờ đã nhắc, không chọn lại buổi này mãi.
                        abandoned++;
                        break;
                    default:
                        reminded++;
                        break;
                }

                return true;
            },
            logger,
            cancellationToken
        );

        return new SessionRemindersResult(reminded, failed, skipped, abandoned);
    }

    /// <summary>
    /// Giữ chỗ một buổi (đánh dấu đã nhắc + thông báo trong ứng dụng, một lần lưu có kiểm <c>xmin</c>). <c>null</c> = không
    /// còn cần nhắc (booking/buổi đã đổi). Xung đột ⇒ lỗi để <see cref="IUnitOfWork"/> rollback và dọn DbContext.
    /// </summary>
    private async Task<Result<(Booking Booking, BookingSession Session)?>> ClaimAsync(
        Guid bookingId,
        Guid sessionId,
        DateTimeOffset now,
        DateTimeOffset until,
        ReminderDetails details,
        CancellationToken cancellationToken
    )
    {
        var booking = await bookings.GetByIdAsync(bookingId, cancellationToken);
        var session = booking?.Sessions.FirstOrDefault(s => s.Id == sessionId);
        if (booking is null || session is null || !IsDue(booking, session, now, until))
        {
            return Result<(Booking, BookingSession)?>.Success(null);
        }

        session.MarkReminderSent();
        AddInAppReminders(booking, session, details);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return BookingErrors.ConcurrencyConflict;
        }
        catch (TransientDatabaseConflictException)
        {
            return BookingErrors.ConcurrencyConflict;
        }

        return Result<(Booking, BookingSession)?>.Success((booking, session));
    }

    /// <summary>Email gửi lỗi: bỏ cờ để lần chạy sau thử lại. Booking vừa bị sửa ⇒ giữ cờ (không nhắc lại).</summary>
    private async Task<Result<bool>> ReleaseAsync(
        Guid bookingId,
        Guid sessionId,
        CancellationToken cancellationToken
    )
    {
        var booking = await bookings.GetByIdAsync(bookingId, cancellationToken);
        var session = booking?.Sessions.FirstOrDefault(s => s.Id == sessionId);
        if (session is null)
        {
            return false;
        }

        session.ClearReminderSent();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            LogRetryResetLost(logger, 1);
            return BookingErrors.ConcurrencyConflict;
        }

        return true;
    }

    /// <summary>
    /// Thông báo <see cref="NotificationType.SessionReminder"/> cho cả hai bên (thiếu bên nào thì bỏ bên đó). Email gửi lỗi ⇒
    /// buổi được nhắc lại lần sau và có thể có thêm một thông báo trong ứng dụng (chấp nhận, hiếm).
    /// </summary>
    private void AddInAppReminders(Booking booking, BookingSession session, ReminderDetails details)
    {
        var studentName = details.Users.GetValueOrDefault(booking.StudentId)?.FullName;
        var tutorUserId = details.TutorUserIds.TryGetValue(booking.TutorProfileId, out var id)
            ? id
            : (Guid?)null;
        var tutorName = tutorUserId is { } t ? details.Users.GetValueOrDefault(t)?.FullName : null;
        var args = new NotificationArgs
        {
            SubjectName = details.Subjects.GetValueOrDefault(booking.SubjectId),
            StartsAt = session.StartsAt,
            BookingId = booking.Id,
            SessionId = session.Id,
        };
        if (details.Users.ContainsKey(booking.StudentId))
        {
            notifications.Notify(
                booking.StudentId,
                NotificationType.SessionReminder,
                args with
                {
                    ActorName = tutorName,
                }
            );
        }

        if (tutorUserId is { } tutor && details.Users.ContainsKey(tutor))
        {
            notifications.Notify(
                tutor,
                NotificationType.SessionReminder,
                args with
                {
                    ActorName = studentName,
                }
            );
        }
    }

    private static bool IsDue(
        Booking booking,
        BookingSession session,
        DateTimeOffset from,
        DateTimeOffset to
    ) =>
        booking.Status == BookingStatus.Confirmed
        && session.Status == SessionStatus.Scheduled
        && !session.ReminderSent
        && session.StartsAt >= from
        && session.StartsAt <= to;

    private enum SendOutcome
    {
        Sent,
        Failed,
        MissingParty,
    }

    private async Task<SendOutcome> SendBothAsync(
        Booking booking,
        BookingSession session,
        ReminderDetails details,
        CancellationToken cancellationToken
    )
    {
        if (
            !details.TutorUserIds.TryGetValue(booking.TutorProfileId, out var tutorUserId)
            || !details.Users.TryGetValue(booking.StudentId, out var student)
            || !details.Users.TryGetValue(tutorUserId, out var tutor)
        )
        {
            LogMissingParty(logger, booking.Id);
            return SendOutcome.MissingParty;
        }

        var subject = details.Subjects.GetValueOrDefault(booking.SubjectId, string.Empty);
        var localStart = TimeZoneInfo.ConvertTime(session.StartsAt, settings.TimeZone);
        var messages = new[]
        {
            templates.SessionReminder(
                new SessionReminderEmail(
                    student.Email,
                    student.FullName,
                    ToTutor: false,
                    tutor.FullName,
                    subject,
                    localStart,
                    session.DurationMinutes,
                    booking.Id
                )
            ),
            templates.SessionReminder(
                new SessionReminderEmail(
                    tutor.Email,
                    tutor.FullName,
                    ToTutor: true,
                    student.FullName,
                    subject,
                    localStart,
                    session.DurationMinutes,
                    booking.Id
                )
            ),
        };

        var ok = true;
        foreach (var message in messages)
        {
            try
            {
                await emailSender.SendAsync(message, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Không ghi địa chỉ/nội dung mail.
                LogSendFailed(logger, ex, session.Id);
                ok = false;
            }
        }

        return ok ? SendOutcome.Sent : SendOutcome.Failed;
    }

    private async Task<ReminderDetails> LoadDetailsAsync(
        IReadOnlyCollection<Booking> due,
        CancellationToken cancellationToken
    )
    {
        var tutorIds = due.Select(b => b.TutorProfileId).Distinct().ToList();
        var subjectIds = due.Select(b => b.SubjectId).Distinct().ToList();

        var tutorUsers = await executor.ToListAsync(
            db.TutorProfiles.Where(p => tutorIds.Contains(p.Id))
                .Select(p => new KeyValuePair<Guid, Guid>(p.Id, p.UserId)),
            cancellationToken
        );
        var subjects = await executor.ToListAsync(
            db.Subjects.Where(s => subjectIds.Contains(s.Id))
                .Select(s => new KeyValuePair<Guid, string>(s.Id, s.Name)),
            cancellationToken
        );
        var userIds = due.Select(b => b.StudentId)
            .Concat(tutorUsers.Select(t => t.Value))
            .ToHashSet();
        var directory = await users.GetByIdsAsync(userIds, cancellationToken);

        return new ReminderDetails(
            tutorUsers.ToDictionary(t => t.Key, t => t.Value),
            subjects.ToDictionary(s => s.Key, s => s.Value),
            directory
        );
    }

    private sealed record ReminderDetails(
        IReadOnlyDictionary<Guid, Guid> TutorUserIds,
        IReadOnlyDictionary<Guid, string> Subjects,
        IReadOnlyDictionary<Guid, DirectoryUser> Users
    );

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Bỏ qua lô nhắc lịch {Count} buổi: booking vừa được instance/thao tác khác sửa"
    )]
    private static partial void LogBatchSkipped(ILogger logger, int count);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không gửi được email nhắc lịch cho buổi {SessionId}; sẽ thử lại lần sau"
    )]
    private static partial void LogSendFailed(ILogger logger, Exception exception, Guid sessionId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không bỏ được cờ nhắc lịch của {Count} buổi gửi lỗi (booking vừa bị sửa)"
    )]
    private static partial void LogRetryResetLost(ILogger logger, int count);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Thiếu thông tin học viên/gia sư của booking {BookingId}, bỏ nhắc lịch (không thử lại)"
    )]
    private static partial void LogMissingParty(ILogger logger, Guid bookingId);
}
