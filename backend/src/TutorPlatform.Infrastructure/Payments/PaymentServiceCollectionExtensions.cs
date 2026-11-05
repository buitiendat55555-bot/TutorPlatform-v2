using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Payments.Abstractions;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Application.Wallet;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Infrastructure.Payments;

public static class PaymentServiceCollectionExtensions
{
    /// <summary>Môi trường test tích hợp (trùng tên với Api).</summary>
    private const string TestingEnvironment = "Testing";

    /// <summary>
    /// Cổng thanh toán theo <c>Payments:Provider</c> (P9). Bỏ trống ⇒ Simulated ở Development/Testing, VnPay ở môi
    /// trường khác. Kiểm lúc khởi động: Simulated chỉ ở Development/Testing trừ khi bật
    /// <c>Payments:Simulator:AllowInNonDevelopment</c> (khi đó cảnh báo lúc khởi động và chặn duyệt rút tiền); VnPay cần đủ <c>VnPay:TmnCode</c>,
    /// <c>VnPay:HashSecret</c>, <c>VnPay:ReturnUrl</c> (user-secrets/biến môi trường — không bao giờ commit).
    /// </summary>
    public static IServiceCollection AddPayments(this IServiceCollection services)
    {
        services
            .AddOptions<PaymentOptions>()
            .BindConfiguration(PaymentOptions.SectionName)
            .PostConfigure<IHostEnvironment>(
                (o, env) =>
                    o.Provider ??=
                        env.IsDevelopment() || env.IsEnvironment(TestingEnvironment)
                            ? PaymentProvider.Simulated
                            : PaymentProvider.VnPay
            )
            .Validate(
                o =>
                    o.Provider is PaymentProvider.VnPay or PaymentProvider.Simulated
                    && Uri.TryCreate(o.Simulator.BaseUrl, UriKind.Absolute, out _),
                "Payments:Provider phải là VnPay hoặc Simulated; Payments:Simulator:BaseUrl phải là URL tuyệt đối."
            )
            .Validate<IHostEnvironment>(
                (o, env) => o.Provider != PaymentProvider.Simulated || o.IsSimulatorAllowed(env),
                "Cổng thanh toán giả lập chỉ dùng ở Development/Testing, trừ khi bật rõ "
                    + "Payments:Simulator:AllowInNonDevelopment=true (demo công khai, tiền giả lập)."
            )
            .Validate(
                o =>
                    PayoutSettings.IsValidFeePercent(o.PlatformFeePercent)
                    && PayoutSettings.IsValidBatchSize(o.ReleaseBatchSize),
                "Payments:PlatformFeePercent phải trong 0–50 và Payments:ReleaseBatchSize trong 1–1000."
            )
            .Validate(
                o => WalletSettings.IsValidMinWithdrawal(o.MinWithdrawal),
                "Payments:MinWithdrawal phải là số nguyên VND > 0."
            )
            .ValidateOnStart();

        services.AddSingleton(sp =>
        {
            var o = sp.GetRequiredService<IOptions<PaymentOptions>>().Value;
            return new PayoutSettings(o.PlatformFeePercent, o.ReleaseBatchSize);
        });
        services.AddSingleton(sp =>
        {
            var o = sp.GetRequiredService<IOptions<PaymentOptions>>().Value;
            return new WalletSettings(o.MinWithdrawal, payoutsBlocked: o.SimulatedFundsOnly);
        });
        services.AddHostedService<SimulatorWarningService>();

        services
            .AddOptions<VnPayOptions>()
            .BindConfiguration(VnPayOptions.SectionName)
            .Validate<IOptions<PaymentOptions>>(
                (o, payments) =>
                    payments.Value.EffectiveProvider != PaymentProvider.VnPay || o.IsValid,
                "Payments:Provider = VnPay cần VnPay:TmnCode (8 ký tự), VnPay:HashSecret, VnPay:BaseUrl và "
                    + "VnPay:ReturnUrl (URL tuyệt đối) — đặt bằng user-secrets hoặc biến môi trường."
            )
            .ValidateOnStart();

        services.AddSingleton<VnPayGateway>();
        services.AddSingleton<SimulatedPaymentGateway>();
        services.AddSingleton<IPaymentGateway>(sp =>
            sp.GetRequiredService<IOptions<PaymentOptions>>().Value.EffectiveProvider
            == PaymentProvider.Simulated
                ? sp.GetRequiredService<SimulatedPaymentGateway>()
                : sp.GetRequiredService<VnPayGateway>()
        );
        return services;
    }
}
