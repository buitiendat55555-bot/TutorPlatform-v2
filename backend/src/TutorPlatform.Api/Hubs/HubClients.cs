using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Common.Realtime;

namespace TutorPlatform.Api.Hubs;

// Phương thức phía client của từng hub. Tên phải trùng RealtimeEventNames (có test kiểm); payload là DTO tuần tự hoá
// JSON — chat đã thắt kiểu DTO; thông báo/phòng học thắt ở các task sau.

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
    Task NotificationReceived(object payload);
}

/// <summary>Client của <see cref="ClassroomHub"/>.</summary>
public interface IClassroomHubClient
{
    Task PeerJoined(object payload);

    Task PeerLeft(object payload);

    Task StrokeDrawn(object payload);

    Task StrokeUndone(object payload);

    Task BoardCleared(object payload);

    Task SignalReceived(object payload);
}
