using Microsoft.Extensions.Configuration;
using TutorPlatform.Application.Common.Realtime;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>Dựng dịch vụ realtime từ mục <c>Realtime:*</c> (<c>MaxConnectionsPerUserPerHub</c>, mặc định 5, ≥ 1).</summary>
internal static class RealtimeSettingsFactory
{
    public const string MaxConnectionsPerUserPerHubKey = "Realtime:MaxConnectionsPerUserPerHub";

    public static IPresenceTracker CreatePresenceTracker(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var max = configuration.GetValue(
            MaxConnectionsPerUserPerHubKey,
            InMemoryPresenceTracker.DefaultMaxConnectionsPerUser
        );
        if (max < 1)
        {
            throw new InvalidOperationException(
                $"Cấu hình {MaxConnectionsPerUserPerHubKey} phải ≥ 1."
            );
        }

        return new InMemoryPresenceTracker(max);
    }
}
