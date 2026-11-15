using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Payments.PayWithWallet;

/// <summary>Học viên trả lịch <see cref="BookingStatus.AwaitingPayment"/> bằng số dư ví (P6).</summary>
public sealed record PayWithWalletCommand(Guid BookingId) : ICommand<Result<BookingDto>>;

/// <summary>
/// Trong một giao dịch: <c>Booking.MarkPaid</c> + journal <see cref="JournalType.WalletPayment"/> (Available → Escrow
/// học viên, tham chiếu booking). <b>Không tạo bản ghi <c>payments</c></b>: bảng đó chỉ chứa giao dịch qua cổng (có
/// <c>TxnRef</c>, IPN); tiền trả bằng ví truy được qua journal theo <c>booking_id</c>.
/// <list type="bullet">
/// <item>Không phải lịch của người gọi → 404; không chờ thanh toán → 409 <c>payment.booking_not_payable</c>; quá hạn
/// giữ chỗ → 409 <c>payment.booking_expired</c>.</item>
/// <item>Không đủ số dư Available → 400 <c>wallet.insufficient_funds</c>, rollback (lịch vẫn chờ thanh toán).</item>
/// <item>Song song với IPN/job hết hạn: xmin của booking → 409 <c>payment.concurrency_conflict</c>; IPN thua cuộc thấy lịch
/// đã trả và đưa tiền vào ví.</item>
/// </list>
/// </summary>
public sealed class PayWithWalletCommandHandler(
    IBookingRepository bookings,
    ILedgerService ledger,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    BookingSettings settings,
    PayoutSettings payouts,
    BookingNotifier notifier
) : ICommandHandler<PayWithWalletCommand, Result<BookingDto>>
{
    public async ValueTask<Result<BookingDto>> Handle(
        PayWithWalletCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        Result paid;
        try
        {
            paid = await unitOfWork.ExecuteInTransactionAsync(
                ct => PayAsync(command.BookingId, userId, ct),
                cancellationToken
            );
        }
        catch (ConcurrencyConflictException)
        {
            return PaymentErrors.ConcurrencyConflict;
        }

        if (paid.IsFailure)
        {
            return paid.Error;
        }

        var loaded = await BookingReader.LoadAsync(
            db,
            users,
            executor,
            command.BookingId,
            timeProvider.GetUtcNow(),
            settings.Policy,
            cancellationToken
        );
        return loaded!.Value.Dto;
    }

    private async Task<Result> PayAsync(
        Guid bookingId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var booking = await bookings.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.StudentId != userId)
        {
            return BookingErrors.NotFound;
        }

        var now = timeProvider.GetUtcNow();
        if (booking.Status != BookingStatus.AwaitingPayment)
        {
            return PaymentErrors.BookingNotPayable;
        }

        if (booking.IsExpiredAt(now, settings.Policy))
        {
            return PaymentErrors.BookingExpired;
        }

        try
        {
            booking.MarkPaid(now, payouts.PlatformFeePercent);
        }
        catch (DomainException ex)
        {
            return BookingErrors.FromDomain(ex);
        }

        await notifier.NotifyAsync(
            booking,
            NotificationType.BookingPaid,
            BookingRecipients.Tutor,
            cancellationToken: cancellationToken
        );

        // Lưu booking TRƯỚC khi ghi sổ: UPDATE kiểm xmin và khoá dòng booking trước khi PostAsync khoá tài khoản — thứ
        // tự khoá luôn booking → tài khoản (P12). Thanh toán song song (IPN/job) đã đổi booking ⇒ xung đột ngay tại đây.
        await db.SaveChangesAsync(cancellationToken);
        var posted = await ledger.PostAsync(
            JournalType.WalletPayment,
            [
                new LedgerLine(LedgerAccountKey.Available(userId), -booking.PayableAmount),
                new LedgerLine(LedgerAccountKey.Escrow(userId), booking.PayableAmount),
            ],
            new JournalReferences(BookingId: booking.Id),
            cancellationToken: cancellationToken
        );
        return posted.IsSuccess ? Result.Success() : Result.Failure(posted.Error);
    }
}
