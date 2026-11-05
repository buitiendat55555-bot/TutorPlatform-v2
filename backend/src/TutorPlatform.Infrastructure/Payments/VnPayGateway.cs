using System.Globalization;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Payments.Abstractions;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Infrastructure.Payments;

/// <summary>
/// Giao thức thanh toán VNPay 2.1.0 (https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html) dùng chung cho cổng
/// thật và cổng giả lập: dựng URL <c>vnp_Command=pay</c> đã ký, kiểm chữ ký và đọc tham số IPN/return.
/// </summary>
public abstract class VnPayProtocolGateway : IPaymentGateway
{
    public const string Version = "2.1.0";
    public const string Command = "pay";
    public const string CurrencyCode = "VND";
    public const string Locale = "vn";
    public const string OrderType = "other";
    public const string DateFormat = "yyyyMMddHHmmss";

    /// <summary>Chặn query bất thường trước khi tính HMAC (VNPay gửi khoảng 12 tham số ngắn).</summary>
    public const int MaxParameters = 50;
    public const int MaxValueLength = 1000;

    private const string FallbackIp = "127.0.0.1";

    private readonly string _tmnCode;
    private readonly string _hashSecret;
    private readonly string _payUrl;
    private readonly string _returnUrl;
    private readonly TimeZoneInfo _timeZone;

    protected VnPayProtocolGateway(
        string tmnCode,
        string hashSecret,
        string payUrl,
        string returnUrl,
        TimeZoneInfo timeZone
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tmnCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(hashSecret);
        ArgumentException.ThrowIfNullOrWhiteSpace(payUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(returnUrl);
        ArgumentNullException.ThrowIfNull(timeZone);
        _tmnCode = tmnCode;
        _hashSecret = hashSecret;
        _payUrl = payUrl;
        _returnUrl = returnUrl;
        _timeZone = timeZone;
    }

    public abstract PaymentProvider Provider { get; }

    protected string TmnCode => _tmnCode;

    public string CreatePaymentUrl(PaymentUrlRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = Version,
            ["vnp_Command"] = Command,
            ["vnp_TmnCode"] = _tmnCode,
            ["vnp_Amount"] = ToVnPayAmount(request.Amount),
            ["vnp_CreateDate"] = FormatDate(request.CreatedAt),
            ["vnp_CurrCode"] = CurrencyCode,
            ["vnp_IpAddr"] = NormalizeIp(request.ClientIp),
            ["vnp_Locale"] = Locale,
            ["vnp_OrderInfo"] = request.OrderInfo,
            ["vnp_OrderType"] = OrderType,
            ["vnp_ReturnUrl"] = _returnUrl,
            ["vnp_ExpireDate"] = FormatDate(request.ExpiresAt),
            ["vnp_TxnRef"] = request.TxnRef,
        };
        return $"{_payUrl}?{VnPaySigner.BuildSignedQuery(_hashSecret, parameters)}";
    }

    /// <summary>
    /// Kiểm chữ ký rồi kiểm "hình dạng" kết quả giao dịch: đúng <c>vnp_TmnCode</c> của cấu hình, đủ
    /// <see cref="RequiredCallbackKeys"/>, không có <see cref="RequestOnlyKeys"/> (chặn dùng lại query của URL thanh toán
    /// đã ký làm IPN giả để đánh dấu giao dịch thất bại) ⇒ sai là <see cref="PaymentCallbackStatus.NotACallback"/>.
    /// </summary>
    public PaymentCallbackVerification VerifyCallback(
        IReadOnlyDictionary<string, string> parameters
    ) => Verify(parameters, IsCallbackShape);

    /// <summary>
    /// Kiểm chữ ký của chính URL thanh toán (request <c>vnp_Command=pay</c>, đúng <c>vnp_TmnCode</c>) — dùng cho trang
    /// cổng giả lập đọc đơn.
    /// </summary>
    protected PaymentCallbackVerification VerifyPaymentRequest(
        IReadOnlyDictionary<string, string> parameters
    ) => Verify(parameters, raw => raw.GetValueOrDefault("vnp_Command") == Command);

