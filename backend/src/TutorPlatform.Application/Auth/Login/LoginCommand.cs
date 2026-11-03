using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<Result<AuthResponse>>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        // Chỉ kiểm tra có nhập; không áp chính sách mật khẩu khi đăng nhập (tránh lộ chính sách/tài khoản cũ).
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email là bắt buộc.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Mật khẩu là bắt buộc.");
    }
}

public sealed class LoginCommandHandler(
    IIdentityService identityService,
    ITokenService tokenService
) : ICommandHandler<LoginCommand, Result<AuthResponse>>
{
    public async ValueTask<Result<AuthResponse>> Handle(
        LoginCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        var check = await identityService.CheckPasswordAsync(
            command.Email.Trim(),
            command.Password,
            cancellationToken
        );

        switch (check.Status)
        {
            case PasswordCheckStatus.LockedOut:
                return AuthErrors.LockedOut;
            case PasswordCheckStatus.InvalidCredentials:
                return AuthErrors.InvalidCredentials;
            case PasswordCheckStatus.Success:
            default:
                break;
        }

        var user = check.User!;

        // Chỉ báo "chưa xác nhận" khi mật khẩu đã đúng → không lộ thêm thông tin cho người không có mật khẩu.
        if (!user.EmailConfirmed)
        {
            return AuthErrors.EmailNotConfirmed;
        }

        var accessToken = tokenService.CreateAccessToken(user);
        var refreshToken = await tokenService.IssueRefreshTokenAsync(user.Id, cancellationToken);
        return AuthResponse.Create(accessToken, refreshToken, user);
    }
}
