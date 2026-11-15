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
    TimeProvider timeProvider
)
{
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
        var coupon = await coupons.GetByCodeForUpdateAsync(
            Coupon.NormalizeCode(code),
            cancellationToken
        );
        if (coupon is null)
        {
            return CouponErrors.NotFound;
        }

        var now = timeProvider.GetUtcNow();
        var used = await executor.CountAsync(
            db.CouponRedemptions.Where(r =>
                r.CouponId == coupon.Id && r.UserId == booking.StudentId && r.ReleasedAt == null
            ),
            cancellationToken
        );
        var rejection = coupon.Evaluate(now, booking.TotalAmount, used);
        if (CouponErrors.For(rejection) is { } error)
        {
            return error;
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
    /// Trả lượt khi lịch kết thúc mà chưa từng thanh toán (huỷ lúc chờ trả, hết hạn giữ chỗ): đánh dấu
    /// <see cref="CouponRedemption.ReleasedAt"/> và giảm <see cref="Coupon.RedeemedCount"/>. Lịch đã trả (kể cả sau đó
    /// bị từ chối/huỷ/hết hạn chờ xác nhận) giữ lượt vì học viên đã dùng mã; lịch không có mã ⇒ không làm gì. Gọi sau khi
    /// đã lưu booking, trong giao dịch.
    /// </summary>
    public async Task ReleaseAsync(Booking booking, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(booking);
        if (booking.CouponId is not { } couponId || booking.PaidAt is not null)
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
