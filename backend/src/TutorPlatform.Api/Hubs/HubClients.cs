using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Notifications;

namespace TutorPlatform.Api.Hubs;

// Phương thức phía client của từng hub. Tên phải trùng RealtimeEventNames (có test kiểm); payload là DTO tuần tự hoá
// JSON — chat đã thắt kiểu DTO; thông báo, phòng học cũng vậy.

/// <summary>Client của <see cref="ChatHub"/>.</summary>
public interface IChatHubClient
{
    /// <summary><see cref="RealtimeEventNames.MessageReceived"/>.</summary>
    Task MessageReceived(MessageDto message);

    /// <summary><see cref="RealtimeEventNames.TypingChanged"/>.</summary>
    Task TypingChanged(TypingChangedDto typing);

    /// <summary><see cref="RealtimeEventNames.ConversationRead"/>.</summary>
    Task ConversationRead(ConversationReadDto read);
}

/// <summary>Client của <see cref="NotificationHub"/>.</summary>
public interface INotificationHubClient
{
    /// <summary><see cref="RealtimeEventNames.NotificationReceived"/>.</summary>
    Task NotificationReceived(NotificationDto notification);

    /// <summary><see cref="RealtimeEventNames.UnreadCountChanged"/>: số thông báo chưa đọc sau khi có thông báo mới/đánh dấu đã đọc.</summary>
    Task UnreadCountChanged(int count);
}

/// <summary>Client của <see cref="ClassroomHub"/>.</summary>
public interface IClassroomHubClient
{
    /// <summary><see cref="RealtimeEventNames.PeerJoined"/>: người kia vào phòng (kết nối đầu tiên của họ).</summary>
    Task PeerJoined(PeerJoinedDto peer);

    /// <summary><see cref="RealtimeEventNames.PeerLeft"/>: người kia rời phòng (không còn kết nối nào trong phòng).</summary>
    Task PeerLeft(PeerLeftDto peer);

    /// <summary><see cref="RealtimeEventNames.StrokeDrawn"/>: nét mới (không gửi lại kết nối đã vẽ).</summary>
    Task StrokeDrawn(StrokeDrawnDto stroke);

    /// <summary><see cref="RealtimeEventNames.StrokeUndone"/>.</summary>
    Task StrokeUndone(StrokeUndoneDto undo);

    /// <summary><see cref="RealtimeEventNames.BoardCleared"/>.</summary>
    Task BoardCleared(BoardClearedDto cleared);

    /// <summary><see cref="RealtimeEventNames.SignalReceived"/>: tín hiệu WebRTC từ đối phương.</summary>
    Task SignalReceived(SignalReceivedDto signal);
}
