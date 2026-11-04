using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Bookings.Common;

/// <summary>
/// Cấu hình đặt lịch dùng chung (singleton): múi giờ quy đổi lịch rảnh (<see cref="BookingPolicy.TimeZoneId"/>, tra
/// một lần) và chính sách huỷ (<c>Booking:FreeCancellationHours</c>, mặc định 24). Infrastructure dựng từ cấu hình.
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

    /// <summary>Mặc định: <c>Asia/Ho_Chi_Minh</c> + <see cref="BookingPolicy.Default"/>.</summary>
    public static BookingSettings CreateDefault(int? freeCancellationHours = null) =>
        new(
            TimeZoneInfo.FindSystemTimeZoneById(BookingPolicy.TimeZoneId),
            new BookingPolicy
            {
                FreeCancellationHours =
                    freeCancellationHours ?? BookingPolicy.DefaultFreeCancellationHours,
            }
        );
}
