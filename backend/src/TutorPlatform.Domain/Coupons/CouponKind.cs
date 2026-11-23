namespace TutorPlatform.Domain.Coupons;

/// <summary>Cách tính giảm giá của <see cref="Coupon"/>.</summary>
public enum CouponKind
{
    /// <summary>Giảm theo % (1–100) trên tổng tiền lịch đặt, có thể có trần <see cref="Coupon.MaxDiscount"/>.</summary>
    Percent = 0,

    /// <summary>Giảm số tiền cố định (VND nguyên).</summary>
    Fixed = 1,
}

/// <summary>Lý do mã không dùng được (<see cref="Coupon.Evaluate"/>); <see cref="None"/> = dùng được.</summary>
public enum CouponRejection
{
    None = 0,

    /// <summary>Mã đã bị tắt (<see cref="Coupon.IsActive"/> = false).</summary>
    Inactive,

    /// <summary>Chưa tới <see cref="Coupon.ValidFrom"/>.</summary>
    NotStarted,

    /// <summary>Đã qua <see cref="Coupon.ValidUntil"/>.</summary>
    Expired,

    /// <summary>Tổng tiền thấp hơn <see cref="Coupon.MinOrderAmount"/>.</summary>
    MinOrderNotMet,

    /// <summary>Hết tổng lượt dùng (<see cref="Coupon.MaxRedemptions"/>).</summary>
    Exhausted,

    /// <summary>Người dùng đã dùng đủ <see cref="Coupon.PerUserLimit"/> lượt.</summary>
    UserLimitReached,

    /// <summary>Tính ra không giảm được đồng nào (vd. đơn quá nhỏ so với mức thanh toán tối thiểu).</summary>
    NoDiscount,
}
