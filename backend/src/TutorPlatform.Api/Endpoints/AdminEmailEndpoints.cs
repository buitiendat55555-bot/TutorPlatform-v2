using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Admin.Email;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary><c>/api/admin/email</c>: kiểm tra cấu hình email (chỉ Admin).</summary>
public sealed class AdminEmailEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/email")
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        group
            .MapPost(
                "/test",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new SendTestEmailCommand(), ct)).ToHttpResult()
            )
            .WithName("SendTestEmail")
            .RequireRateLimiting(RateLimiting.EmailTestPolicy)
            .WithSummary(
                "Gửi email thử tới chính địa chỉ của admin đang đăng nhập (xếp hàng đợi; lỗi SMTP xem log). Giới hạn 3 lần/10 phút."
            )
            .Produces<TestEmailDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }
}
