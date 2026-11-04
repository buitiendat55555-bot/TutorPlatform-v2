using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Auth.ConfirmEmail;

/// <summary>
/// Xác nhận email bằng <c>userId</c> + <c>token</c> (Base64Url) lấy từ link trong email, KÈM mật khẩu đã đặt lúc đăng
/// ký. Bắt mật khẩu để chống chiếm tài khoản đăng ký trước (pre-account takeover): kẻ xấu đăng ký bằng email của
/// nạn nhân với mật khẩu của họ; nếu chỉ cần bấm link, nạn nhân sẽ vô tình "kích hoạt" mật khẩu của kẻ xấu. Nạn nhân
/// không biết mật khẩu đó → dùng "Quên mật khẩu" để đặt mật khẩu của chính mình (đặt lại cũng xác nhận email).
/// </summary>
public sealed record ConfirmEmailCommand(Guid UserId, string Token, string Password)
    : ICommand<Result>;

public sealed class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage(Messages.UserIdRequired);
        RuleFor(x => x.Token).ValidEmailToken(Messages.ConfirmationTokenRequired);
        RuleFor(x => x.Password).RequiredPassword();
    }
}

public sealed class ConfirmEmailCommandHandler(IIdentityService identityService)
    : ICommandHandler<ConfirmEmailCommand, Result>
{
    public async ValueTask<Result> Handle(
        ConfirmEmailCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        return await identityService.ConfirmEmailAsync(
            command.UserId,
            command.Token,
            command.Password,
            cancellationToken
        );
    }
}
