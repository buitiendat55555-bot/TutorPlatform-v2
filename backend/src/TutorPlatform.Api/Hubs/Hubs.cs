using Microsoft.AspNetCore.Authorization;
using TutorPlatform.Application.Common.Realtime;

namespace TutorPlatform.Api.Hubs;

/// <summary>Thông báo realtime (<c>/hubs/notifications</c>) — chỉ server đẩy <c>NotificationReceived</c>/<c>UnreadCountChanged</c> tới từng người dùng (không có phương thức client gọi lên).</summary>
[Authorize]
public sealed class NotificationHub(IPresenceTracker presence)
    : PresenceHub<INotificationHubClient>(presence, RealtimeHub.Notifications)
{
    public const string Path = RealtimeHubPaths.Notifications;
}

/// <summary>Đường dẫn hub (đều dưới tiền tố JWT-query <c>/hubs</c>).</summary>
public static class RealtimeHubPaths
{
    public const string Chat = "/hubs/chat";
    public const string Notifications = "/hubs/notifications";
    public const string Classroom = "/hubs/classroom";
    public const string QuizBattle = "/hubs/quiz-battle";
    public const string ClassroomGuest = "/hubs/classroom-guest";
}
