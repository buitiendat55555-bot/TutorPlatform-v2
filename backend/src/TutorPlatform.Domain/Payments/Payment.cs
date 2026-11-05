using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Payments;

/// <summary>
/// Một lần học viên trả tiền lịch đặt qua cổng (P1, P7). <see cref="TxnRef"/> (duy nhất, chữ số/chữ thường, 32 ký tự)
/// gửi sang cổng làm <c>vnp_TxnRef</c>. Trạng thái chỉ chốt một lần (<see cref="PaymentStatus.Pending"/> →
/// <see cref="PaymentStatus.Succeeded"/>/<see cref="PaymentStatus.Failed"/>) — IPN gọi lại không xử lý hai lần.
/// IPN thành công đến sau <see cref="ExpiresAt"/> vẫn được ghi nhận (tiền đã bị trừ ở ngân hàng).
/// </summary>
public sealed class Payment : AuditableEntity
{
    public const int TxnRefMaxLength = 100;
    public const int ProviderTxnNoMaxLength = 100;
    public const int ResponseCodeMaxLength = 16;

    private Payment() { }

    private Payment(
        Guid bookingId,
        Guid userId,
        PaymentProvider provider,
        decimal amount,
        DateTimeOffset expiresAt
    )
    {
        BookingId = bookingId;
        UserId = userId;
        Provider = provider;
        Amount = amount;
        ExpiresAt = expiresAt;
        Status = PaymentStatus.Pending;
        TxnRef = Id.ToString("N");
    }

    public Guid BookingId { get; private set; }

    /// <summary>Học viên trả tiền (<c>users.id</c>).</summary>
    public Guid UserId { get; private set; }

    public PaymentProvider Provider { get; private set; }

    public string TxnRef { get; private set; } = string.Empty;

    /// <summary>Số tiền (VND nguyên, &gt; 0).</summary>
    public decimal Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

    /// <summary>Hạn thanh toán ở cổng (UTC).</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Mã giao dịch phía cổng (<c>vnp_TransactionNo</c>).</summary>
    public string? ProviderTxnNo { get; private set; }

    /// <summary>Mã phản hồi của cổng (<c>vnp_ResponseCode</c>).</summary>
    public string? ResponseCode { get; private set; }

    /// <summary>Thời điểm chốt trạng thái (thành công/thất bại).</summary>
    public DateTimeOffset? ProcessedAt { get; private set; }

    /// <summary>
    /// Tham số phản hồi gốc của cổng (JSON object, lưu jsonb) để đối soát — <b>không</b> kèm chữ ký
    /// (<c>vnp_SecureHash</c>).
    /// </summary>
    public string? ProviderResponse { get; private set; }

    public static Payment Create(
        Guid bookingId,
        Guid userId,
        PaymentProvider provider,
        decimal amount,
        DateTimeOffset now,
        TimeSpan timeout
    )
    {
        DomainGuard.NotEmpty(
            bookingId,
            "payment.invalid_booking",
            DomainMessages.PaymentInvalidBooking
        );
        DomainGuard.NotEmpty(userId, "payment.invalid_user", DomainMessages.PaymentInvalidUser);
        if (!Enum.IsDefined(provider))
        {
            throw new DomainException(
                "payment.invalid_provider",
                DomainMessages.PaymentInvalidProvider
            );
        }

        if (amount <= 0 || decimal.Truncate(amount) != amount)
        {
            throw new DomainException(
                "payment.invalid_amount",
                DomainMessages.PaymentInvalidAmount
            );
        }

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);

        var payment = new Payment(
            bookingId,
            userId,
            provider,
            amount,
            (now + timeout).ToUniversalTime()
        );
        payment.CreatedAt = now.ToUniversalTime();
        return payment;
    }

    /// <summary>Còn chờ và đã quá hạn ở cổng (học viên được tạo giao dịch mới).</summary>
    public bool IsExpiredAt(DateTimeOffset now) =>
        Status == PaymentStatus.Pending && ExpiresAt <= now;

    /// <summary>IPN báo thành công (P7). Đã chốt ⇒ <c>payment.already_processed</c>.</summary>
    public void MarkSucceeded(
        string? providerTxnNo,
        string? responseCode,
        DateTimeOffset now,
        string? providerResponse = null
    )
    {
        EnsurePending();
        ProviderResponse = providerResponse;
        ProviderTxnNo = Clip(providerTxnNo, ProviderTxnNoMaxLength);
        ResponseCode = Clip(responseCode, ResponseCodeMaxLength);
        ProcessedAt = now.ToUniversalTime();
        Status = PaymentStatus.Succeeded;
    }

    /// <summary>IPN báo thất bại/huỷ (<c>vnp_ResponseCode != 00</c>). Đã chốt ⇒ <c>payment.already_processed</c>.</summary>
    public void MarkFailed(
        string? providerTxnNo,
        string? responseCode,
        DateTimeOffset now,
        string? providerResponse = null
    )
    {
        EnsurePending();
        ProviderResponse = providerResponse;
        ProviderTxnNo = Clip(providerTxnNo, ProviderTxnNoMaxLength);
        ResponseCode = Clip(responseCode, ResponseCodeMaxLength);
        ProcessedAt = now.ToUniversalTime();
        Status = PaymentStatus.Failed;
    }

    private void EnsurePending()
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new DomainException(
                "payment.already_processed",
                DomainMessages.PaymentAlreadyProcessed
            );
        }
    }

    private static string? Clip(string? value, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
