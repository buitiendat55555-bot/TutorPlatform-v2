namespace TutorPlatform.Application.Common.Realtime;

/// <summary>
/// Trạng thái online theo hub (R7): đếm kết nối SignalR đang mở của mỗi người dùng. Bản cài trong bộ nhớ đủ cho một
/// instance; nhiều instance cần backplane (backlog). Hub gọi <see cref="TryConnect"/>/<see cref="Disconnected"/>.
/// </summary>
public interface IPresenceTracker
{
    /// <summary>Số kết nối tối đa của một người dùng trên MỖI hub (chặn mở hàng loạt kết nối để nhân hạn mức).</summary>
    int MaxConnectionsPerUser { get; }

    /// <summary>Ghi nhận kết nối (không kiểm trần); trả <c>true</c> khi đây là kết nối đầu tiên của người dùng trên hub đó.</summary>
    bool Connected(RealtimeHub hub, Guid userId, string connectionId);

    /// <summary>
    /// Ghi nhận kết nối nếu người dùng chưa có đủ <see cref="MaxConnectionsPerUser"/> kết nối trên hub đó (kiểm và thêm
    /// trong cùng một khoá); <c>false</c> ⇒ hub phải huỷ kết nối.
    /// </summary>
    bool TryConnect(RealtimeHub hub, Guid userId, string connectionId);

    /// <summary>Gỡ kết nối; trả <c>true</c> khi người dùng không còn kết nối nào trên hub đó.</summary>
    bool Disconnected(RealtimeHub hub, Guid userId, string connectionId);

    bool IsConnected(RealtimeHub hub, Guid userId);

    int ConnectionCount(RealtimeHub hub, Guid userId);
}
