using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Withdrawals;

namespace TutorPlatform.Infrastructure.Payments;

/// <summary>
/// Chọn cổng thanh toán (mục <c>Payments</c>, P9). <see cref="Provider"/> bỏ trống ⇒ <see cref="PaymentProvider.Simulated"/>
/// ở Development/Testing, <see cref="PaymentProvider.VnPay"/> ở môi trường khác; cổng giả lập bị cấm ở Production.
/// </summary>
public sealed class PaymentOptions
{
    public const string SectionName = "Payments";

    public PaymentProvider? Provider { get; set; }

    public SimulatorOptions Simulator { get; set; } = new();

    /// <summary>Phí nền tảng trên mỗi buổi giải ngân (%, 0–50, mặc định 10 — P4).</summary>
    public decimal PlatformFeePercent { get; set; } = PayoutSettings.DefaultPlatformFeePercent;

    /// <summary>Số buổi tối đa job giải ngân xử lý mỗi lần chạy (1–1000, mặc định 100).</summary>
    public int ReleaseBatchSize { get; set; } = PayoutSettings.DefaultReleaseBatchSize;

    /// <summary>Số tiền rút tối thiểu (VND nguyên &gt; 0, mặc định 50.000 — P11).</summary>
    public decimal MinWithdrawal { get; set; } = Withdrawal.DefaultMinAmount;

    /// <summary>Provider đã chốt (sau PostConfigure luôn có giá trị).</summary>
    public PaymentProvider EffectiveProvider => Provider ?? PaymentProvider.VnPay;

    /// <summary>Cổng giả lập được bật rõ cho môi trường ngoài Development/Testing (tiền trong hệ thống là tiền giả).</summary>
    public bool SimulatedFundsOnly =>
        EffectiveProvider == PaymentProvider.Simulated && Simulator.AllowInNonDevelopment;

    /// <summary>Môi trường được dùng cổng giả lập mà không cần cờ <see cref="SimulatorOptions.AllowInNonDevelopment"/>.</summary>
    public static bool IsDevelopmentOrTesting(Microsoft.Extensions.Hosting.IHostEnvironment env)
    {
        ArgumentNullException.ThrowIfNull(env);
        return env.EnvironmentName is "Development" or "Testing";
    }

    /// <summary>Cổng giả lập được phép chạy (và map trang <c>/api/payments/simulator</c>) trong môi trường này.</summary>
    public bool IsSimulatorAllowed(Microsoft.Extensions.Hosting.IHostEnvironment env) =>
        EffectiveProvider == PaymentProvider.Simulated
        && (IsDevelopmentOrTesting(env) || Simulator.AllowInNonDevelopment);
}

/// <summary>Cổng giả lập (<c>Payments:Simulator</c>).</summary>
public sealed class SimulatorOptions
{
    /// <summary>
    /// Khoá ký giả lập. Bỏ trống ⇒ sinh ngẫu nhiên mỗi lần chạy (URL giả lập cũ mất hiệu lực sau khi khởi động lại).
    /// Không phải bí mật thật — chỉ dùng cho cổng giả lập.
    /// </summary>
    public string? HashSecret { get; set; }

    /// <summary>Gốc URL công khai của API để trình duyệt/WebView mở trang giả lập (vd. <c>http://localhost:5080</c>).</summary>
    public string BaseUrl { get; set; } = "http://localhost:5080";

    /// <summary>
    /// Cho phép cổng giả lập ngoài Development/Testing (demo công khai không có tài khoản VNPay). Mặc định <c>false</c>:
    /// <c>Provider = Simulated</c> ở môi trường khác thì không khởi động. Bật ⇒ log cảnh báo lúc khởi động và admin
    /// KHÔNG duyệt được yêu cầu rút tiền (409 <c>withdrawal.simulated_funds</c>) vì mọi tiền vào hệ thống là tiền giả lập.
    /// </summary>
    public bool AllowInNonDevelopment { get; set; }
}

/// <summary>
/// Cấu hình VNPay (mục <c>VnPay</c>). <see cref="TmnCode"/>/<see cref="HashSecret"/> CHỈ đặt bằng user-secrets hoặc biến
/// môi trường (<c>VnPay__HashSecret</c>); bắt buộc khi <c>Payments:Provider = VnPay</c>.
/// </summary>
public sealed class VnPayOptions
{
    public const string SectionName = "VnPay";

    /// <summary>Trang thanh toán sandbox (https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html).</summary>
    public const string SandboxPayUrl = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";

    public string TmnCode { get; set; } = string.Empty;

    public string HashSecret { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = SandboxPayUrl;

    /// <summary>URL tuyệt đối của <c>GET /api/payments/vnpay/return</c> (vnp_ReturnUrl).</summary>
    public string ReturnUrl { get; set; } = string.Empty;

    public bool IsValid =>
        TmnCode.Length is > 0 and <= 8
        && !string.IsNullOrWhiteSpace(HashSecret)
        && Uri.TryCreate(BaseUrl, UriKind.Absolute, out _)
        && Uri.TryCreate(ReturnUrl, UriKind.Absolute, out _);
}
