namespace TutorPlatform.Application.Common.Realtime;

/// <summary>
/// Trạng thái online theo hub (R7): đếm kết nối SignalR đang mở của mỗi người dùng. Bản cài trong bộ nhớ đủ cho một
/// instance; nhiều instance cần backplane (backlog). Hub gọi <see cref="Connected"/>/<see cref="Disconnected"/>.
/// </summary>
public interface IPresenceTracker
{
    /// <summary>Ghi nhận kết nối; trả <c>true</c> khi đây là kết nối đầu tiên của người dùng trên hub đó.</summary>
    bool Connected(RealtimeHub hub, Guid userId, string connectionId);

    /// <summary>Gỡ kết nối; trả <c>true</c> khi người dùng không còn kết nối nào trên hub đó.</summary>
    bool Disconnected(RealtimeHub hub, Guid userId, string connectionId);

    bool IsConnected(RealtimeHub hub, Guid userId);

    int ConnectionCount(RealtimeHub hub, Guid userId);
}
