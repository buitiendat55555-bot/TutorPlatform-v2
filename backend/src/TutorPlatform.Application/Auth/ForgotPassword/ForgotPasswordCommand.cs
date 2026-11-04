using FluentValidation;
using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth.ForgotPassword;

/// <summary>
/// Yêu cầu đặt lại mật khẩu. Luôn thành công (API trả 202) để không lộ email nào đã đăng ký; gửi mail khi tài khoản
/// tồn tại, KỂ CẢ khi chưa xác nhận email: đó là đường để chủ email thật lấy lại tài khoản mà người khác đã đăng ký
/// trước bằng email của họ (mail chỉ tới hộp thư thật; đặt lại thành công thì email được xác nhận).
/// </summary>
public sealed record ForgotPasswordCommand(string Email) : ICommand<Result>;

public sealed class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).ValidEmail();
    }
}

public sealed partial class ForgotPasswordCommandHandler(
    IIdentityService identityService,
    IEmailTemplates emailTemplates,
    IEmailSender emailSender,
    ILogger<ForgotPasswordCommandHandler> logger
) : ICommandHandler<ForgotPasswordCommand, Result>
{
    public async ValueTask<Result> Handle(
        ForgotPasswordCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await identityService.FindByEmailAsync(command.Email.Trim(), cancellationToken);
        if (user is null)
        {
            return Result.Success();
        }

        var token = await identityService.GeneratePasswordResetTokenAsync(
            user.Id,
            cancellationToken
        );
        if (token is null)
        {
            return Result.Success();
        }

        var message = emailTemplates.PasswordReset(user.Email, user.Id, token);
        try
        {
            await emailSender.SendAsync(message, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Không làm hỏng phản hồi (vẫn 202, không lộ email tồn tại); người dùng có thể yêu cầu lại.
            LogSendFailed(logger, ex, user.Id);
        }

        return Result.Success();
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không gửi được email đặt lại mật khẩu cho người dùng {UserId}"
    )]
    private static partial void LogSendFailed(ILogger logger, Exception exception, Guid userId);
}
