using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.Application.Users.GetMe;

namespace TutorPlatform.Api.Endpoints;

/// <summary><c>/api/users</c>: thông tin người dùng.</summary>
public sealed class UserEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/users";
    public const string MeRoute = "/me";

    /// <summary>Tài nguyên tài khoản của chính người dùng — <c>Location</c> của 201 đăng ký trỏ về đây.</summary>
    public const string MePath = GroupPath + MeRoute;
    public const string AvatarMeRoute = MeRoute + "/avatar";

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

        group
            .MapPut(
                AvatarMeRoute,
                async (IFormFile? file, ISender sender, CancellationToken ct) =>
                {
                    await using var content = file?.OpenReadStream();
                    return (
                        await sender.Send(new UploadMyAvatarCommand(content, file?.Length ?? 0), ct)
                    ).ToHttpResult();
                }
            )
            // Xác thực bằng Bearer header, không cookie ⇒ không có CSRF; tắt antiforgery mặc định của form binding.
            .DisableAntiforgery()
            .WithMaxRequestBodySize(RequestBodyLimit.AvatarUploadMaxBodyBytes)
            .WithName("UploadMyAvatar")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary(
                "Tải/đổi ảnh đại diện của tôi (multipart: file). Chỉ PNG/JPEG/WebP (kiểm magic bytes), ≤ 2 MB."
            )
            .Produces<AvatarDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

        group
            .MapDelete(
                AvatarMeRoute,
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new DeleteMyAvatarCommand(), ct)).ToHttpResult()
            )
            .WithName("DeleteMyAvatar")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary("Gỡ ảnh đại diện của tôi (idempotent).")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapGet(
                "/{id:guid}/avatar",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetAvatarQuery(id), ct)).ToFileResult()
            )
            .WithName("GetUserAvatar")
            .WithSummary(
                "Ảnh đại diện của một tài khoản (cần đăng nhập). Ảnh gia sư công khai ở GET /api/tutors/{id}/avatar."
            )
            .Produces(
                StatusCodes.Status200OK,
                contentType: "image/png",
                additionalContentTypes: ["image/jpeg", "image/webp"]
            )
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
