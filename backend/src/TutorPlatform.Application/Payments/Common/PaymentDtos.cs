using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Application.Payments.Common;

/// <summary>URL chuyển sang cổng thanh toán (<c>POST /api/bookings/{id}/payments</c>).</summary>
public sealed record PaymentUrlDto(string PaymentUrl, string TxnRef, DateTimeOffset ExpiresAt);

/// <summary>Kết quả nghiệp vụ của một giao dịch cổng đã thành công (tách khỏi <see cref="PaymentStatus"/> kỹ thuật).</summary>
public enum PaymentOutcome
{
    /// <summary>Tiền đã vào escrow của lịch; lịch chuyển sang chờ gia sư xác nhận.</summary>
    BookingPaid,

    /// <summary>Lịch không còn nhận thanh toán (hết hạn/đã huỷ/đã trả...): tiền được nạp vào ví học viên.</summary>
    CreditedToWallet,
}

/// <summary>
/// Trạng thái một giao dịch thanh toán (chủ giao dịch xem sau khi cổng redirect về). <paramref name="Outcome"/> chỉ có
/// khi <paramref name="Status"/> = <c>Succeeded</c> (null với Pending/Failed/Expired); <paramref name="BookingStatus"/>
/// là trạng thái hiện tại của lịch; <paramref name="TutorId"/> là id hồ sơ gia sư của lịch (để "Đặt lại" đúng gia sư).
/// <paramref name="Amount"/> là số tiền học viên thực trả (đã trừ giảm giá); <paramref name="DiscountAmount"/> và
/// <paramref name="CouponCode"/> là giảm giá của lịch (0/null nếu không dùng mã).
/// </summary>
public sealed record PaymentDto(
    string TxnRef,
    Guid BookingId,
    decimal Amount,
    PaymentProvider Provider,
    PaymentStatus Status,
    string? ResponseCode,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? ProcessedAt,
    PaymentOutcome? Outcome = null,
    BookingStatus? BookingStatus = null,
    Guid? TutorId = null,
    decimal DiscountAmount = 0m,
    string? CouponCode = null
);
