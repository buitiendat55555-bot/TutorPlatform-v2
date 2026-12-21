using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.JsonWebTokens;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.QuizBattle;
using TutorPlatform.Infrastructure.Authorization;
using TutorPlatform.Infrastructure.Realtime;

namespace TutorPlatform.Api.Hubs;

/// <summary>Đăng ký và map SignalR (R6).</summary>
public static class RealtimeServiceCollectionExtensions
{
    /// <summary>Kích thước tối đa một message client gửi lên hub (64 KB) — chặn DoS bằng payload lớn.</summary>
    public const long MaximumReceiveMessageSize = 64 * 1024;

    public static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(15);

    /// <summary>Gấp đôi keep-alive của client (mặc định 15 s) theo khuyến nghị.</summary>
    public static readonly TimeSpan ClientTimeoutInterval = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddRealtime(this IServiceCollection services)
    {
        services
            .AddSignalR(options =>
            {
                options.MaximumReceiveMessageSize = MaximumReceiveMessageSize;
                options.KeepAliveInterval = KeepAliveInterval;
                options.ClientTimeoutInterval = ClientTimeoutInterval;
                options.HandshakeTimeout = TimeSpan.FromSeconds(15);
                // Không lộ chi tiết exception cho client; lỗi nghiệp vụ trả HubException có thông điệp chủ đích.
                options.EnableDetailedErrors = false;
            })
            .AddJsonProtocol(options =>
                options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter())
            );

        services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();
        services.AddSingleton<IRealtimeTransport, SignalRRealtimeTransport>();
        services.AddSingleton<GuestBroadcaster>();
        services.AddSingleton<IQuizBattleBroadcaster, SignalRQuizBattleBroadcaster>();
        return services;
    }

    public static IEndpointRouteBuilder MapRealtimeHubs(this IEndpointRouteBuilder endpoints)
    {
        // Chat chỉ cho học viên/gia sư — cùng policy với REST /api/conversations.
        endpoints
            .MapHub<ChatHub>(ChatHub.Path, ConfigureConnection)
            .RequireAuthorization(Policies.ChatUser);
        endpoints
            .MapHub<NotificationHub>(NotificationHub.Path, ConfigureConnection)
            .RequireAuthorization();
        endpoints
            .MapHub<ClassroomHub>(ClassroomHub.Path, ConfigureConnection)
            .RequireAuthorization();
        // Quiz Battle chỉ cho học viên — cùng policy với REST /api/quiz-battle.
        endpoints
            .MapHub<QuizBattleHub>(QuizBattleHub.Path, ConfigureConnection)
            .RequireAuthorization(Policies.Student);
        // Khách vào lớp bằng mã QR (Đợt 16): không JWT, hub tự kiểm token khách ở mọi lời gọi.
        endpoints
            .MapHub<GuestClassroomHub>(GuestClassroomHub.Path, ConfigureGuestConnection)
            .AllowAnonymous();
        return endpoints;
    }

    private static void ConfigureGuestConnection(HttpConnectionDispatcherOptions options)
    {
        options.ApplicationMaxBufferSize = MaximumReceiveMessageSize;
        options.TransportMaxBufferSize = MaximumReceiveMessageSize;
    }

    private static void ConfigureConnection(HttpConnectionDispatcherOptions options)
    {
        // Đóng kết nối khi access token (15 phút) hết hạn — client tự kết nối lại bằng token mới.
        options.CloseOnAuthenticationExpiration = true;
        options.ApplicationMaxBufferSize = MaximumReceiveMessageSize;
        options.TransportMaxBufferSize = MaximumReceiveMessageSize;
    }
}

/// <summary>Định danh người dùng SignalR = claim <c>sub</c> của JWT (inbound claim không bị đổi tên).</summary>
public sealed class SubClaimUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        return connection.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
    }
}

/// <summary>Gửi thật qua <see cref="IHubContext{THub}"/> của từng hub (dùng bởi hàng đợi sau commit).</summary>
public sealed class SignalRRealtimeTransport(
    IHubContext<ChatHub> chat,
    IHubContext<NotificationHub> notifications,
    IHubContext<ClassroomHub> classroom,
    IHubContext<QuizBattleHub> quizBattle,
    IHubContext<GuestClassroomHub> classroomGuest
) : IRealtimeTransport
{
    public Task SendToUsersAsync(
        RealtimeHub hub,
        IReadOnlyList<string> userIds,
        string method,
        object payload,
        CancellationToken cancellationToken
    ) => Clients(hub).Users(userIds).SendAsync(method, payload, cancellationToken);

    public Task SendToGroupAsync(
        RealtimeHub hub,
        string group,
        string method,
        object payload,
        CancellationToken cancellationToken
    ) => Clients(hub).Group(group).SendAsync(method, payload, cancellationToken);

    private IHubClients Clients(RealtimeHub hub) =>
        hub switch
        {
            RealtimeHub.Chat => chat.Clients,
            RealtimeHub.Notifications => notifications.Clients,
            RealtimeHub.Classroom => classroom.Clients,
            RealtimeHub.QuizBattle => quizBattle.Clients,
            RealtimeHub.ClassroomGuest => classroomGuest.Clients,
            _ => throw new ArgumentOutOfRangeException(nameof(hub), hub, null),
        };
}
