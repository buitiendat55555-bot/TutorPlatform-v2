using TutorPlatform.Application.Common.Realtime;

namespace TutorPlatform.Api.Hubs;

// Phương thức phía client của từng hub. Tên phải trùng RealtimeEventNames (có test kiểm); payload là DTO tuần tự hoá
// JSON — kiểu cụ thể được thắt lại khi cài nghiệp vụ ở các task sau.

/// <summary>Client của <see cref="ChatHub"/>.</summary>
public interface IChatHubClient
{
    /// <summary><see cref="RealtimeEventNames.MessageReceived"/>.</summary>
    Task MessageReceived(object payload);

    /// <summary><see cref="RealtimeEventNames.TypingChanged"/>.</summary>
    Task TypingChanged(object payload);

    /// <summary><see cref="RealtimeEventNames.ConversationRead"/>.</summary>
    Task ConversationRead(object payload);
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
