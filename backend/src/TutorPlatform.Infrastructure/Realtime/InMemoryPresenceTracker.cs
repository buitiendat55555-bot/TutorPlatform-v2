using TutorPlatform.Application.Common.Realtime;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary><see cref="IPresenceTracker"/> trong bộ nhớ (singleton) — đủ cho một instance (R7).</summary>
public sealed class InMemoryPresenceTracker : IPresenceTracker
{
    public const int DefaultMaxConnectionsPerUser = 5;

    private readonly Lock _lock = new();
    private readonly Dictionary<(RealtimeHub Hub, Guid UserId), HashSet<string>> _connections = [];

    public InMemoryPresenceTracker(int maxConnectionsPerUser = DefaultMaxConnectionsPerUser)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConnectionsPerUser, 1);
        MaxConnectionsPerUser = maxConnectionsPerUser;
    }

    public int MaxConnectionsPerUser { get; }

    public bool Connected(RealtimeHub hub, Guid userId, string connectionId)
    {
        ArgumentException.ThrowIfNullOrEmpty(connectionId);
        lock (_lock)
        {
            var set = SetOf(hub, userId);
            set.Add(connectionId);
            return set.Count == 1;
        }
    }

    public bool TryConnect(RealtimeHub hub, Guid userId, string connectionId)
    {
        ArgumentException.ThrowIfNullOrEmpty(connectionId);
        lock (_lock)
        {
            var set = SetOf(hub, userId);
            if (!set.Contains(connectionId) && set.Count >= MaxConnectionsPerUser)
            {
                if (set.Count == 0)
                {
                    _connections.Remove((hub, userId));
                }

                return false;
            }

            set.Add(connectionId);
            return true;
        }
    }

    public bool Disconnected(RealtimeHub hub, Guid userId, string connectionId)
    {
        ArgumentException.ThrowIfNullOrEmpty(connectionId);
        lock (_lock)
        {
            if (!_connections.TryGetValue((hub, userId), out var set))
            {
                return false;
            }

            set.Remove(connectionId);
            if (set.Count > 0)
            {
                return false;
            }

            _connections.Remove((hub, userId));
            return true;
        }
    }

    public bool IsConnected(RealtimeHub hub, Guid userId) => ConnectionCount(hub, userId) > 0;

    public int ConnectionCount(RealtimeHub hub, Guid userId)
    {
        lock (_lock)
        {
            return _connections.TryGetValue((hub, userId), out var set) ? set.Count : 0;
        }
    }

    private HashSet<string> SetOf(RealtimeHub hub, Guid userId)
    {
        if (!_connections.TryGetValue((hub, userId), out var set))
        {
            set = new HashSet<string>(StringComparer.Ordinal);
            _connections[(hub, userId)] = set;
        }

        return set;
    }
}
