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
/// link), giới hạn sự kiện vẽ/signal mỗi giây và khoảng lưu/xoá bảng theo (người, phòng), trần ảnh chụp (số/buổi, dung
/// lượng), trần kết nối mỗi người trong phòng, chu kỳ kiểm lại booking.
/// </summary>
public sealed class ClassroomSettings
{
    public const int DefaultJoinBeforeMinutes = 15;
    public const int DefaultJoinAfterMinutes = 30;
    public const int DefaultDrawEventsPerSecond = 60;
    public const int DefaultSignalEventsPerSecond = 50;
    public const int DefaultPersistIntervalSeconds = 10;
    public const int DefaultMaxSnapshotsPerSession = 50;
    public const int DefaultMaxSnapshotKilobytes = 2 * 1024;
    public const int MinSnapshotKilobytes = 64;
    public const int DefaultMaxConnectionsPerUserInRoom = 3;
    public const int DefaultAvailabilityRecheckSeconds = 30;

    /// <summary>Trần cứng của cột <c>data</c> (<see cref="Domain.Classroom.WhiteboardSnapshot.DataMaxLength"/>) tính theo KB.</summary>
    public const int WhiteboardSnapshotDataMaxKilobytes =
        Domain.Classroom.WhiteboardSnapshot.DataMaxLength / 1024;
    public const int MaxWindowMinutes = 24 * 60;
    public const string DefaultStunUrl = "stun:stun.l.google.com:19302";

    private static readonly string[] IceSchemes = ["stun:", "stuns:", "turn:", "turns:"];

    public ClassroomSettings(
        int joinBeforeMinutes = DefaultJoinBeforeMinutes,
        int joinAfterMinutes = DefaultJoinAfterMinutes,
        IReadOnlyList<IceServerDto>? iceServers = null,
        string? fallbackMeetingBaseUrl = null,
        int drawEventsPerSecond = DefaultDrawEventsPerSecond,
        int signalEventsPerSecond = DefaultSignalEventsPerSecond,
        int persistIntervalSeconds = DefaultPersistIntervalSeconds,
        int maxSnapshotsPerSession = DefaultMaxSnapshotsPerSession,
        int maxSnapshotKilobytes = DefaultMaxSnapshotKilobytes,
        int maxConnectionsPerUserInRoom = DefaultMaxConnectionsPerUserInRoom,
        int availabilityRecheckSeconds = DefaultAvailabilityRecheckSeconds,
        TurnSettings? turn = null
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(joinBeforeMinutes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(joinBeforeMinutes, MaxWindowMinutes);
        ArgumentOutOfRangeException.ThrowIfNegative(joinAfterMinutes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(joinAfterMinutes, MaxWindowMinutes);
        ArgumentOutOfRangeException.ThrowIfLessThan(drawEventsPerSecond, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(signalEventsPerSecond, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(persistIntervalSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSnapshotsPerSession, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSnapshotKilobytes, MinSnapshotKilobytes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            maxSnapshotKilobytes,
            WhiteboardSnapshotDataMaxKilobytes
        );
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConnectionsPerUserInRoom, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(availabilityRecheckSeconds, 1);
        PersistInterval = TimeSpan.FromSeconds(persistIntervalSeconds);
        MaxSnapshotsPerSession = maxSnapshotsPerSession;
        MaxSnapshotBytes = maxSnapshotKilobytes * 1024;
        MaxConnectionsPerUserInRoom = maxConnectionsPerUserInRoom;
        AvailabilityRecheck = TimeSpan.FromSeconds(availabilityRecheckSeconds);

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

        Turn = turn;
        JoinBefore = TimeSpan.FromMinutes(joinBeforeMinutes);
        JoinAfter = TimeSpan.FromMinutes(joinAfterMinutes);
        IceServers = servers;
        FallbackMeetingBaseUrl = fallback;
        DrawEventsPerSecond = drawEventsPerSecond;
        SignalEventsPerSecond = signalEventsPerSecond;
    }

    public static ClassroomSettings Default { get; } = new();

    /// <summary>TURN (credential ngắn hạn phát theo từng người vào phòng); <c>null</c> ⇒ chỉ STUN/ICE tĩnh như trước.</summary>
    public TurnSettings? Turn { get; }

    public TimeSpan JoinBefore { get; }

    public TimeSpan JoinAfter { get; }

    public IReadOnlyList<IceServerDto> IceServers { get; }

    /// <summary>Gốc link phòng dự phòng (kết thúc bằng <c>/</c>), <c>null</c> nếu không cấu hình.</summary>
    public string? FallbackMeetingBaseUrl { get; }

    public int DrawEventsPerSecond { get; }

    public int SignalEventsPerSecond { get; }

    /// <summary>Khoảng tối thiểu giữa hai lần lưu/xoá bảng của một người trong một phòng (mặc định 10 giây).</summary>
    public TimeSpan PersistInterval { get; }

    /// <summary>Số ảnh chụp tối đa mỗi buổi; vượt ⇒ xoá ảnh chụp <c>Manual</c> cũ nhất (mặc định 50).</summary>
    public int MaxSnapshotsPerSession { get; }

    /// <summary>Dung lượng JSON tối đa của một ảnh chụp (byte UTF-8, mặc định 2 MB) — cũng là trần dung lượng bảng.</summary>
    public int MaxSnapshotBytes { get; }

    /// <summary>Số kết nối tối đa của một người trong một phòng học (mặc định 3).</summary>
    public int MaxConnectionsPerUserInRoom { get; }

    /// <summary>Thời gian giữ kết quả kiểm lại booking/buổi còn hiệu lực khi đang trong phòng (mặc định 30 giây).</summary>
    public TimeSpan AvailabilityRecheck { get; }

    /// <summary>Đầu cửa sổ vào lớp của buổi bắt đầu lúc <paramref name="startsAt"/>.</summary>
    public DateTimeOffset JoinFrom(DateTimeOffset startsAt) => startsAt - JoinBefore;

    /// <summary>Cuối cửa sổ vào lớp của buổi kết thúc lúc <paramref name="endsAt"/>.</summary>
    public DateTimeOffset JoinUntil(DateTimeOffset endsAt) => endsAt + JoinAfter;
}
