using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Admin.Email;

/// <summary>
/// Admin gửi email thử tới CHÍNH địa chỉ của mình (lấy từ token, không nhận địa chỉ từ client ⇒ không dùng làm cổng
/// spam). Mail đi qua hàng đợi như mọi mail khác; kết quả gửi thật xem ở log (<c>Không gửi được email</c>) hoặc hộp thư.
/// </summary>
public sealed record SendTestEmailCommand : ICommand<Result<TestEmailDto>>;

public sealed record TestEmailDto(string To, bool Queued);

public sealed class SendTestEmailCommandHandler(IEmailSender sender, ICurrentUser currentUser)
    : ICommandHandler<SendTestEmailCommand, Result<TestEmailDto>>
{
    public async ValueTask<Result<TestEmailDto>> Handle(
        SendTestEmailCommand command,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is null || string.IsNullOrWhiteSpace(currentUser.Email))
        {
            return AuthErrors.Unauthenticated;
        }

        var to = currentUser.Email;
        try
        {
            await sender.SendAsync(
                new EmailMessage(
                    to,
                    null,
                    Messages.EmailTestSubject,
                    $"<p>{Messages.EmailTestBody}</p>",
                    Messages.EmailTestBody
                ),
                cancellationToken
            );
        }
        catch (InvalidOperationException)
        {
            return AdminErrors.EmailQueueFull;
        }

        return new TestEmailDto(to, true);
    }
}
