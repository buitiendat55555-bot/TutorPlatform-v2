using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Application.Payments.Abstractions;

/// <summary>Dữ liệu dựng URL thanh toán ở cổng (thời gian UTC, cổng tự đổi sang giờ của mình).</summary>
public sealed record PaymentUrlRequest(
    string TxnRef,
    decimal Amount,
    string OrderInfo,
    string ClientIp,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt
);

/// <summary>
/// Tham số cổng gửi về (IPN/return) đã kiểm chữ ký. <paramref name="Amount"/> là VND (đã chia 100 với VNPay);
/// <paramref name="Raw"/> là toàn bộ tham số của cổng <b>trừ</b> chữ ký (<c>vnp_SecureHash</c>, <c>vnp_SecureHashType</c>)
/// — lưu để đối soát.
/// </summary>
public sealed record PaymentCallback(
    string TxnRef,
    decimal Amount,
    string? ResponseCode,
    string? TransactionStatus,
    string? ProviderTxnNo,
    IReadOnlyDictionary<string, string> Raw
)
{
    /// <summary>Mã thành công của VNPay cho cả <c>vnp_ResponseCode</c> và <c>vnp_TransactionStatus</c>.</summary>
    public const string SuccessCode = "00";

    /// <summary>Giao dịch thành công: cả <c>vnp_ResponseCode</c> và <c>vnp_TransactionStatus</c> = <c>00</c>.</summary>
    public bool IsSuccess => ResponseCode == SuccessCode && TransactionStatus == SuccessCode;
}

/// <summary>Kết quả kiểm tham số cổng gửi về.</summary>
public enum PaymentCallbackStatus
{
    /// <summary>Chữ ký đúng, đủ tham số (<see cref="PaymentCallbackVerification.Callback"/> khác null).</summary>
    Valid = 0,

    /// <summary>Thiếu/sai chữ ký (IPN → <c>97</c>).</summary>
    InvalidSignature = 1,

    /// <summary>Chữ ký đúng nhưng thiếu/sai định dạng tham số bắt buộc (IPN → <c>99</c>).</summary>
    Malformed = 2,
}

public sealed record PaymentCallbackVerification(
    PaymentCallbackStatus Status,
    PaymentCallback? Callback
)
{
    public static PaymentCallbackVerification InvalidSignature { get; } =
        new(PaymentCallbackStatus.InvalidSignature, null);

    public static PaymentCallbackVerification Malformed { get; } =
        new(PaymentCallbackStatus.Malformed, null);

    public static PaymentCallbackVerification Valid(PaymentCallback callback) =>
        new(PaymentCallbackStatus.Valid, callback);
}

/// <summary>
/// Cổng thanh toán (P9): <c>VnPayGateway</c> (sandbox/thật) hoặc <c>SimulatedPaymentGateway</c> (dev/test, cùng định
/// dạng tham số và cách ký như VNPay nhưng khoá giả lập) — chọn bằng <c>Payments:Provider</c>.
/// </summary>
public interface IPaymentGateway
{
    PaymentProvider Provider { get; }

    /// <summary>URL chuyển học viên sang trang thanh toán (đã ký).</summary>
    string CreatePaymentUrl(PaymentUrlRequest request);

    /// <summary>Kiểm chữ ký (so sánh thời gian hằng) và đọc tham số IPN/return.</summary>
    PaymentCallbackVerification VerifyCallback(IReadOnlyDictionary<string, string> parameters);
}
