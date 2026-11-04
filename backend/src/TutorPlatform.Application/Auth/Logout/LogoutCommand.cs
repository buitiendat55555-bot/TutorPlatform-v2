using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth.Logout;

/// <summary>
/// Đăng xuất: thu hồi phiên (chuỗi refresh token) chứa token gửi lên nếu nó thuộc người dùng hiện tại — kể cả khi
/// gửi token cũ đã xoay. Token của người khác bị bỏ qua
/// (vẫn trả thành công, không thu hồi) để không thành công cụ huỷ phiên của người khác (IDOR).
/// </summary>
public sealed record LogoutCommand(string RefreshToken) : ICommand<Result>;

public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken).ValidRefreshToken();
    }
}

public sealed class LogoutCommandHandler(ITokenService tokenService, ICurrentUser currentUser)
    : ICommandHandler<LogoutCommand, Result>
{
    public async ValueTask<Result> Handle(
        LogoutCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        await tokenService.RevokeRefreshTokenAsync(command.RefreshToken, userId, cancellationToken);
        return Result.Success();
    }
}
