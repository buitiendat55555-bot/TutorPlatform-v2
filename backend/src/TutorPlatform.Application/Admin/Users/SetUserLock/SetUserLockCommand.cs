using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Admin.Users.SetUserLock;

/// <summary>
/// Admin khoá (<paramref name="Lock"/> = true) hoặc mở khoá một tài khoản. Khoá là vô thời hạn tới khi mở, đổi
/// security stamp và thu hồi MỌI refresh token (đăng xuất mọi thiết bị); access token đã phát vẫn dùng được tới khi
/// hết hạn (tối đa 15 phút) vì JWT không trạng thái. Mở khoá xoá hạn khoá và số lần đăng nhập sai.
/// </summary>
public sealed record SetUserLockCommand(Guid UserId, bool Lock) : ICommand<Result>;

public sealed class SetUserLockCommandValidator : AbstractValidator<SetUserLockCommand>
{
    public SetUserLockCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage(Messages.UserIdRequired);
    }
}

public sealed class SetUserLockCommandHandler(
    IIdentityService identityService,
    ITokenService tokenService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork
) : ICommandHandler<SetUserLockCommand, Result>
{
    public async ValueTask<Result> Handle(
        SetUserLockCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } adminId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (command.Lock && command.UserId == adminId)
        {
            return AdminErrors.CannotLockSelf;
        }

        var user = await identityService.FindByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            return AdminErrors.UserNotFound;
        }

        if (!command.Lock)
        {
            await identityService.UnlockAsync(user.Id, cancellationToken);
            return Result.Success();
        }

        if (user.Roles.Contains(Roles.Admin))
        {
            return AdminErrors.CannotLockAdmin;
        }

        // Khoá và thu hồi phiên trong cùng giao dịch: không có trạng thái "đã khoá nhưng refresh token còn sống".
        return await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await identityService.LockUntilUnlockedAsync(user.Id, ct);
                await tokenService.RevokeAllRefreshTokensAsync(user.Id, ct);
                return Result.Success();
            },
            cancellationToken
        );
    }
}
