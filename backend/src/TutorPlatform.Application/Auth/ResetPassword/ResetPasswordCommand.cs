using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Auth.ResetPassword;

/// <summary>
/// Đặt lại mật khẩu bằng <c>userId</c> + <c>token</c> (Base64Url) từ link trong email. Thành công thì: đổi mật khẩu,
/// đổi security stamp (token reset/xác nhận cũ hết hiệu lực), mở khoá tài khoản và thu hồi MỌI refresh token
/// (đăng xuất mọi thiết bị — người đặt lại có thể đang lấy lại tài khoản bị chiếm). Access token đã phát bị từ chối
/// ngay trên instance này (xoá đệm) và tối đa <c>Jwt:RevocationCacheSeconds</c> giây trên instance khác (ADR 0017).
/// </summary>
public sealed record ResetPasswordCommand(Guid UserId, string Token, string NewPassword)
    : ICommand<Result>;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage(Messages.UserIdRequired);
        RuleFor(x => x.Token).ValidEmailToken(Messages.ResetTokenRequired);
        RuleFor(x => x.NewPassword).StrongPassword();
    }
}

public sealed class ResetPasswordCommandHandler(
    IIdentityService identityService,
    ITokenService tokenService,
    IAccessTokenInvalidator accessTokens,
    IUnitOfWork unitOfWork
) : ICommandHandler<ResetPasswordCommand, Result>
{
    public async ValueTask<Result> Handle(
        ResetPasswordCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        // Đổi mật khẩu và thu hồi phiên trong cùng giao dịch: không có trạng thái "đã đổi mật khẩu nhưng phiên cũ
        // còn sống".
        var result = await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var reset = await identityService.ResetPasswordAsync(
                    command.UserId,
                    command.Token,
                    command.NewPassword,
                    ct
                );
                if (reset.IsSuccess)
                {
                    await tokenService.RevokeAllRefreshTokensAsync(command.UserId, ct);
                }

                return reset;
            },
            cancellationToken
        );

        // Sau commit (không phải trước): trước commit, request song song có thể đệm lại stamp cũ.
        if (result.IsSuccess)
        {
            accessTokens.Invalidate(command.UserId);
        }

        return result;
    }
}
