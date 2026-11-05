namespace TutorPlatform.Domain.Bookings;

/// <summary>
/// Tham số chính sách đặt/huỷ lịch (D3, D6). Hằng số là giới hạn cứng của miền; <see cref="FreeCancellationHours"/>
/// và các giới hạn lịch chờ đọc từ cấu hình mục <c>Booking</c>; hạn thanh toán và cửa sổ khiếu nại từ mục
/// <c>Payments</c>.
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
    public const int DefaultPaymentTimeoutMinutes = 15;
    public const int DefaultDisputeWindowHours = 24;
    public const int DefaultAutoCompleteAfterHours = 48;
    public const decimal DefaultPlatformFeePercent = 10m;
    public const decimal MaxPlatformFeePercent = 50m;
    public const int ReasonMaxLength = 1000;

    /// <summary>Múi giờ hiển thị và quy đổi lịch rảnh (IANA, chạy cả Windows/Linux trên .NET 10).</summary>
    public const string TimeZoneId = "Asia/Ho_Chi_Minh";

    public static BookingPolicy Default { get; } = new();

    /// <summary>Học viên huỷ lịch đã xác nhận khi buổi sớm nhất còn ít nhất ngần này giờ.</summary>
    public int FreeCancellationHours { get; init; } = DefaultFreeCancellationHours;

    public TimeSpan FreeCancellationWindow => TimeSpan.FromHours(FreeCancellationHours);

    /// <summary>
    /// Lịch chờ hết hạn khi gia sư không phản hồi sau ngần này giờ kể từ lúc thanh toán (<c>Booking:PendingTtlHours</c>), hoặc khi
    /// buổi đầu đã tới giờ — chống chiếm giữ lịch rảnh của gia sư bằng lịch chờ.
    /// </summary>
    public int PendingTtlHours { get; init; } = DefaultPendingTtlHours;

    public TimeSpan PendingTtl => TimeSpan.FromHours(PendingTtlHours);

    /// <summary>Số lịch chờ tối đa một học viên giữ cùng lúc (<c>Booking:MaxPendingPerStudent</c>).</summary>
    public int MaxPendingPerStudent { get; init; } = DefaultMaxPendingPerStudent;

    /// <summary>Số lịch chờ tối đa của một học viên với cùng một gia sư (<c>Booking:MaxPendingPerTutor</c>, mặc định 1).</summary>
    public int MaxPendingPerTutor { get; init; } = DefaultMaxPendingPerTutor;

    /// <summary>
    /// Lịch vừa đặt giữ chỗ chờ thanh toán tối đa ngần này phút (<c>Payments:PaymentTimeoutMinutes</c>, P1); quá hạn ⇒
    /// <see cref="BookingStatus.Expired"/>, nhả chỗ.
    /// </summary>
    public int PaymentTimeoutMinutes { get; init; } = DefaultPaymentTimeoutMinutes;

    public TimeSpan PaymentTimeout => TimeSpan.FromMinutes(PaymentTimeoutMinutes);

    /// <summary>
    /// Cửa sổ khiếu nại sau khi buổi hoàn thành/vắng mặt (<c>Payments:DisputeWindowHours</c>, P3): hết cửa sổ mới giải
    /// ngân cho gia sư.
    /// </summary>
    public int DisputeWindowHours { get; init; } = DefaultDisputeWindowHours;

    public TimeSpan DisputeWindow => TimeSpan.FromHours(DisputeWindowHours);

    /// <summary>
    /// Buổi <see cref="SessionStatus.Scheduled"/> đã trả tiền mà gia sư không chốt (hoàn thành/vắng mặt) sau ngần này giờ
    /// kể từ giờ kết thúc (<c>Payments:AutoCompleteAfterHours</c>) được hệ thống tự đánh dấu hoàn thành — tiền escrow không
    /// kẹt mãi; học viên vẫn khiếu nại được trong <see cref="DisputeWindow"/>.
    /// </summary>
    public int AutoCompleteAfterHours { get; init; } = DefaultAutoCompleteAfterHours;

    public TimeSpan AutoCompleteAfter => TimeSpan.FromHours(AutoCompleteAfterHours);
}
