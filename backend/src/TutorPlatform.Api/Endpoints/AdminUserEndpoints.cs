using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Admin.Users.ListUsers;
using TutorPlatform.Application.Admin.Users.SetUserLock;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary><c>/api/admin/users</c>: quản trị người dùng (chỉ Admin).</summary>
public sealed class AdminUserEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/users")
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        group
            .MapGet(
                "",
                async (
                    int? page,
                    int? pageSize,
                    string? search,
                    string? role,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListUsersQuery(
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize,
                                search,
                                role
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminListUsers")
            .WithSummary(
                "Danh sách người dùng, mới nhất trước; tìm theo email/họ tên, lọc theo vai trò (pageSize tối đa 100)."
            )
            .Produces<PagedResult<UserSummaryDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group
            .MapPost(
                "/{id:guid}/lock",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new SetUserLockCommand(id, Lock: true), ct)).ToHttpResult()
            )
            .WithName("AdminLockUser")
            .WithSummary(
                "Khoá tài khoản vô thời hạn và thu hồi mọi refresh token (không khoá chính mình hay Admin khác)."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPost(
                "/{id:guid}/unlock",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new SetUserLockCommand(id, Lock: false), ct)).ToHttpResult()
            )
            .WithName("AdminUnlockUser")
            .WithSummary("Mở khoá tài khoản và xoá số lần đăng nhập sai.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
