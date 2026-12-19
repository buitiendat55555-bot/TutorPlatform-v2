using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Focus;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Chế độ tập trung (Pomodoro 25 phút + cây): chỉ học viên, chỉ phiên của chính mình (phiên của người khác trả 404).
/// Máy chủ giữ giờ bắt đầu nên XP chỉ cộng khi đã đủ 25 phút theo đồng hồ máy chủ.
/// </summary>
public sealed class FocusEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/focus";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath)
            .WithTags("Focus")
            .RequireAuthorization(Policies.Student)
            .RequireRateLimiting(RateLimiting.WritePolicy);

        group
            .MapGet(
                "/me",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetMyFocusQuery(), ct)).ToHttpResult()
            )
            .WithName("GetMyFocus")
            .WithSummary(
                "Số phiên xong hôm nay (giờ VN) và số phiên còn được cộng XP, tổng phiên/phút/XP, phiên đang chạy, 12 cây gần nhất."
            )
            .Produces<FocusSummaryDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/sessions",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new StartFocusSessionCommand(), ct)).ToHttpResult()
            )
            .WithName("StartFocusSession")
            .WithSummary("Bắt đầu phiên 25 phút; phiên đang chạy trước đó (nếu có) bị tính là héo.")
            .Produces<FocusSessionDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group
            .MapPost(
                "/sessions/{id:guid}/complete",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new CompleteFocusSessionCommand(id), ct)).ToHttpResult()
            )
            .WithName("CompleteFocusSession")
            .WithSummary(
                "Xác nhận đủ 25 phút: cộng 15 XP (tối đa 4 phiên/ngày). 409 focus.too_early nếu chưa đủ giờ, focus.expired nếu quá hạn."
            )
            .Produces<FocusCompletionDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group
            .MapPost(
                "/sessions/{id:guid}/wilt",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new WiltFocusSessionCommand(id), ct)).ToHttpResult()
            )
            .WithName("WiltFocusSession")
            .WithSummary("Cây héo: người dùng rời app hoặc bỏ cuộc. Gọi lại thì bỏ qua.")
            .Produces<FocusSessionDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
