using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Notifications;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Thông báo trong ứng dụng (GD4 — R5): mọi vai trò đã đăng nhập, chỉ thấy thông báo của mình (của người khác → 404, kiểm
/// ở handler). Realtime: <c>/hubs/notifications</c> đẩy <c>NotificationReceived</c> và <c>UnreadCountChanged</c>.
/// </summary>
public sealed class NotificationEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/notifications";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath).WithTags("Notifications").RequireAuthorization();

        group
            .MapGet(
                "",
                async (
                    bool? unreadOnly,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListNotificationsQuery(
                                unreadOnly ?? false,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListNotifications")
            .WithSummary(
                "Thông báo của tôi, mới nhất trước (unreadOnly=true: chỉ chưa đọc). data chứa id điều hướng (bookingId,"
                    + " sessionId, conversationId, withdrawalId, disputeId...)."
            )
            .Produces<PagedResult<NotificationDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapGet(
                "/unread-count",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetUnreadNotificationCountQuery(), ct)).ToHttpResult()
            )
            .WithName("GetUnreadNotificationCount")
            .WithSummary("Số thông báo chưa đọc của tôi.")
            .Produces<UnreadCountDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapPost(
                "/{id:guid}/read",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new MarkNotificationReadCommand(id), ct)).ToHttpResult()
            )
            .WithName("MarkNotificationRead")
            .WithSummary(
                "Đánh dấu một thông báo đã đọc (idempotent). Không phải của tôi → 404 notification.not_found."
            )
            .Produces<NotificationDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPost(
                "/read-all",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new MarkAllNotificationsReadCommand(), ct)).ToHttpResult()
            )
            .WithName("MarkAllNotificationsRead")
            .WithSummary("Đánh dấu mọi thông báo của tôi đã đọc; trả số chưa đọc còn lại (0).")
            .Produces<UnreadCountDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
