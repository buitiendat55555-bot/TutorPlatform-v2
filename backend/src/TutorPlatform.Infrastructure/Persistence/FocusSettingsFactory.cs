using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using TutorPlatform.Application.Focus;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// Dựng <see cref="FocusSettings"/> từ <c>Focus:*</c>. <c>Focus:DemoMode=true</c> chỉ hợp lệ ngoài Production (stack
/// local quay demo); bật ở Production ⇒ ném lỗi, app không khởi động được — phiên 25 phút của bản thật không bị rút.
/// </summary>
public static class FocusSettingsFactory
{
    public const string Section = "Focus";

    /// <param name="environment">Không có (container dựng tay trong test) thì coi như Production: cờ demo bị chặn.</param>
    public static FocusSettings Create(IConfiguration configuration, IHostEnvironment? environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var demo = configuration.GetSection(Section).GetValue("DemoMode", false);
        if (demo && (environment is null || environment.IsProduction()))
        {
            throw new InvalidOperationException(
                "Focus:DemoMode chỉ dùng cho stack demo local, không được bật ở Production."
            );
        }

        return new FocusSettings { DemoMode = demo };
    }
}

/// <summary>Dựng <see cref="FocusSettings"/> ngay lúc khởi động: <c>Focus:DemoMode</c> bật ở Production làm API từ chối chạy.</summary>
internal sealed class FocusSettingsCheck(FocusSettings settings) : IHostedService
{
    public FocusSettings Settings { get; } = settings;

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
