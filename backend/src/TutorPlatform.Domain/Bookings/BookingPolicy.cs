namespace TutorPlatform.Domain.Bookings;

/// <summary>
/// Tham số chính sách đặt/huỷ lịch (D3, D6). Hằng số là giới hạn cứng của miền; <see cref="FreeCancellationHours"/>
/// đọc từ cấu hình <c>Booking:FreeCancellationHours</c>.
/// </summary>
public sealed record BookingPolicy
{
    public const int MinDurationMinutes = 60;
    public const int MaxDurationMinutes = 180;
    public const int DurationStepMinutes = 30;
    public const int MaxWeeks = 12;
    public const int MinLeadTimeHours = 2;
    public const int MaxAdvanceDays = 60;
    public const int DefaultFreeCancellationHours = 24;
    public const int ReasonMaxLength = 1000;

    /// <summary>Múi giờ hiển thị và quy đổi lịch rảnh (IANA, chạy cả Windows/Linux trên .NET 10).</summary>
    public const string TimeZoneId = "Asia/Ho_Chi_Minh";

    public static BookingPolicy Default { get; } = new();

    /// <summary>Học viên huỷ lịch đã xác nhận khi buổi sớm nhất còn ít nhất ngần này giờ.</summary>
    public int FreeCancellationHours { get; init; } = DefaultFreeCancellationHours;

    public TimeSpan FreeCancellationWindow => TimeSpan.FromHours(FreeCancellationHours);
}
