using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Gamification;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Gamification (XP + huy hiệu): mọi vai trò đã đăng nhập, chỉ đọc dữ liệu của chính mình (không có tham số id người
/// dùng nên không lộ dữ liệu người khác). XP/huy hiệu được cộng ở use case hoàn thành buổi học và đánh giá.
/// </summary>
public sealed class GamificationEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/gamification";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath).WithTags("Gamification").RequireAuthorization();

        group
            .MapGet(
                "/me",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetMyGamificationQuery(), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("GetMyGamification")
            .WithSummary(
                "Điểm kinh nghiệm, cấp độ (floor(sqrt(totalXp/100))+1; xpIntoLevel/xpForNextLevel là tiến độ trong cấp hiện tại),"
                    + " danh sách huy hiệu theo vai trò (cả chưa đạt, earned=false) và 10 lần cộng điểm gần nhất của tôi."
            )
            .Produces<GamificationSummaryDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}
