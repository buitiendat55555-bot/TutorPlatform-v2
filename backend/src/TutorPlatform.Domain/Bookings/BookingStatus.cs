namespace TutorPlatform.Domain.Bookings;

/// <summary>
/// Trạng thái lịch đặt (D5): <see cref="Pending"/> (chờ gia sư) → <see cref="Confirmed"/> / <see cref="Rejected"/>;
/// <see cref="Pending"/>/<see cref="Confirmed"/> → <see cref="Cancelled"/>; <see cref="Confirmed"/> →
/// <see cref="Completed"/> khi hết buổi <c>Scheduled</c>; <see cref="Pending"/> quá hạn → <see cref="Expired"/>.
/// </summary>
public enum BookingStatus
{
    Pending = 0,
    Confirmed = 1,
    Rejected = 2,
    Cancelled = 3,
    Completed = 4,
    Expired = 5,
}
