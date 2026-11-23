using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Coupons;

namespace TutorPlatform.Application.Coupons;

/// <summary>Lỗi nghiệp vụ của mã giảm giá (<c>coupon.*</c>).</summary>
public static class CouponErrors
{
    /// <summary>
    /// Mã không có, đã tắt hoặc chưa tới hạn — gộp một lỗi để người lạ không dò được trạng thái nội bộ của mã. Admin xem
    /// mã không có → cùng mã lỗi 404.
    /// </summary>
    public static Error NotFound { get; } =
        Error.NotFound("coupon.not_found", Messages.CouponNotFound);

    public static Error Expired { get; } =
        Error.Validation("coupon.expired", Messages.CouponExpired);

    public static Error MinOrderNotMet { get; } =
        Error.Validation("coupon.min_order_not_met", Messages.CouponMinOrderNotMet);

    public static Error Exhausted { get; } =
        Error.Validation("coupon.exhausted", Messages.CouponExhausted);

    public static Error UserLimitReached { get; } =
        Error.Validation("coupon.user_limit_reached", Messages.CouponUserLimitReached);

    public static Error NoDiscount { get; } =
        Error.Validation("coupon.no_discount", Messages.CouponNoDiscount);

    /// <summary>Thử mã quá nhanh khi đặt lịch (chống dò mã) → 429.</summary>
    public static Error RateLimited { get; } =
        Error.TooManyRequests("coupon.rate_limited", Messages.CouponRateLimited, 60);

    /// <summary>Đã có một lịch dùng mã đang chờ thanh toán (chống giữ lượt hàng loạt) → 409.</summary>
    public static Error PendingPaymentExists { get; } =
        Error.Conflict("coupon.pending_payment_exists", Messages.CouponPendingPaymentExists);

    /// <summary>Mã (đã chuẩn hoá) đã tồn tại khi tạo/đổi mã → 409.</summary>
    public static Error CodeTaken { get; } =
        Error.Conflict("coupon.code_taken", Messages.CouponCodeTaken);

    public static Error ConcurrencyConflict { get; } =
        Error.Conflict("coupon.concurrency_conflict", Messages.CouponConcurrencyConflict);

    /// <summary>Lỗi tương ứng với lý do từ chối; <c>null</c> khi <see cref="CouponRejection.None"/>.</summary>
    public static Error? For(CouponRejection rejection) =>
        rejection switch
        {
            CouponRejection.None => null,
            CouponRejection.Inactive or CouponRejection.NotStarted => NotFound,
            CouponRejection.Expired => Expired,
            CouponRejection.MinOrderNotMet => MinOrderNotMet,
            CouponRejection.Exhausted => Exhausted,
            CouponRejection.UserLimitReached => UserLimitReached,
            _ => NoDiscount,
        };

    /// <summary>Vi phạm bất biến miền: đổi mã đã dùng → 409, còn lại (dữ liệu sai) → 400; giữ mã và thông điệp của miền.</summary>
    public static Error FromDomain(DomainException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception.Code is "coupon.immutable_after_use" or "coupon.invalid_max_redemptions"
            ? Error.Conflict(exception.Code, exception.Message)
            : Error.Validation(exception.Code, exception.Message);
    }
}
