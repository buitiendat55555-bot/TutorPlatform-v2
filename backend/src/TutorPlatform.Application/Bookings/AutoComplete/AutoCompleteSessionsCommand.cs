using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Jobs;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Bookings.AutoComplete;

/// <summary>
/// Tự hoàn thành buổi gia sư không chốt (job nền): buổi <see cref="SessionStatus.Scheduled"/> +
/// <see cref="PayoutStatus.Held"/> của lịch <see cref="BookingStatus.Confirmed"/> hoặc <see cref="BookingStatus.Cancelled"/>
/// đã kết thúc từ <c>Payments:AutoCompleteAfterHours</c> (mặc định 48) giờ ⇒ <c>Completed</c> (đánh dấu tự động) ⇒
/// <see cref="PayoutStatus.ReleasePending"/> với cửa sổ khiếu nại như thường; job giải ngân trả gia sư sau đó. Chống
/// tiền escrow kẹt mãi khi gia sư quên chốt. Tối đa <see cref="BatchSize"/> buổi, kết thúc sớm nhất trước. Trả về số buổi
/// đã tự hoàn thành.
/// </summary>
public sealed record AutoCompleteSessionsCommand(int BatchSize = 100) : ICommand<int>;

/// <summary>
/// Mỗi buổi một giao dịch: nạp lại booking, <c>AutoCompleteSession</c>, lưu (kiểm <c>xmin</c> — gia sư chốt song song thì
/// một bên nhận xung đột, lần chạy sau đọc lại). Không ghi sổ: tiền vẫn ở Escrow tới khi giải ngân. Lỗi một buổi không
/// chặn buổi khác (<see cref="JobFailureTracker"/>).
/// </summary>
public sealed class AutoCompleteSessionsCommandHandler(
    IBookingRepository bookings,
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    BookingSettings settings,
    JobFailureTracker failures,
    BookingNotifier notifier,
    IGamificationService gamification,
    ILogger<AutoCompleteSessionsCommandHandler> logger
) : ICommandHandler<AutoCompleteSessionsCommand, int>
{
    public const string JobName = "AutoCompleteSessions";

    public async ValueTask<int> Handle(
        AutoCompleteSessionsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(command.BatchSize);

        var now = timeProvider.GetUtcNow();
        var endedBefore = now - settings.Policy.AutoCompleteAfter;
        var skipped = failures.Skipped(JobName);
        var due = await executor.ToListAsync(
            (
                from s in db.BookingSessions
                join b in db.Bookings on s.BookingId equals b.Id
                where
                    s.Status == SessionStatus.Scheduled
                    && s.PayoutStatus == PayoutStatus.Held
                    && s.EndsAt <= endedBefore
                    && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Cancelled)
                    && !skipped.Contains(s.Id)
                orderby s.EndsAt, s.Id
                select new DueSession(s.Id, s.BookingId)
            ).Take(command.BatchSize),
            cancellationToken
        );

        return await failures.ProcessAsync(
            JobName,
            due,
            s => s.SessionId,
            (session, ct) =>
                unitOfWork.ExecuteInTransactionAsync(
                    inner => CompleteOneAsync(session, now, inner),
                    ct
                ),
            logger,
            cancellationToken
        );
    }

    private async Task<Result<bool>> CompleteOneAsync(
        DueSession due,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var booking = await bookings.GetByIdAsync(due.BookingId, cancellationToken);
        if (booking is null)
        {
            return false;
        }

        BookingSession session;
        try
        {
            session = booking.AutoCompleteSession(due.SessionId, now, settings.Policy);
        }
        catch (DomainException)
        {
            // Gia sư vừa chốt / lịch đổi trạng thái khi đọc lại — không còn gì để làm.
            return false;
        }

        await notifier.NotifyAsync(
            booking,
            NotificationType.SessionAutoCompleted,
            BookingRecipients.Both,
            new NotificationArgs { SessionId = session.Id, StartsAt = session.StartsAt },
            cancellationToken
        );

        await gamification.AwardSessionCompletedAsync(
            db,
            executor,
            booking,
            session.Id,
            cancellationToken
        );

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

        return true;
    }

    private sealed record DueSession(Guid SessionId, Guid BookingId);
}
