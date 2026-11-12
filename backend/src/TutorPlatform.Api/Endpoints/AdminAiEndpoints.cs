using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Admin.Ai;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary><c>/api/admin/ai</c>: giám sát trợ giảng AI (chỉ Admin, chỉ số liệu tổng hợp — không có nội dung hội thoại).</summary>
public sealed class AdminAiEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/ai")
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        group
            .MapGet(
                "/overview",
                async (int? days, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new GetAiAdminOverviewQuery(
                                days ?? GetAiAdminOverviewQuery.DefaultDays
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminAiOverview")
            .WithSummary(
                "Tổng quan trợ giảng AI: trạng thái máy chạy mô hình, lượt trả lời theo ngày (giờ Việt Nam), TTFT p50/p95,"
                    + " số Moderated/Failed/Cancelled/TimedOut, tài liệu theo trạng thái. ?days=1..30 (mặc định 7). Không trả nội dung."
            )
            .Produces<AiAdminOverviewDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
