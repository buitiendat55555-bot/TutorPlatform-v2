using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Application.Auth.Common;

/// <summary>
/// Sinh token xác nhận và gửi email xác nhận. Lỗi gửi mail không làm hỏng use case (tài khoản đã tạo; người dùng
/// có thể yêu cầu gửi lại) — chỉ ghi log, không bao giờ ghi token.
/// </summary>
public sealed partial class EmailConfirmationSender(
    IIdentityService identityService,
    IEmailTemplates emailTemplates,
    IEmailSender emailSender,
    ILogger<EmailConfirmationSender> logger
)
{
    public async Task SendAsync(UserAccount user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);

        var token = await identityService.GenerateEmailConfirmationTokenAsync(
            user.Id,
            cancellationToken
        );
        if (token is null)
        {
            return;
        }

        var message = emailTemplates.EmailConfirmation(user.Email, user.FullName, user.Id, token);
        try
        {
            await emailSender.SendAsync(message, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSendFailed(logger, ex, user.Id);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không gửi được email xác nhận cho người dùng {UserId}"
    )]
    private static partial void LogSendFailed(ILogger logger, Exception exception, Guid userId);
}
