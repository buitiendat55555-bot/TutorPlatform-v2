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
                )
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

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
