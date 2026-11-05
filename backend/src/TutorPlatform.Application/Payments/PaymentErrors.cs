using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Payments;

/// <summary>Lỗi nghiệp vụ của module thanh toán (<c>payment.*</c>).</summary>
public static class PaymentErrors
{
    /// <summary>Giao dịch không tồn tại HOẶC không thuộc người gọi — cùng 404 (chống IDOR).</summary>
    public static Error NotFound { get; } =
        Error.NotFound("payment.not_found", Messages.PaymentNotFound);

    /// <summary>Lịch không ở <c>AwaitingPayment</c> (đã trả, đã huỷ, hết hạn...) → 409.</summary>
    public static Error BookingNotPayable { get; } =
        Error.Conflict("payment.booking_not_payable", Messages.PaymentBookingNotPayable);

    /// <summary>Lịch còn <c>AwaitingPayment</c> nhưng đã quá hạn giữ chỗ (job chưa kịp chuyển Expired) → 409.</summary>
    public static Error BookingExpired { get; } =
        Error.Conflict("payment.booking_expired", Messages.PaymentBookingExpired);

    /// <summary>Lịch vừa bị thao tác song song khác sửa (xmin lệch) → 409, thử lại.</summary>
    public static Error ConcurrencyConflict { get; } =
        Error.Conflict("payment.concurrency_conflict", Messages.PaymentConcurrencyConflict);
}
