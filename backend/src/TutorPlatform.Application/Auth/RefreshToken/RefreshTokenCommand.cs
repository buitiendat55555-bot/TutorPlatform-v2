using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth.RefreshToken;

/// <summary>Đổi refresh token lấy cặp token mới (xoay vòng: token cũ bị thu hồi).</summary>
public sealed record RefreshTokenCommand(string RefreshToken) : ICommand<Result<AuthResponse>>;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().WithMessage("Thiếu refresh token.");
    }
}

public sealed class RefreshTokenCommandHandler(
    ITokenService tokenService,
    IIdentityService identityService
) : ICommandHandler<RefreshTokenCommand, Result<AuthResponse>>
{
    public async ValueTask<Result<AuthResponse>> Handle(
        RefreshTokenCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        var rotated = await tokenService.RotateRefreshTokenAsync(
            command.RefreshToken,
            cancellationToken
        );
        if (rotated.IsFailure)
        {
            return rotated.Error;
        }

        var user = await identityService.FindByIdAsync(rotated.Value.UserId, cancellationToken);
        if (user is null || user.IsLockedByAdmin || !user.EmailConfirmed)
        {
            // Tài khoản không còn dùng được: huỷ cả chuỗi, không trả token mới. Khoá tạm do nhập sai mật khẩu không
            // tính — nếu không, người khác chỉ cần đoán sai 5 lần là cắt được phiên của chủ tài khoản.
            await tokenService.RevokeFamilyAsync(rotated.Value.FamilyId, cancellationToken);
            return AuthErrors.InvalidRefreshToken;
        }

        var accessToken = tokenService.CreateAccessToken(user);
        return AuthResponse.Create(accessToken, rotated.Value.Token, user);
    }
}
