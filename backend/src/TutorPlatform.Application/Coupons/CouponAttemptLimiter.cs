using TutorPlatform.Application.Chat;

namespace TutorPlatform.Application.Coupons;

/// <summary>
/// Giới hạn số lần thử mã giảm giá khi đặt lịch (<c>POST /api/bookings</c> có <c>couponCode</c>) theo người dùng: chống
/// dò mã qua đường đặt lịch (đường kiểm mã đã có rate limit riêng). Cửa sổ trượt trong bộ nhớ như các limiter khác.
/// </summary>
public sealed class CouponAttemptLimiter(TimeProvider timeProvider)
    : UserSlidingWindowLimiter(PermitLimit, Window, timeProvider)
{
    public const int PermitLimit = 10;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
}
