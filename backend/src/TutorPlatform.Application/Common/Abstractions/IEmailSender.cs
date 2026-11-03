namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>Một email gửi đi: có cả bản HTML và bản văn bản thuần (cho trình đọc mail không hiển thị HTML).</summary>
public sealed record EmailMessage(
    string To,
    string? ToName,
    string Subject,
    string HtmlBody,
    string TextBody
);

/// <summary>Gửi email (dev: SMTP Mailpit; demo: Brevo). Ném exception nếu không gửi được.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
