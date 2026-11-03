using System.ComponentModel.DataAnnotations;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Infrastructure.Email;

/// <summary>Cấu hình SMTP (mục <c>Smtp</c>). Mặc định trỏ Mailpit cục bộ; demo dùng Brevo (mật khẩu qua biến môi trường).</summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required]
    public string Host { get; set; } = "localhost";

    [Range(1, 65535)]
    public int Port { get; set; } = 1025;

    [Required]
    [EmailAddress]
    public string From { get; set; } = "no-reply@tutorplatform.local";

    public string FromName { get; set; } = "TutorPlatform";

    /// <summary><c>true</c>: TLS ngay khi kết nối (cổng 465). <c>false</c>: STARTTLS nếu máy chủ hỗ trợ.</summary>
    public bool UseSsl { get; set; }

    public string? User { get; set; }

    public string? Password { get; set; }

    /// <summary>Thời gian chờ tối đa cho mỗi thao tác SMTP (kết nối, xác thực, gửi) — SMTP chết không treo mãi.</summary>
    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 10;
}

/// <summary>
/// Gửi email qua SMTP bằng MailKit (mỗi lần gửi mở một kết nối — đủ cho lưu lượng của đồ án). Chỉ được
/// <see cref="EmailDispatcherBackgroundService"/> gọi; request đi qua <see cref="QueuedEmailSender"/>.
/// </summary>
public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailTransport
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        var smtp = options.Value;

        using var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(smtp.FromName, smtp.From));
        mime.To.Add(new MailboxAddress(message.ToName ?? string.Empty, message.To));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder
        {
            HtmlBody = message.HtmlBody,
            TextBody = message.TextBody,
        }.ToMessageBody();

        using var client = new SmtpClient { Timeout = smtp.TimeoutSeconds * 1000 };
        await client.ConnectAsync(
            smtp.Host,
            smtp.Port,
            smtp.UseSsl
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTlsWhenAvailable,
            cancellationToken
        );
        if (!string.IsNullOrEmpty(smtp.User))
        {
            await client.AuthenticateAsync(
                smtp.User,
                smtp.Password ?? string.Empty,
                cancellationToken
            );
        }

        await client.SendAsync(mime, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}
