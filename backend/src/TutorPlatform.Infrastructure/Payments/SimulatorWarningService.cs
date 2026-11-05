using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TutorPlatform.Infrastructure.Payments;

/// <summary>
/// Cảnh báo lúc khởi động khi cổng giả lập chạy ngoài Development/Testing nhờ
/// <c>Payments:Simulator:AllowInNonDevelopment=true</c>: ai cũng "thanh toán" được bằng nút giả lập, nên tiền trong hệ
/// thống là tiền giả và duyệt rút tiền bị chặn.
/// </summary>
internal sealed partial class SimulatorWarningService(
    IOptions<PaymentOptions> options,
    IHostEnvironment environment,
    ILogger<SimulatorWarningService> logger
) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var o = options.Value;
        if (
            o.IsSimulatorAllowed(environment) && !PaymentOptions.IsDevelopmentOrTesting(environment)
        )
        {
            LogSimulatorEnabled(logger, environment.EnvironmentName);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "CỔNG THANH TOÁN GIẢ LẬP đang bật ở môi trường {Environment} (Payments:Simulator:AllowInNonDevelopment=true): "
            + "mọi khoản thanh toán là giả lập, duyệt rút tiền bị chặn. Chỉ dùng cho demo."
    )]
    private static partial void LogSimulatorEnabled(ILogger logger, string environment);
}
