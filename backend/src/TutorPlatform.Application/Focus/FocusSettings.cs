using TutorPlatform.Domain.Focus;

namespace TutorPlatform.Application.Focus;

/// <summary>
/// Cấu hình chế độ tập trung (mục <c>Focus:*</c>). Mặc định một phiên 25 phút (<see cref="FocusRules.Duration"/>).
/// <c>Focus:DemoMode=true</c> rút phiên còn <see cref="DemoDuration"/> để quay demo — chỉ stack local (demo-local.sh
/// <c>--short-focus</c>) bật; môi trường Production bật cờ này thì app dừng lúc khởi động.
/// </summary>
public sealed record FocusSettings
{
    /// <summary>Độ dài phiên ở chế độ demo.</summary>
    public static readonly TimeSpan DemoDuration = TimeSpan.FromSeconds(60);

    public bool DemoMode { get; init; }

    public TimeSpan SessionDuration => DemoMode ? DemoDuration : FocusRules.Duration;
}
