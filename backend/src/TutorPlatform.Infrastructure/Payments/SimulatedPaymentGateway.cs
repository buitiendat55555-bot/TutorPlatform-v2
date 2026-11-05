using System.Globalization;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Infrastructure.Payments;

/// <summary>Đơn đang chờ thanh toán đọc từ URL giả lập (đã kiểm chữ ký).</summary>
public sealed record SimulatedOrder(string TxnRef, decimal Amount, string? OrderInfo);

/// <summary>
/// Cổng giả lập (P9, <c>Payments:Provider = Simulated</c>, chỉ ngoài Production): cùng định dạng tham số và cách ký như
/// VNPay nhưng khoá ký giả lập (<c>Payments:Simulator:HashSecret</c> hoặc ngẫu nhiên mỗi lần chạy). URL thanh toán trỏ
/// tới trang <see cref="SimulatorPath"/> của chính API; trang đó dựng tham số IPN đã ký bằng
/// <see cref="CreateCallback"/> rồi gọi CÙNG handler IPN — luồng ghi sổ giống hệt cổng thật.
/// </summary>
public sealed class SimulatedPaymentGateway : VnPayProtocolGateway
{
    public const string SimulatorPath = "/api/payments/simulator";
    public const string ReturnPath = "/api/payments/vnpay/return";
    public const string SimulatedTmnCode = "SIMULATE";

    /// <summary>Mã lỗi VNPay "khách hàng huỷ giao dịch" dùng cho nút Thất bại.</summary>
    public const string CancelledResponseCode = "24";
    public const string FailedTransactionStatus = "02";

    private readonly TimeProvider _timeProvider;

    public SimulatedPaymentGateway(
        IOptions<PaymentOptions> options,
        BookingSettings settings,
        TimeProvider timeProvider
    )
        : base(
            SimulatedTmnCode,
            ResolveSecret(options.Value.Simulator.HashSecret),
            options.Value.Simulator.BaseUrl.TrimEnd('/') + SimulatorPath,
            options.Value.Simulator.BaseUrl.TrimEnd('/') + ReturnPath,
            settings.TimeZone
        ) => _timeProvider = timeProvider;

    public override PaymentProvider Provider => PaymentProvider.Simulated;

    /// <summary>Đọc đơn từ query của URL giả lập; chữ ký sai/thiếu tham số ⇒ <c>null</c>.</summary>
    public SimulatedOrder? ReadOrder(IReadOnlyDictionary<string, string> parameters)
    {
        var verification = VerifyPaymentRequest(parameters);
        return verification.Callback is { } callback
            ? new SimulatedOrder(
                callback.TxnRef,
                callback.Amount,
                callback.Raw.GetValueOrDefault("vnp_OrderInfo")
            )
            : null;
    }

    /// <summary>
    /// Tham số IPN (đã ký bằng khoá giả lập) cho đơn trong <paramref name="parameters"/>: thành công
    /// (<c>00</c>/<c>00</c>) hoặc khách huỷ (<c>24</c>/<c>02</c>). Đơn sai chữ ký ⇒ <c>null</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string>? CreateCallback(
        IReadOnlyDictionary<string, string> parameters,
        bool success
    )
    {
        if (ReadOrder(parameters) is not { } order)
        {
            return null;
        }

        var callback = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Amount"] = ToVnPayAmount(order.Amount),
            ["vnp_BankCode"] = "SIMULATOR",
            ["vnp_CardType"] = "ATM",
            ["vnp_OrderInfo"] = order.OrderInfo ?? string.Empty,
            ["vnp_PayDate"] = FormatDate(_timeProvider.GetUtcNow()),
            ["vnp_ResponseCode"] = success ? "00" : CancelledResponseCode,
            ["vnp_TmnCode"] = TmnCode,
            ["vnp_TransactionNo"] = RandomNumberGenerator
                .GetInt32(10_000_000, 100_000_000)
                .ToString(CultureInfo.InvariantCulture),
            ["vnp_TransactionStatus"] = success ? "00" : FailedTransactionStatus,
            ["vnp_TxnRef"] = order.TxnRef,
        };
        callback[VnPaySigner.SecureHashKey] = VnPaySigner.Sign(
            HashSecret,
            VnPaySigner.BuildSignData(callback)
        );
        return callback;
    }

    private static string ResolveSecret(string? configured) =>
        string.IsNullOrWhiteSpace(configured)
            ? Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
            : configured;
}