    /// <summary>Tham số bắt buộc (khác rỗng) của mọi kết quả giao dịch VNPay gửi về (IPN/return).</summary>
    public static IReadOnlyList<string> RequiredCallbackKeys { get; } =
    ["vnp_ResponseCode", "vnp_TransactionStatus", "vnp_TransactionNo", "vnp_PayDate"];

    /// <summary>Tham số chỉ có trong request thanh toán, không bao giờ có trong kết quả giao dịch.</summary>
    public static IReadOnlyList<string> RequestOnlyKeys { get; } =
    [
        "vnp_Command",
        "vnp_ReturnUrl",
        "vnp_CreateDate",
        "vnp_IpAddr",
        "vnp_ExpireDate",
        "vnp_Locale",
        "vnp_CurrCode",
        "vnp_OrderType",
        "vnp_Version",
    ];

    private static bool IsCallbackShape(IReadOnlyDictionary<string, string> raw) =>
        RequiredCallbackKeys.All(k => !string.IsNullOrWhiteSpace(raw.GetValueOrDefault(k)))
        && !RequestOnlyKeys.Any(k => !string.IsNullOrEmpty(raw.GetValueOrDefault(k)));

    private PaymentCallbackVerification Verify(
        IReadOnlyDictionary<string, string> parameters,
        Func<IReadOnlyDictionary<string, string>, bool> hasExpectedShape
    )
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (
            parameters.Count > MaxParameters
            || parameters.Any(p => p.Key.Length > MaxValueLength || p.Value.Length > MaxValueLength)
            || !VnPaySigner.Verify(_hashSecret, parameters)
        )
        {
            return PaymentCallbackVerification.InvalidSignature;
        }

        var raw = new SortedDictionary<string, string>(
            parameters
                .Where(p => VnPaySigner.IsSignedKey(p.Key))
                .ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal),
            StringComparer.Ordinal
        );
        if (
            !string.Equals(raw.GetValueOrDefault("vnp_TmnCode"), _tmnCode, StringComparison.Ordinal)
            || !hasExpectedShape(raw)
        )
        {
            return PaymentCallbackVerification.NotACallback;
        }

        if (
            !raw.TryGetValue("vnp_TxnRef", out var txnRef)
            || string.IsNullOrWhiteSpace(txnRef)
            || !raw.TryGetValue("vnp_Amount", out var amountText)
            || !long.TryParse(
                amountText,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var amount
            )
        )
        {
            return PaymentCallbackVerification.Malformed;
        }

        return PaymentCallbackVerification.Valid(
            new PaymentCallback(
                txnRef,
                amount / 100m,
                raw.GetValueOrDefault("vnp_ResponseCode"),
                raw.GetValueOrDefault("vnp_TransactionStatus"),
                raw.GetValueOrDefault("vnp_TransactionNo"),
                raw
            )
        );
    }

    /// <summary><c>vnp_Amount</c> = số tiền VND × 100, không dấu phân cách.</summary>
    public static string ToVnPayAmount(decimal amount) =>
        decimal.ToInt64(amount * 100m).ToString(CultureInfo.InvariantCulture);

    /// <summary>Giờ <c>Asia/Ho_Chi_Minh</c> (GMT+7) định dạng <c>yyyyMMddHHmmss</c>.</summary>
    protected string FormatDate(DateTimeOffset value) =>
        TimeZoneInfo
            .ConvertTime(value, _timeZone)
            .ToString(DateFormat, CultureInfo.InvariantCulture);

    protected string HashSecret => _hashSecret;

    /// <summary><c>vnp_IpAddr</c> dài 7–45 ký tự: IP rỗng/quá ngắn (vd. <c>::1</c>) dùng loopback IPv4.</summary>
    private static string NormalizeIp(string? ip) =>
        ip is { Length: >= 7 and <= 45 } ? ip : FallbackIp;
}

/// <summary>Cổng VNPay sandbox/thật (<c>Payments:Provider = VnPay</c>), cấu hình mục <c>VnPay</c>.</summary>
public sealed class VnPayGateway(IOptions<VnPayOptions> options, BookingSettings settings)
    : VnPayProtocolGateway(
        options.Value.TmnCode,
        options.Value.HashSecret,
        options.Value.BaseUrl,
        options.Value.ReturnUrl,
        settings.TimeZone
    )
{
    public override PaymentProvider Provider => PaymentProvider.VnPay;
}
