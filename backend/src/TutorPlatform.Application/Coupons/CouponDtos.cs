using TutorPlatform.Domain.Coupons;

namespace TutorPlatform.Application.Coupons;

/// <summary>
/// Kết quả kiểm mã cho học viên. Không lộ giới hạn nội bộ (tổng lượt, lượt còn lại, trần giảm, tiền tối thiểu):
/// <paramref name="Kind"/>/<paramref name="Value"/> chỉ có khi hợp lệ; <paramref name="DiscountAmount"/>/
/// <paramref name="FinalAmount"/> chỉ có khi hợp lệ và có truyền số tiền; <paramref name="Reason"/> là mã lỗi
/// <c>coupon.*</c> khi không hợp lệ, <paramref name="Message"/> là mô tả tiếng Việt.
/// </summary>
public sealed record CouponValidationDto(
    bool Valid,
    string Code,
    CouponKind? Kind,
    decimal? Value,
    decimal? DiscountAmount,
    decimal? FinalAmount,
    string? Reason,
    string? Message
);

/// <summary>Mã giảm giá cho admin (đủ giới hạn nội bộ).</summary>
public sealed record CouponDto(
    Guid Id,
    string Code,
    CouponKind Kind,
    decimal Value,
    decimal? MaxDiscount,
    decimal? MinOrderAmount,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidUntil,
    int? MaxRedemptions,
    int PerUserLimit,
    bool IsActive,
    int RedeemedCount,
    DateTimeOffset CreatedAt
);

/// <summary>Một lượt dùng mã (admin xem). <paramref name="ReleasedAt"/> khác null: lượt đã trả lại.</summary>
public sealed record CouponRedemptionDto(
    Guid Id,
    Guid UserId,
    string UserName,
    Guid BookingId,
    decimal DiscountAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReleasedAt
);

/// <summary>Nội dung tạo/sửa mã (PUT thay toàn bộ các trường).</summary>
public sealed record CouponRequest(
    string? Code,
    CouponKind Kind,
    decimal Value,
    decimal? MaxDiscount,
    decimal? MinOrderAmount,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidUntil,
    int? MaxRedemptions,
    int? PerUserLimit,
    bool? IsActive
);

internal static class CouponMapping
{
    public static CouponDto ToDto(Coupon c) =>
        new(
            c.Id,
            c.Code,
            c.Kind,
            c.Value,
            c.MaxDiscount,
            c.MinOrderAmount,
            c.ValidFrom,
            c.ValidUntil,
            c.MaxRedemptions,
            c.PerUserLimit,
            c.IsActive,
            c.RedeemedCount,
            c.CreatedAt
        );
}
