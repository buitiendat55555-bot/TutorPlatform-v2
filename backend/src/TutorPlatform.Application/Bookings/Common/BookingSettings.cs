using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Bookings.Common;

/// <summary>
/// Cấu hình đặt lịch dùng chung (singleton): múi giờ quy đổi lịch rảnh (<see cref="BookingPolicy.TimeZoneId"/>, tra
/// một lần) và chính sách huỷ/lịch chờ (<c>Booking:FreeCancellationHours</c> = 24, <c>PendingTtlHours</c> = 48,
/// <c>MaxPendingPerStudent</c> = 3, <c>MaxPendingPerTutor</c> = 1 mặc định). Infrastructure dựng từ cấu hình.
/// </summary>
public sealed class BookingSettings
{
    public BookingSettings(TimeZoneInfo timeZone, BookingPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        ArgumentNullException.ThrowIfNull(policy);
        TimeZone = timeZone;
        Policy = policy;
    }

    public TimeZoneInfo TimeZone { get; }

    public BookingPolicy Policy { get; }

    /// <summary>Múi giờ <c>Asia/Ho_Chi_Minh</c> + <paramref name="policy"/> (bỏ trống = <see cref="BookingPolicy.Default"/>).</summary>
    public static BookingSettings CreateDefault(BookingPolicy? policy = null) =>
        new(
            TimeZoneInfo.FindSystemTimeZoneById(BookingPolicy.TimeZoneId),
            policy ?? BookingPolicy.Default
        );
}
