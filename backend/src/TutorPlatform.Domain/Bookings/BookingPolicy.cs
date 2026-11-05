namespace TutorPlatform.Domain.Bookings;

/// <summary>
/// Tham số chính sách đặt/huỷ lịch (D3, D6). Hằng số là giới hạn cứng của miền; <see cref="FreeCancellationHours"/>
/// và các giới hạn lịch chờ đọc từ cấu hình mục <c>Booking</c>.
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
    public const int DefaultPendingTtlHours = 48;
    public const int DefaultMaxPendingPerStudent = 3;
    public const int DefaultMaxPendingPerTutor = 1;
    public const int ReasonMaxLength = 1000;

    /// <summary>Múi giờ hiển thị và quy đổi lịch rảnh (IANA, chạy cả Windows/Linux trên .NET 10).</summary>
    public const string TimeZoneId = "Asia/Ho_Chi_Minh";

    public static BookingPolicy Default { get; } = new();

    /// <summary>Học viên huỷ lịch đã xác nhận khi buổi sớm nhất còn ít nhất ngần này giờ.</summary>
    public int FreeCancellationHours { get; init; } = DefaultFreeCancellationHours;

    public TimeSpan FreeCancellationWindow => TimeSpan.FromHours(FreeCancellationHours);

    /// <summary>
    /// Lịch chờ hết hạn khi gia sư không phản hồi sau ngần này giờ kể từ lúc đặt (<c>Booking:PendingTtlHours</c>), hoặc khi
    /// buổi đầu đã tới giờ — chống chiếm giữ lịch rảnh của gia sư bằng lịch chờ.
    /// </summary>
    public int PendingTtlHours { get; init; } = DefaultPendingTtlHours;

    public TimeSpan PendingTtl => TimeSpan.FromHours(PendingTtlHours);

    /// <summary>Số lịch chờ tối đa một học viên giữ cùng lúc (<c>Booking:MaxPendingPerStudent</c>).</summary>
    public int MaxPendingPerStudent { get; init; } = DefaultMaxPendingPerStudent;

    /// <summary>Số lịch chờ tối đa của một học viên với cùng một gia sư (<c>Booking:MaxPendingPerTutor</c>, mặc định 1).</summary>
    public int MaxPendingPerTutor { get; init; } = DefaultMaxPendingPerTutor;
}
