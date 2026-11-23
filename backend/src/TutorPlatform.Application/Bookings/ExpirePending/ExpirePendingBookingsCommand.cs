using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Jobs;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Coupons;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Bookings.ExpirePending;

/// <summary>
/// Lịch chưa trả quá <c>Payments:PaymentTimeoutMinutes</c> (P1), lịch chờ xác nhận mà gia sư không phản hồi sau
/// <c>Booking:PendingTtlHours</c> kể từ lúc trả, hoặc lịch chưa trả/chờ mà buổi đầu đã tới giờ →
/// <see cref="BookingStatus.Expired"/> (D5, D9), tối đa
/// <see cref="BatchSize"/> booking mỗi lần gọi. Lịch đã trả được hoàn 100% về ví học viên (P5). Trả về số booking đã
/// hết hạn.
/// </summary>
public sealed record ExpirePendingBookingsCommand(int BatchSize = 100) : ICommand<int>;

/// <summary>
/// Lô chỉ đọc Id (không theo dõi, không nạp buổi học — tránh nạp aggregate dở dang khi booking đổi giữa hai câu truy vấn).
/// Mỗi booking một giao dịch: nạp lại booking, <c>Expire</c>, lưu (kiểm <c>xmin</c>) rồi ghi journal hoàn tiền
/// (Escrow → Available học viên) — trạng thái và tiền cùng commit. Xung đột, lỗi sổ cái hay exception của một booking
/// chỉ rollback booking đó (DbContext được dọn), được log và ghi nhận ở <see cref="JobFailureTracker"/>; các booking
/// khác trong lô vẫn xử lý, booking lỗi liên tiếp bị tạm bỏ qua để không chặn lô sau. Không gộp cả lô vào một giao dịch
/// để không giữ khoá tài khoản của nhiều học viên cùng lúc.
/// </summary>
public sealed class ExpirePendingBookingsCommandHandler(
    IBookingRepository bookings,
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    EscrowLedger escrow,
    TimeProvider timeProvider,
    BookingSettings settings,
    JobFailureTracker failures,
    BookingNotifier notifier,
    ILogger<ExpirePendingBookingsCommandHandler> logger,
    CouponRedeemer? coupons = null
) : ICommandHandler<ExpirePendingBookingsCommand, int>
{
    public const string JobName = "ExpirePendingBookings";

    public async ValueTask<int> Handle(
        ExpirePendingBookingsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(command.BatchSize);

        var now = timeProvider.GetUtcNow();
        var due = await bookings.GetExpiredUnconfirmedIdsAsync(
            now,
            now - settings.Policy.PaymentTimeout,
            now - settings.Policy.PendingTtl,
            failures.Skipped(JobName),
            command.BatchSize,
            cancellationToken
        );

        return await failures.ProcessAsync(
            JobName,
            due,
            id => id,
            (bookingId, ct) =>
                unitOfWork.ExecuteInTransactionAsync(
                    inner => ExpireOneAsync(bookingId, now, inner),
                    ct
                ),
            logger,
            cancellationToken
        );
    }

    /// <summary>
    /// <c>true</c> = đã hết hạn; <c>false</c> = không còn cần hết hạn (đã đổi trạng thái). Xung đột trả về lỗi (không
    /// ném) để <see cref="IUnitOfWork"/> rollback và dọn DbContext trước booking kế tiếp.
    /// </summary>
    private async Task<Result<bool>> ExpireOneAsync(
        Guid bookingId,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var booking = await bookings.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null || !booking.IsExpiredAt(now, settings.Policy))
        {
            return false;
        }

        var refund = booking.Expire(now, settings.Policy);
        // Học viên luôn được báo; gia sư chỉ khi lịch đã trả (đã nhận BookingPaid). Cùng giao dịch của booking này.
        await notifier.NotifyAsync(
            booking,
            NotificationType.BookingExpired,
            booking.PaidAt is null ? BookingRecipients.Student : BookingRecipients.Both,
            new NotificationArgs { RefundAmount = refund },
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

        var refunded = await escrow.RefundAsync(booking, refund, cancellationToken);
        if (refunded.IsSuccess && coupons is not null)
        {
            // Hết hạn chưa thanh toán, hoặc đã trả nhưng gia sư không xác nhận (hoàn 100%) ⇒ trả lượt mã giảm giá.
            await coupons.ReleaseAsync(booking, cancellationToken, providerFault: true);
        }

        return refunded.IsSuccess ? true : Result<bool>.Failure(refunded.Error!);
    }
}
