using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Users.GetMe;

namespace TutorPlatform.Api.Endpoints;

/// <summary><c>/api/users</c>: thông tin người dùng.</summary>
public sealed class UserEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").WithTags("Users").RequireAuthorization();

        group
            .MapGet(
                "/me",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetMeQuery(), ct)).ToHttpResult()
            )
            .WithName("GetMe")
            .WithSummary("Thông tin tài khoản đang đăng nhập.")
            .Produces<CurrentUserDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
