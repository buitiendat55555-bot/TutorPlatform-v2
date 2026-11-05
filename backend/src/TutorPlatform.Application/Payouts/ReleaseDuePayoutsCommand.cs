using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Disputes;

namespace TutorPlatform.Application.Payouts;

/// <summary>
/// Giải ngân các buổi <see cref="PayoutStatus.ReleasePending"/> đã hết cửa sổ khiếu nại (<c>ReleaseAfter ≤ now</c>), không
/// có khiếu nại mở (P3/P4) — job nền. Tối đa <see cref="BatchSize"/> buổi (bỏ trống = <c>Payments:ReleaseBatchSize</c>),
/// buổi đến hạn sớm nhất trước. Trả về số buổi đã giải ngân.
/// </summary>
public sealed record ReleaseDuePayoutsCommand(int? BatchSize = null) : ICommand<int>;

/// <summary>
/// Mỗi buổi một giao dịch: nạp lại booking, <c>ReleaseSessionPayout</c>, lưu — đổi buổi học đánh dấu booking cha đã sửa
/// nên UPDATE <c>bookings</c> kiểm <c>xmin</c> — rồi ghi journal <c>Release</c>. Hai lần chạy song song cùng buổi: bên
/// sau chờ khoá dòng booking, thấy <c>xmin</c> đã đổi ⇒ <see cref="ConcurrencyConflictException"/> ⇒ rollback (không ghi
/// sổ); bên đọc sau khi bên kia commit thấy buổi đã <see cref="PayoutStatus.Released"/> ⇒ bỏ qua. Không bao giờ trả đôi.
/// </summary>
public sealed partial class ReleaseDuePayoutsCommandHandler(
    IBookingRepository bookings,
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    EscrowLedger escrow,
    PayoutSettings settings,
    TimeProvider timeProvider,
    ILogger<ReleaseDuePayoutsCommandHandler> logger
) : ICommandHandler<ReleaseDuePayoutsCommand, int>
{
    public async ValueTask<int> Handle(
        ReleaseDuePayoutsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var batchSize = command.BatchSize ?? settings.ReleaseBatchSize;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        var now = timeProvider.GetUtcNow();
        var due = await executor.ToListAsync(
            db.BookingSessions.Where(s =>
                    s.PayoutStatus == PayoutStatus.ReleasePending
                    && s.ReleaseAfter <= now
                    && !db.SessionDisputes.Any(d =>
                        d.SessionId == s.Id && d.Status == DisputeStatus.Open
                    )
                )
                .OrderBy(s => s.ReleaseAfter)
                .ThenBy(s => s.Id)
                .Take(batchSize)
                .Select(s => new DueSession(s.Id, s.BookingId)),
            cancellationToken
        );

        var released = 0;
        foreach (var session in due)
        {
            var result = await unitOfWork.ExecuteInTransactionAsync(
                ct => ReleaseOneAsync(session, now, ct),
                cancellationToken
            );
            if (result.IsFailure)
            {
                LogSkipped(logger, session.SessionId, result.Error!.Code);
            }
            else if (result.Value)
            {
                released++;
            }
        }

        return released;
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

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Bỏ qua giải ngân buổi {SessionId} ({Code}); lần chạy sau sẽ thử lại"
    )]
    private static partial void LogSkipped(ILogger logger, Guid sessionId, string code);
}
