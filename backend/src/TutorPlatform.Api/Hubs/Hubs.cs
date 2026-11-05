using Microsoft.AspNetCore.Authorization;
using TutorPlatform.Application.Common.Realtime;

namespace TutorPlatform.Api.Hubs;

/// <summary>Chat 1-1 (<c>/hubs/chat</c>). Phương thức nghiệp vụ (<c>SendMessage</c>, <c>Typing</c>, <c>MarkRead</c>) ở task chat.</summary>
[Authorize]
public sealed class ChatHub(IPresenceTracker presence)
    : PresenceHub<IChatHubClient>(presence, RealtimeHub.Chat)
{
    public const string Path = RealtimeHubPaths.Chat;
}

/// <summary>Thông báo realtime (<c>/hubs/notifications</c>) — chỉ server đẩy <c>NotificationReceived</c> tới từng người dùng.</summary>
[Authorize]
public sealed class NotificationHub(IPresenceTracker presence)
    : PresenceHub<INotificationHubClient>(presence, RealtimeHub.Notifications)
{
    public const string Path = RealtimeHubPaths.Notifications;
}

/// <summary>Phòng học: bảng trắng + signaling WebRTC (<c>/hubs/classroom</c>). Phương thức nghiệp vụ ở task phòng học.</summary>
[Authorize]
public sealed class ClassroomHub(IPresenceTracker presence)
    : PresenceHub<IClassroomHubClient>(presence, RealtimeHub.Classroom)
{
    public const string Path = RealtimeHubPaths.Classroom;
}

/// <summary>Đường dẫn hub (đều dưới tiền tố JWT-query <c>/hubs</c>).</summary>
public static class RealtimeHubPaths
{
    public const string Chat = "/hubs/chat";
    public const string Notifications = "/hubs/notifications";
    public const string Classroom = "/hubs/classroom";
}
