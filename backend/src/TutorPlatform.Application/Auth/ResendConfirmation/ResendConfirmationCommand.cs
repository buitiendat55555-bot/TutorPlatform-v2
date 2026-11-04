using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth.ResendConfirmation;

/// <summary>
/// Gửi lại email xác nhận. Luôn thành công (API trả 202) để không lộ email nào đã đăng ký; chỉ thực sự gửi khi
/// tài khoản tồn tại và chưa xác nhận.
/// </summary>
public sealed record ResendConfirmationCommand(string Email) : ICommand<Result>;

public sealed class ResendConfirmationCommandValidator
    : AbstractValidator<ResendConfirmationCommand>
{
    public ResendConfirmationCommandValidator()
    {
        RuleFor(x => x.Email).ValidEmail();
    }
}

public sealed class ResendConfirmationCommandHandler(
    IIdentityService identityService,
    EmailConfirmationSender confirmationSender
) : ICommandHandler<ResendConfirmationCommand, Result>
{
    public async ValueTask<Result> Handle(
        ResendConfirmationCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await identityService.FindByEmailAsync(command.Email.Trim(), cancellationToken);
        if (user is { EmailConfirmed: false })
        {
            await confirmationSender.SendAsync(user, cancellationToken);
        }

        return Result.Success();
    }
}
