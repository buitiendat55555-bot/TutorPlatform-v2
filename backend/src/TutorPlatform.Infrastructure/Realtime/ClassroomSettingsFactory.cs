using Microsoft.Extensions.Configuration;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>
/// Dựng <see cref="ClassroomSettings"/> từ mục <c>Classroom:*</c>. <c>Classroom:IceServers</c> là danh sách
/// <c>{ Urls: [..], Username?, Credential? }</c> — TURN credential đặt bằng user-secrets/biến môi trường (vd.
/// <c>Classroom__IceServers__1__Credential</c>), không commit. Danh sách trống ⇒ STUN công khai mặc định.
/// </summary>
internal static class ClassroomSettingsFactory
{
    public const string Section = "Classroom";

    public static ClassroomSettings Create(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var section = configuration.GetSection(Section);
        var iceServers = section
            .GetSection("IceServers")
            .GetChildren()
            .Select(s => new IceServerDto(
                [
                    .. s.GetSection("Urls")
                        .GetChildren()
                        .Select(u => u.Value)
                        .Where(u => !string.IsNullOrWhiteSpace(u))
                        .Select(u => u!.Trim()),
                ],
                Blank(s["Username"]),
                Blank(s["Credential"])
            ))
            .ToList();
        try
        {
            var turn = CreateTurn(section.GetSection("Turn"));
            return new ClassroomSettings(
                section.GetValue("JoinBeforeMinutes", ClassroomSettings.DefaultJoinBeforeMinutes),
                section.GetValue("JoinAfterMinutes", ClassroomSettings.DefaultJoinAfterMinutes),
                iceServers,
                section["FallbackMeetingBaseUrl"],
                section.GetValue(
                    "DrawEventsPerSecond",
                    ClassroomSettings.DefaultDrawEventsPerSecond
                ),
                section.GetValue(
                    "SignalEventsPerSecond",
                    ClassroomSettings.DefaultSignalEventsPerSecond
                ),
                section.GetValue(
                    "PersistIntervalSeconds",
                    ClassroomSettings.DefaultPersistIntervalSeconds
                ),
                section.GetValue(
                    "MaxSnapshotsPerSession",
                    ClassroomSettings.DefaultMaxSnapshotsPerSession
                ),
                section.GetValue(
                    "MaxSnapshotKilobytes",
                    ClassroomSettings.DefaultMaxSnapshotKilobytes
                ),
                section.GetValue(
                    "MaxConnectionsPerUserInRoom",
                    ClassroomSettings.DefaultMaxConnectionsPerUserInRoom
                ),
                section.GetValue(
                    "AvailabilityRecheckSeconds",
                    ClassroomSettings.DefaultAvailabilityRecheckSeconds
                ),
                turn
            );
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(
                "Cấu hình Classroom:* không hợp lệ (JoinBefore/AfterMinutes 0–1440, *EventsPerSecond, PersistIntervalSeconds, "
                    + "MaxSnapshotsPerSession, MaxConnectionsPerUserInRoom, AvailabilityRecheckSeconds ≥ 1, "
                    + "MaxSnapshotKilobytes 64–16384, "
                    + "IceServers URL stun:/turn:, FallbackMeetingBaseUrl http(s)): "
                    + ex.Message,
                ex
            );
        }
    }

    /// <summary>
    /// <c>Classroom:Turn</c>: tắt khi không có <c>Urls</c> lẫn <c>SharedSecret</c>; có một trong hai mà thiếu/sai bên kia ⇒
    /// lỗi khởi động (không âm thầm tắt). Secret đặt bằng <c>Classroom__Turn__SharedSecret</c>.
    /// </summary>
    private static TurnSettings? CreateTurn(IConfigurationSection turn)
    {
        var urls = turn.GetSection("Urls")
            .GetChildren()
            .Select(u => u.Value)
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u!.Trim())
            .ToList();
        var secret = Blank(turn["SharedSecret"]);
        var staticUser = Blank(turn["Username"]);
        var staticCredential = Blank(turn["Credential"]);
        if (staticUser is not null || staticCredential is not null)
        {
            // Credential tĩnh của nhà cung cấp TURN thuê; loại trừ với SharedSecret để tránh cấu hình nhập nhằng.
            if (secret is not null)
            {
                throw new InvalidOperationException(
                    "Classroom:Turn: chỉ đặt SharedSecret HOẶC Username/Credential, không cả hai."
                );
            }

            return new TurnSettings(
                urls,
                staticUser ?? string.Empty,
                staticCredential ?? string.Empty,
                isStatic: true
            );
        }

        if (urls.Count == 0 && secret is null)
        {
            return null;
        }

        return new TurnSettings(
            urls,
            secret ?? string.Empty,
            turn.GetValue("TtlSeconds", TurnSettings.DefaultTtlSeconds)
        );
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
