namespace TutorPlatform.Application.Common.Realtime;

/// <summary>Hub SignalR đích của một sự kiện (mỗi hub là một endpoint <c>/hubs/...</c> riêng).</summary>
public enum RealtimeHub
{
    Chat = 0,
    Notifications = 1,
    Classroom = 2,
}

/// <summary>Sự kiện server → client: hub đích + tên phương thức phía client.</summary>
public sealed record RealtimeEvent(RealtimeHub Hub, string Name);

/// <summary>
/// Tên phương thức phía client (hợp đồng với web/mobile — đổi tên là phá client). Interface client có kiểu của hub
/// (<c>IChatHubClient</c>...) phải có phương thức trùng tên (có test kiểm).
/// </summary>
public static class RealtimeEventNames
{
    // Chat (/hubs/chat)
    public const string MessageReceived = nameof(MessageReceived);
    public const string TypingChanged = nameof(TypingChanged);
    public const string ConversationRead = nameof(ConversationRead);

    // Thông báo (/hubs/notifications)
    public const string NotificationReceived = nameof(NotificationReceived);
    public const string UnreadCountChanged = nameof(UnreadCountChanged);

    // Phòng học (/hubs/classroom)
    public const string PeerJoined = nameof(PeerJoined);
    public const string PeerLeft = nameof(PeerLeft);
    public const string StrokeDrawn = nameof(StrokeDrawn);
    public const string StrokeUndone = nameof(StrokeUndone);
    public const string BoardCleared = nameof(BoardCleared);
    public const string SignalReceived = nameof(SignalReceived);
}

/// <summary>Các sự kiện dùng với <see cref="IRealtimePublisher"/>.</summary>
public static class RealtimeEvents
{
    public static readonly RealtimeEvent MessageReceived = new(
        RealtimeHub.Chat,
        RealtimeEventNames.MessageReceived
    );

    public static readonly RealtimeEvent TypingChanged = new(
        RealtimeHub.Chat,
        RealtimeEventNames.TypingChanged
    );

    public static readonly RealtimeEvent ConversationRead = new(
        RealtimeHub.Chat,
        RealtimeEventNames.ConversationRead
    );

    public static readonly RealtimeEvent NotificationReceived = new(
        RealtimeHub.Notifications,
        RealtimeEventNames.NotificationReceived
    );

    public static readonly RealtimeEvent UnreadCountChanged = new(
        RealtimeHub.Notifications,
        RealtimeEventNames.UnreadCountChanged
    );

    public static readonly RealtimeEvent PeerJoined = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.PeerJoined
    );

    public static readonly RealtimeEvent PeerLeft = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.PeerLeft
    );

    public static readonly RealtimeEvent StrokeDrawn = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.StrokeDrawn
    );

    public static readonly RealtimeEvent StrokeUndone = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.StrokeUndone
    );

    public static readonly RealtimeEvent BoardCleared = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.BoardCleared
    );

    public static readonly RealtimeEvent SignalReceived = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.SignalReceived
    );
}

/// <summary>Tên group SignalR dùng chung (join group chỉ sau khi handler đã kiểm quyền).</summary>
public static class RealtimeGroups
{
    public static string Conversation(Guid conversationId) => $"conversation:{conversationId:N}";

    public static string ClassroomSession(Guid sessionId) => $"classroom:{sessionId:N}";
}
