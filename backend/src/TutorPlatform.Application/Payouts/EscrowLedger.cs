using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Ledger;

namespace TutorPlatform.Application.Payouts;

/// <summary>
/// Bút toán escrow của lịch đặt qua <see cref="ILedgerService"/> — gọi trong giao dịch đang mở
/// (<c>IUnitOfWork.ExecuteInTransactionAsync</c>) SAU khi đã lưu thay đổi trạng thái của booking (để <c>xmin</c> của
/// booking chặn thao tác song song trước khi khoá tài khoản; thứ tự khoá luôn là booking → tài khoản).
/// </summary>
public sealed class EscrowLedger(
    ILedgerService ledger,
    IAppDbContext db,
    IQueryExecutor executor,
    PayoutSettings settings
)
{
    /// <summary>
    /// Hoàn <paramref name="amount"/> (P5): journal <see cref="JournalType.Refund"/> Escrow → Available của học viên.
    /// Số tiền 0 (lịch chưa trả, buổi không giữ tiền) ⇒ không ghi gì.
    /// </summary>
    public async Task<Result> RefundAsync(
        Booking booking,
        decimal amount,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0)
        {
            return Result.Success();
        }

        var posted = await ledger.PostAsync(
            JournalType.Refund,
            [
                new LedgerLine(LedgerAccountKey.Escrow(booking.StudentId), -amount),
                new LedgerLine(LedgerAccountKey.Available(booking.StudentId), amount),
            ],
            new JournalReferences(BookingId: booking.Id),
            cancellationToken: cancellationToken
        );
        return posted.IsSuccess ? Result.Success() : Result.Failure(posted.Error);
    }

    /// <summary>
    /// Giải ngân tiền buổi <paramref name="session"/> (P3/P4) theo % phí chốt trên booking: journal <see cref="JournalType.Release"/> Escrow học viên
    /// −amount, Available gia sư +(amount − phí), PlatformRevenue +phí (dòng 0 đồng bị bỏ).
    /// </summary>
    public async Task<Result> ReleaseAsync(
        Booking booking,
        BookingSession session,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        ArgumentNullException.ThrowIfNull(session);
        var tutorUserId = await executor.FirstOrDefaultAsync(
            db.TutorProfiles.Where(p => p.Id == booking.TutorProfileId).Select(p => p.UserId),
            cancellationToken
        );
        if (tutorUserId == Guid.Empty)
        {
            throw new InvalidOperationException("Không tìm thấy hồ sơ gia sư của lịch đặt.");
        }

        // % phí chốt lúc thanh toán; dữ liệu trả trước khi có cột dùng cấu hình hiện tại.
        var fee = PayoutSettings.PlatformFee(
            session.Amount,
            booking.PlatformFeePercent ?? settings.PlatformFeePercent
        );
        var lines = new List<LedgerLine>
        {
            new(LedgerAccountKey.Escrow(booking.StudentId), -session.Amount),
            new(LedgerAccountKey.Available(tutorUserId), session.Amount - fee),
            new(LedgerAccountKey.PlatformRevenue, fee),
        };
        lines.RemoveAll(l => l.Amount == 0);

        var posted = await ledger.PostAsync(
            JournalType.Release,
            lines,
            new JournalReferences(BookingId: booking.Id),
            cancellationToken: cancellationToken
        );
        return posted.IsSuccess ? Result.Success() : Result.Failure(posted.Error);
    }
}
