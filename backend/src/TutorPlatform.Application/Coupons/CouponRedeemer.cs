using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Coupons;

namespace TutorPlatform.Application.Coupons;

/// <summary>
/// Giữ và trả lượt dùng mã giảm giá. Cả hai chạy trong giao dịch của use case (đặt lịch / huỷ / hết hạn): khoá dòng mã
/// trước khi đọc số lượt nên không vượt <c>MaxRedemptions</c>/<c>PerUserLimit</c> khi song song, và rollback giao dịch
/// thì lượt cũng không bị giữ. Thứ tự khoá: (lịch của gia sư/học viên) → mã; trả lượt: booking (đã lưu) → mã.
/// </summary>
public sealed class CouponRedeemer(
    ICouponRepository coupons,
    IAppDbContext db,
    IQueryExecutor executor,
    CouponAttemptLimiter attemptLimiter,
    BookingSettings bookingSettings,
    TimeProvider timeProvider
)
{
    /// <summary>Số lịch có mã chưa thanh toán một học viên được giữ lượt cùng lúc.</summary>
    public const int MaxUnpaidHeldPerUser = 1;

    /// <summary>
    /// Áp mã <paramref name="code"/> lên <paramref name="booking"/> (chưa lưu): kiểm hợp lệ, tính giảm theo tổng tiền
    /// lịch, <see cref="Booking.ApplyCoupon"/>, tăng <see cref="Coupon.RedeemedCount"/> và thêm
    /// <see cref="CouponRedemption"/> (cùng lần <c>SaveChanges</c> với booking). Mã không dùng được ⇒ lỗi <c>coupon.*</c>.
    /// </summary>
    public async Task<Result> RedeemAsync(
        Booking booking,
        string code,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        if (!attemptLimiter.TryAcquire(booking.StudentId))
        {
            return CouponErrors.RateLimited;
        }

        var coupon = await coupons.GetByCodeForUpdateAsync(
            Coupon.NormalizeCode(code),
            cancellationToken
        );
        if (coupon is null)
        {
            return CouponErrors.NotFound;
        }

        var now = timeProvider.GetUtcNow();

        // Mỗi học viên chỉ giữ một lượt mã cho lịch chưa thanh toán tại một thời điểm (chạy trong khoá theo học viên của
        // CreateBooking nên không lọt song song): chặn giữ hàng loạt lượt của mã có MaxRedemptions để làm cạn mã.
        // Lịch đã quá hạn giữ chỗ mà job ExpirePendingBookings chưa kịp chuyển Expired thì không tính (như
        // CreateBooking.PendingLimitErrorAsync): trước đây học viên đặt lại ngay sau 15 phút bị báo nhầm.
        var createdAfter = now - bookingSettings.Policy.PaymentTimeout;
        var heldUnpaid = await executor.CountAsync(
            db.CouponRedemptions.Where(r =>
                r.UserId == booking.StudentId
                && r.ReleasedAt == null
                && db.Bookings.Any(b =>
                    b.Id == r.BookingId
                    && b.PaidAt == null
                    && b.Status == BookingStatus.AwaitingPayment
                    && b.CreatedAt > createdAfter
                )
            ),
            cancellationToken
        );
        if (heldUnpaid >= MaxUnpaidHeldPerUser)
        {
            return CouponErrors.PendingPaymentExists;
        }

        var used = await executor.CountAsync(
            db.CouponRedemptions.Where(r =>
                r.CouponId == coupon.Id && r.UserId == booking.StudentId && r.ReleasedAt == null
            ),
            cancellationToken
        );
        var rejection = coupon.Evaluate(now, booking.TotalAmount, used);
        if (CouponErrors.For(rejection) is { } error)
        {
            // Đặt lịch gộp "hết hạn" vào "không tồn tại" (chống dò mã); lý do chi tiết chỉ có ở /api/coupons/validate.
            return error == CouponErrors.Expired ? CouponErrors.NotFound : error;
        }

        try
        {
            var discount = coupon.CalculateDiscount(booking.TotalAmount);
            booking.ApplyCoupon(coupon.Id, coupon.Code, discount);
            coupon.Redeem();
            db.Add(new CouponRedemption(coupon.Id, booking.StudentId, booking.Id, discount, now));
        }
        catch (DomainException ex)
        {
            return CouponErrors.FromDomain(ex);
        }

        return Result.Success();
    }

    /// <summary>
    /// Trả lượt khi lịch kết thúc mà học viên không dùng được dịch vụ: đánh dấu <see cref="CouponRedemption.ReleasedAt"/>
    /// và giảm <see cref="Coupon.RedeemedCount"/>. Luôn trả khi lịch chưa từng thanh toán (huỷ lúc chờ trả, hết hạn giữ
    /// chỗ). Lịch đã trả chỉ trả lượt khi <paramref name="providerFault"/> (gia sư từ chối / hết hạn chờ gia sư xác nhận,
    /// hoàn 100%: lỗi phía gia sư hoặc hệ thống); học viên tự huỷ lịch đã trả giữ lượt. Lịch không có mã ⇒ không làm gì.
    /// Gọi sau khi đã lưu booking, trong giao dịch.
    /// </summary>
    public async Task ReleaseAsync(
        Booking booking,
        CancellationToken cancellationToken,
        bool providerFault = false
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        if (booking.CouponId is not { } couponId || (booking.PaidAt is not null && !providerFault))
        {
            return;
        }

        var redemption = await executor.FirstOrDefaultAsync(
            db.CouponRedemptions.Where(r => r.BookingId == booking.Id && r.ReleasedAt == null),
            cancellationToken
        );
        if (redemption is null)
        {
            return;
        }

        var coupon = await coupons.GetByIdForUpdateAsync(couponId, cancellationToken);
        if (coupon is not null && redemption.Release(timeProvider.GetUtcNow()))
        {
            coupon.Release();
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
