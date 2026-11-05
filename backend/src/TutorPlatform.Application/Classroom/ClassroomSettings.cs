namespace TutorPlatform.Application.Classroom;

/// <summary>Một ICE server cho WebRTC (R8): <c>stun:</c>/<c>turn:</c>/<c>turns:</c>; TURN kèm username/credential.</summary>
public sealed record IceServerDto(
    IReadOnlyList<string> Urls,
    string? Username = null,
    string? Credential = null
);

/// <summary>
/// Cấu hình phòng học (singleton, mục <c>Classroom:*</c>; Infrastructure dựng từ cấu hình): cửa sổ vào lớp R9
/// (<see cref="JoinBefore"/> trước giờ bắt đầu, <see cref="JoinAfter"/> sau giờ kết thúc), ICE servers (mặc định STUN công
/// khai của Google; TURN và credential đặt qua user-secrets/biến môi trường), gốc link phòng dự phòng (trống ⇒ không sinh
/// link), giới hạn sự kiện vẽ/signal mỗi giây theo kết nối.
/// </summary>
public sealed class ClassroomSettings
{
    public const int DefaultJoinBeforeMinutes = 15;
    public const int DefaultJoinAfterMinutes = 30;
    public const int DefaultDrawEventsPerSecond = 60;
    public const int DefaultSignalEventsPerSecond = 50;
    public const int MaxWindowMinutes = 24 * 60;
    public const string DefaultStunUrl = "stun:stun.l.google.com:19302";

    private static readonly string[] IceSchemes = ["stun:", "stuns:", "turn:", "turns:"];

    public ClassroomSettings(
        int joinBeforeMinutes = DefaultJoinBeforeMinutes,
        int joinAfterMinutes = DefaultJoinAfterMinutes,
        IReadOnlyList<IceServerDto>? iceServers = null,
        string? fallbackMeetingBaseUrl = null,
        int drawEventsPerSecond = DefaultDrawEventsPerSecond,
        int signalEventsPerSecond = DefaultSignalEventsPerSecond
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(joinBeforeMinutes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(joinBeforeMinutes, MaxWindowMinutes);
        ArgumentOutOfRangeException.ThrowIfNegative(joinAfterMinutes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(joinAfterMinutes, MaxWindowMinutes);
        ArgumentOutOfRangeException.ThrowIfLessThan(drawEventsPerSecond, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(signalEventsPerSecond, 1);

        var servers = iceServers is { Count: > 0 }
            ? iceServers
            : [new IceServerDto([DefaultStunUrl])];
        foreach (var server in servers)
        {
            if (
                server.Urls is not { Count: > 0 }
                || server.Urls.Any(u =>
                    string.IsNullOrWhiteSpace(u)
                    || !IceSchemes.Any(s => u.StartsWith(s, StringComparison.OrdinalIgnoreCase))
                )
            )
            {
                throw new ArgumentException(
                    "Mỗi ICE server cần ít nhất một URL stun:/stuns:/turn:/turns:.",
                    nameof(iceServers)
                );
            }
        }

        string? fallback = null;
        if (!string.IsNullOrWhiteSpace(fallbackMeetingBaseUrl))
        {
            if (
                !Uri.TryCreate(fallbackMeetingBaseUrl, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
                || !string.IsNullOrEmpty(uri.Query)
                || !string.IsNullOrEmpty(uri.Fragment)
            )
            {
                throw new ArgumentException(
                    "Classroom:FallbackMeetingBaseUrl phải là URL http/https tuyệt đối, không query/fragment.",
                    nameof(fallbackMeetingBaseUrl)
                );
            }

            fallback = fallbackMeetingBaseUrl.Trim().TrimEnd('/') + "/";
        }

        JoinBefore = TimeSpan.FromMinutes(joinBeforeMinutes);
        JoinAfter = TimeSpan.FromMinutes(joinAfterMinutes);
        IceServers = servers;
        FallbackMeetingBaseUrl = fallback;
        DrawEventsPerSecond = drawEventsPerSecond;
        SignalEventsPerSecond = signalEventsPerSecond;
    }

    public static ClassroomSettings Default { get; } = new();

    public TimeSpan JoinBefore { get; }

    public TimeSpan JoinAfter { get; }

    public IReadOnlyList<IceServerDto> IceServers { get; }

    /// <summary>Gốc link phòng dự phòng (kết thúc bằng <c>/</c>), <c>null</c> nếu không cấu hình.</summary>
    public string? FallbackMeetingBaseUrl { get; }

    public int DrawEventsPerSecond { get; }

    public int SignalEventsPerSecond { get; }

    /// <summary>Đầu cửa sổ vào lớp của buổi bắt đầu lúc <paramref name="startsAt"/>.</summary>
    public DateTimeOffset JoinFrom(DateTimeOffset startsAt) => startsAt - JoinBefore;

    /// <summary>Cuối cửa sổ vào lớp của buổi kết thúc lúc <paramref name="endsAt"/>.</summary>
    public DateTimeOffset JoinUntil(DateTimeOffset endsAt) => endsAt + JoinAfter;
}
