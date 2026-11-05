using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Disputes;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Khiếu nại buổi học (GD3 — P10): học viên chủ lịch mở khiếu nại trong cửa sổ khiếu nại (dừng giải ngân); admin xem
/// danh sách và chốt <c>release</c> (trả gia sư, trừ phí) hoặc <c>refund</c> (hoàn ví học viên). Quyền sở hữu kiểm ở
/// handler (lịch của người khác → 404).
/// </summary>
public sealed class DisputeEndpoints : IEndpointGroup
{
    public const string AdminGroupPath = "/api/admin/disputes";

    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGroup(BookingEndpoints.GroupPath)
            .WithTags("Disputes")
            .RequireAuthorization(Policies.Student)
            .MapPost(
                "/{id:guid}/sessions/{sessionId:guid}/dispute",
                async (
                    Guid id,
                    Guid sessionId,
                    OpenDisputeRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new OpenDisputeCommand(id, sessionId, request.Reason), ct)
                    ).ToHttpResult(dto => TypedResults.Created((string?)null, dto))
            )
            .RequireRateLimiting(RateLimiting.DisputeCreatePolicy)
            .WithName("OpenSessionDispute")
            .WithSummary(
                "Học viên khiếu nại buổi đã hoàn thành/vắng mặt trước khi hết cửa sổ khiếu nại (Payments:DisputeWindowHours)"
                    + " — buổi chuyển Disputed, dừng giải ngân. Lý do bắt buộc ≤ 2000 ký tự (400). Buổi không chờ giải "
                    + "ngân/hết cửa sổ → 409 dispute.window_closed; đã có khiếu nại → 409 dispute.already_exists; rate limit theo người dùng (429)."
            )
            .Produces<DisputeDto>(StatusCodes.Status201Created)
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        var admin = app.MapGroup(AdminGroupPath)
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        admin
            .MapGet(
                "",
                async (
                    DisputeStatus? status,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListDisputesQuery(
                                status,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminListDisputes")
            .WithSummary(
                "Danh sách khiếu nại, mới nhất trước, lọc theo trạng thái (Open | Released | Refunded); kèm buổi, hai bên,"
                    + " số tiền."
            )
            .Produces<PagedResult<DisputeDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        admin
            .MapPost(
                "/{id:guid}/resolve",
                async (
                    Guid id,
                    ResolveDisputeRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ResolveDisputeCommand(id, request.Action, request.Note),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminResolveDispute")
            .WithSummary(
                "Chốt khiếu nại đang mở: action = release (giải ngân cho gia sư, trừ phí nền tảng) | refund (hoàn Escrow → "
                    + "ví học viên); ghi chú bắt buộc. Đã xử lý → 409 dispute.already_resolved."
            )
            .Produces<DisputeDto>()
            .ProducesActionErrors();
    }
}
