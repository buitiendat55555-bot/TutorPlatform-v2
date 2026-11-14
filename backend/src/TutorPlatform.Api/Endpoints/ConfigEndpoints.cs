using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Config;

namespace TutorPlatform.Api.Endpoints;

/// <summary><c>/api/config</c>: hằng chính sách công khai cho client (giữ chỗ, huỷ, khiếu nại, vào lớp, múi giờ).</summary>
public sealed class ConfigEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
                "/api/config",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetPublicConfigQuery(), ct)).ToHttpResult()
            )
            .WithTags("Config")
            .AllowAnonymous()
            .WithName("GetPublicConfig")
            .WithSummary(
                "Hằng chính sách công khai (không có bí mật); client chỉ dùng để hiển thị."
            )
            .Produces<PublicConfigDto>();
    }
}
