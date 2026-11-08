using Microsoft.AspNetCore.SignalR;
using TutorPlatform.Application.Common.Realtime;

namespace TutorPlatform.Api.Hubs;

/// <summary>
/// Gốc của các hub: ghi nhận kết nối vào <see cref="IPresenceTracker"/> theo hub. Định danh người dùng là
/// <see cref="HubCallerContext.UserIdentifier"/> (claim <c>sub</c>, xem <see cref="SubClaimUserIdProvider"/>). Mỗi người
/// tối đa <see cref="IPresenceTracker.MaxConnectionsPerUser"/> kết nối trên mỗi hub — vượt ⇒ server huỷ kết nối mới
/// (<see cref="HubCallerContext.Abort"/>). Hub chỉ là cổng vào — nghiệp vụ và kiểm quyền nằm ở handler.
/// </summary>
public abstract class PresenceHub<TClient>(IPresenceTracker presence, RealtimeHub hub)
    : Hub<TClient>
    where TClient : class
{
    /// <summary>Id người dùng của kết nối (đã xác thực nên luôn có).</summary>
    protected Guid CurrentUserId =>
        Guid.TryParse(Context.UserIdentifier, out var id)
            ? id
            : throw new HubException("Unauthorized");

    public override async Task OnConnectedAsync()
    {
        if (!presence.TryConnect(hub, CurrentUserId, Context.ConnectionId))
        {
            Context.Abort();
            return;
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Guid.TryParse(Context.UserIdentifier, out var userId))
        {
            presence.Disconnected(hub, userId, Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
