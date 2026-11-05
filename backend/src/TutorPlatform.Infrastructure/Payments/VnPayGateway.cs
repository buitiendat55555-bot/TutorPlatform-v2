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

    public PaymentCallbackVerification VerifyCallback(
        IReadOnlyDictionary<string, string> parameters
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
