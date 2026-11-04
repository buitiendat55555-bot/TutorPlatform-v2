using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Users.GetMe;

namespace TutorPlatform.Api.Endpoints;

/// <summary><c>/api/users</c>: thông tin người dùng.</summary>
public sealed class UserEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/users";
    public const string MeRoute = "/me";

    /// <summary>Tài nguyên tài khoản của chính người dùng — <c>Location</c> của 201 đăng ký trỏ về đây.</summary>
    public const string MePath = GroupPath + MeRoute;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath).WithTags("Users").RequireAuthorization();

        group
            .MapGet(
                MeRoute,
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetMeQuery(), ct)).ToHttpResult()
            )
            .WithName("GetMe")
            .WithSummary("Thông tin tài khoản đang đăng nhập.")
            .Produces<CurrentUserDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
