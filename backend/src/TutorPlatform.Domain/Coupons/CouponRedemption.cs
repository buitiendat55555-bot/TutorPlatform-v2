using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Coupons;

/// <summary>
/// Lượt dùng mã của một lịch đặt: bằng chứng và căn cứ đếm giới hạn. Mỗi booking tối đa một lượt (unique
/// <see cref="BookingId"/>). Lịch huỷ/hết hạn khi chưa thanh toán ⇒ <see cref="ReleasedAt"/> được đặt (lượt không còn
/// tính, bản ghi giữ lại làm dấu vết kiểm toán).
/// </summary>
public sealed class CouponRedemption : Entity
{
    private CouponRedemption() { }

    public CouponRedemption(
        Guid couponId,
        Guid userId,
        Guid bookingId,
        decimal discountAmount,
        DateTimeOffset now
    )
    {
        const string code = "coupon.invalid_redemption";
        DomainGuard.NotEmpty(couponId, code, DomainMessages.CouponInvalidRedemption);
        DomainGuard.NotEmpty(userId, code, DomainMessages.CouponInvalidRedemption);
        DomainGuard.NotEmpty(bookingId, code, DomainMessages.CouponInvalidRedemption);
        if (discountAmount <= 0)
        {
            throw new DomainException(code, DomainMessages.CouponInvalidRedemption);
        }

        CouponId = couponId;
        UserId = userId;
        BookingId = bookingId;
        DiscountAmount = discountAmount;
        CreatedAt = now.ToUniversalTime();
    }

    public Guid CouponId { get; private set; }

    public Guid UserId { get; private set; }

    public Guid BookingId { get; private set; }

    /// <summary>Số tiền đã giảm (VND).</summary>
    public decimal DiscountAmount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Thời điểm trả lại lượt (lịch huỷ/hết hạn khi chưa thanh toán); <c>null</c> = lượt đang được giữ.</summary>
    public DateTimeOffset? ReleasedAt { get; private set; }

    /// <summary>Trả lại lượt; <c>false</c> nếu đã trả trước đó.</summary>
    public bool Release(DateTimeOffset now)
    {
        if (ReleasedAt is not null)
        {
            return false;
        }

        ReleasedAt = now.ToUniversalTime();
        return true;
    }
}
