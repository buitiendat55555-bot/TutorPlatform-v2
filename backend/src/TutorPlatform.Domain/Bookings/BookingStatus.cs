namespace TutorPlatform.Domain.Bookings;

/// <summary>
/// Trạng thái lịch đặt (D5, P1 của GD3): <see cref="AwaitingPayment"/> (giữ chỗ chờ học viên trả tiền) →
/// <see cref="Pending"/> (đã trả, tiền nằm escrow, chờ gia sư) → <see cref="Confirmed"/> / <see cref="Rejected"/>;
/// <see cref="AwaitingPayment"/>/<see cref="Pending"/>/<see cref="Confirmed"/> → <see cref="Cancelled"/>;
/// <see cref="Confirmed"/> → <see cref="Completed"/> khi hết buổi <c>Scheduled</c>; <see cref="AwaitingPayment"/> quá hạn
/// thanh toán hoặc <see cref="Pending"/> quá hạn chờ → <see cref="Expired"/>.
/// </summary>
public enum BookingStatus
{
    Pending = 0,
    Confirmed = 1,
    Rejected = 2,
    Cancelled = 3,
    Completed = 4,
    Expired = 5,

    /// <summary>Vừa đặt, giữ chỗ tối đa <see cref="BookingPolicy.PaymentTimeout"/> chờ thanh toán (trạng thái khởi đầu).</summary>
    AwaitingPayment = 6,
}
