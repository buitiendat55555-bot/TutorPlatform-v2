using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Application.Payments.Common;

/// <summary>URL chuyển sang cổng thanh toán (<c>POST /api/bookings/{id}/payments</c>).</summary>
public sealed record PaymentUrlDto(string PaymentUrl, string TxnRef, DateTimeOffset ExpiresAt);

/// <summary>Trạng thái một giao dịch thanh toán (chủ giao dịch xem sau khi cổng redirect về).</summary>
public sealed record PaymentDto(
    string TxnRef,
    Guid BookingId,
    decimal Amount,
    PaymentProvider Provider,
    PaymentStatus Status,
    string? ResponseCode,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? ProcessedAt
);
