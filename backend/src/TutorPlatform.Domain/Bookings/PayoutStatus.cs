namespace TutorPlatform.Domain.Bookings;

/// <summary>
/// Trạng thái tiền escrow của một buổi học (P3): <see cref="Unpaid"/> → <see cref="Held"/> khi lịch được thanh toán →
/// <see cref="ReleasePending"/> khi buổi hoàn thành/vắng mặt (chờ hết cửa sổ khiếu nại) → <see cref="Released"/> (đã
/// giải ngân cho gia sư). <see cref="Held"/> → <see cref="Refunded"/> khi buổi bị huỷ; <see cref="ReleasePending"/> →
/// <see cref="Disputed"/> khi học viên khiếu nại → admin chốt <see cref="Released"/> hoặc <see cref="Refunded"/>.
/// </summary>
public enum PayoutStatus
{
    Unpaid = 0,
    Held = 1,
    ReleasePending = 2,
    Released = 3,
    Refunded = 4,
    Disputed = 5,
}
