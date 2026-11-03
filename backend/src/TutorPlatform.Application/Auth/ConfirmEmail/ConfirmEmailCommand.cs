using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth.ConfirmEmail;

/// <summary>Xác nhận email bằng <c>userId</c> + <c>token</c> (Base64Url) lấy từ link trong email.</summary>
public sealed record ConfirmEmailCommand(Guid UserId, string Token) : ICommand<Result>;

public sealed class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("Thiếu mã người dùng.");
        RuleFor(x => x.Token).NotEmpty().WithMessage("Thiếu mã xác nhận.");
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
            cancellationToken
        );
    }
}
