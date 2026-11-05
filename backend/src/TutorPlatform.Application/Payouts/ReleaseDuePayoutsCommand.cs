using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Jobs;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Payouts;

/// <summary>
/// Giải ngân các buổi <see cref="PayoutStatus.ReleasePending"/> đã hết cửa sổ khiếu nại (<c>ReleaseAfter ≤ now</c>) —
/// job nền (P3/P4). Buổi bị khiếu nại đã chuyển <see cref="PayoutStatus.Disputed"/> nên không cần lọc khiếu nại riêng.
/// Tối đa <see cref="BatchSize"/> buổi (bỏ trống = <c>Payments:ReleaseBatchSize</c>), buổi đến hạn sớm nhất trước. Trả về
/// số buổi đã giải ngân.
/// </summary>
public sealed record ReleaseDuePayoutsCommand(int? BatchSize = null) : ICommand<int>;

/// <summary>
/// Mỗi buổi một giao dịch: nạp lại booking, <c>ReleaseSessionPayout</c>, lưu — đổi buổi học đánh dấu booking cha đã sửa
/// nên UPDATE <c>bookings</c> kiểm <c>xmin</c> — rồi ghi journal <c>Release</c>. Hai lần chạy song song cùng buổi: bên
/// sau chờ khoá dòng booking, thấy <c>xmin</c> đã đổi ⇒ <see cref="ConcurrencyConflictException"/> ⇒ rollback (không ghi
/// sổ); bên đọc sau khi bên kia commit thấy buổi đã <see cref="PayoutStatus.Released"/> ⇒ bỏ qua. Không bao giờ trả đôi.
/// Lỗi/exception của một buổi được log và ghi nhận ở <see cref="JobFailureTracker"/>, lô chạy tiếp; buổi lỗi liên tiếp
/// bị tạm bỏ qua để không chiếm chỗ của buổi khác trong lô sau.
/// </summary>
public sealed class ReleaseDuePayoutsCommandHandler(
    IBookingRepository bookings,
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    EscrowLedger escrow,
    PayoutSettings settings,
    TimeProvider timeProvider,
    JobFailureTracker failures,
    BookingNotifier notifier,
    ILogger<ReleaseDuePayoutsCommandHandler> logger
) : ICommandHandler<ReleaseDuePayoutsCommand, int>
{
    public const string JobName = "ReleaseDuePayouts";

    public async ValueTask<int> Handle(
        ReleaseDuePayoutsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var batchSize = command.BatchSize ?? settings.ReleaseBatchSize;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        var now = timeProvider.GetUtcNow();
        var skipped = failures.Skipped(JobName);
        var due = await executor.ToListAsync(
            db.BookingSessions.Where(s =>
                    s.PayoutStatus == PayoutStatus.ReleasePending
                    && s.ReleaseAfter <= now
                    && !skipped.Contains(s.Id)
                )
                .OrderBy(s => s.ReleaseAfter)
                .ThenBy(s => s.Id)
                .Take(batchSize)
                .Select(s => new DueSession(s.Id, s.BookingId)),
            cancellationToken
        );

        return await failures.ProcessAsync(
            JobName,
            due,
            s => s.SessionId,
            (session, ct) =>
                unitOfWork.ExecuteInTransactionAsync(
                    inner => ReleaseOneAsync(session, now, inner),
                    ct
                ),
            logger,
            cancellationToken
        );
    }

    private async Task<Result<bool>> ReleaseOneAsync(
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
            session = booking.ReleaseSessionPayout(due.SessionId, now);
        }
        catch (DomainException)
        {
            // Đã giải ngân/bị khiếu nại/chưa tới hạn khi đọc lại — không còn gì để làm.
            return false;
        }

        // Gia sư: số thực nhận (trừ phí theo % chốt trên booking, như EscrowLedger.ReleaseAsync).
        await notifier.NotifyAsync(
            booking,
            NotificationType.PayoutReleased,
            BookingRecipients.Tutor,
            new NotificationArgs
            {
                SessionId = session.Id,
                StartsAt = session.StartsAt,
                Amount =
                    session.Amount
                    - PayoutSettings.PlatformFee(
                        session.Amount,
                        booking.PlatformFeePercent ?? settings.PlatformFeePercent
                    ),
            },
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

        var posted = await escrow.ReleaseAsync(booking, session, cancellationToken);
        return posted.IsSuccess ? true : Result<bool>.Failure(posted.Error!);
    }

    private sealed record DueSession(Guid SessionId, Guid BookingId);
}
