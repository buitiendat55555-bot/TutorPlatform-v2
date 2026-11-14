using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Users.Avatar;

namespace TutorPlatform.Application.Users.GetMe;

/// <summary>Thông tin người dùng hiện tại — id lấy từ claim <c>sub</c>, không nhận id từ client.</summary>
public sealed record GetMeQuery : IQuery<Result<CurrentUserDto>>;

public sealed record CurrentUserDto(
    Guid Id,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    bool EmailConfirmed,
    DateTimeOffset CreatedAt,
    string? AvatarUrl = null
);

public sealed class GetMeQueryHandler(
    IIdentityService identityService,
    ICurrentUser currentUser,
    IUserAvatars avatars
) : IQueryHandler<GetMeQuery, Result<CurrentUserDto>>
{
    public async ValueTask<Result<CurrentUserDto>> Handle(
        GetMeQuery query,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        // Token hợp lệ nhưng tài khoản đã bị xoá → coi như chưa đăng nhập.
        var user = await identityService.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return AuthErrors.Unauthenticated;
        }

        return new CurrentUserDto(
            user.Id,
            user.Email,
            user.FullName,
            user.Roles,
            user.EmailConfirmed,
            user.CreatedAt,
            AvatarUrls.ForUser(user.Id, await avatars.GetKeyAsync(user.Id, cancellationToken))
        );
    }
}
