using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Bookings.Common;

/// <summary>
/// Một buổi học của lịch đặt (thời gian UTC, tiền VND). <c>PayoutStatus</c>: trạng thái tiền escrow của buổi (P3) — gia sư
/// và học viên thấy buổi đang chờ giải ngân, đã giải ngân, đã hoàn hay đang bị khiếu nại (<c>Disputed</c>);
/// <c>ReleaseAfter</c>: hết cửa sổ khiếu nại.
/// </summary>
public sealed record BookingSessionDto(
    Guid Id,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int DurationMinutes,
    decimal Amount,
    SessionStatus Status,
    PayoutStatus PayoutStatus,
    DateTimeOffset? ReleaseAfter,
    DateTimeOffset? CompletedAt,
    bool CompletedAutomatically,
    decimal DiscountAmount = 0m
);

/// <summary>
/// Chi tiết lịch đặt cho học viên/gia sư của nó (hoặc Admin): hai bên, môn/cấp, giá chốt, trạng thái, các buổi. Không
/// có email hay dữ liệu cá nhân khác.
/// </summary>
public sealed record BookingDto(
    Guid Id,
    BookingType Type,
    BookingMode Mode,
    BookingStatus Status,
    Guid StudentId,
    string StudentName,
    Guid TutorId,
    string TutorName,
    Guid SubjectId,
    string SubjectName,
    Guid GradeLevelId,
    string GradeLevelName,
    decimal HourlyRate,
    decimal TotalAmount,
    string? RejectionReason,
    string? CancelReason,
    BookingParty? CancelledBy,
    DateTimeOffset? CancelledAt,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BookingSessionDto> Sessions,
    bool HasReview,
    DateTimeOffset? PaymentExpiresAt,
    DateTimeOffset? CancellableUntil,
    string? StudentAvatarUrl = null,
    string? TutorAvatarUrl = null,
    decimal DiscountAmount = 0m,
    string? CouponCode = null
)
{
    /// <summary>Số tiền học viên phải trả = <see cref="TotalAmount"/> − <see cref="DiscountAmount"/> (VND).</summary>
    public decimal PayableAmount => TotalAmount - DiscountAmount;
}

/// <summary>Một dòng trong danh sách lịch đặt của tôi.</summary>
/// <param name="CounterpartName">Họ tên bên kia: gia sư (khi xem với tư cách học viên) hoặc học viên.</param>
/// <param name="NextSessionStartsAt">Buổi chờ học sớm nhất; <c>null</c> khi không còn.</param>
/// <param name="HasReview">Học viên đã đánh giá lịch này (client ẩn nút đánh giá).</param>
/// <param name="NextSessionId">Buổi chờ học sớm nhất (khớp NextSessionStartsAt); null khi không còn.</param>
/// <param name="PaymentExpiresAt">Mốc hết hạn giữ chỗ khi đang chờ thanh toán; null nếu không.</param>
/// <param name="CancellableUntil">Mốc muộn nhất học viên huỷ miễn phí (lịch đã xác nhận); null nếu không.</param>
public sealed record BookingSummaryDto(
    Guid Id,
    BookingType Type,
    BookingMode Mode,
    BookingStatus Status,
    string CounterpartName,
    string SubjectName,
    string GradeLevelName,
    DateTimeOffset? NextSessionStartsAt,
    int SessionCount,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    bool HasReview,
    Guid? NextSessionId,
    DateTimeOffset? NextSessionEndsAt,
    DateTimeOffset? PaymentExpiresAt,
    DateTimeOffset? CancellableUntil,
    string? CounterpartAvatarUrl = null,
    decimal DiscountAmount = 0m,
    string? CouponCode = null
)
{
    /// <summary>Số tiền học viên phải trả = <see cref="TotalAmount"/> − <see cref="DiscountAmount"/> (VND).</summary>
    public decimal PayableAmount => TotalAmount - DiscountAmount;
}
