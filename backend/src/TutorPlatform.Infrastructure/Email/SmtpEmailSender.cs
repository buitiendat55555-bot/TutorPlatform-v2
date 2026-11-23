using System.ComponentModel.DataAnnotations;
using System.Net;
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
    public string From { get; set; } = DefaultFrom;

    public string FromName { get; set; } = "TutorPlatform";

    /// <summary><c>true</c>: TLS ngay khi kết nối (cổng 465). <c>false</c>: STARTTLS nếu máy chủ hỗ trợ.</summary>
    public bool UseSsl { get; set; }

    public string? User { get; set; }

    public string? Password { get; set; }

    /// <summary>Thời gian chờ tối đa cho mỗi thao tác SMTP (kết nối, xác thực, gửi) — SMTP chết không treo mãi.</summary>
    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>Địa chỉ From mặc định của bản cục bộ — không được dùng với máy chủ từ xa (chưa xác minh với nhà cung cấp).</summary>
    public const string DefaultFrom = "no-reply@tutorplatform.local";

    /// <summary>
    /// Máy chủ cục bộ (Mailpit trong Docker/dev): cho phép không xác thực, không TLS. Mọi máy chủ khác là "từ xa" —
    /// bắt buộc User/Password/From thật và TLS (<see cref="SmtpOptionsValidator"/>).
    /// </summary>
    public bool IsLocalHost =>
        Host is not null
        && (
            Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || Host.Equals("mailpit", StringComparison.OrdinalIgnoreCase)
            || Host.Equals("host.docker.internal", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(Host, out var ip) && IPAddress.IsLoopback(ip))
        );
}

/// <summary>
/// Kiểm <c>Smtp:*</c> lúc khởi động: với máy chủ từ xa (vd. Brevo <c>smtp-relay.brevo.com:587</c>) phải có User, Password,
/// From khác mặc định cục bộ và không dùng cổng 25 (không mã hoá). Thông báo lỗi không bao giờ chứa mật khẩu.
/// </summary>
public sealed class SmtpOptionsValidator : IValidateOptions<SmtpOptions>
{
    public ValidateOptionsResult Validate(string? name, SmtpOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.IsLocalHost)
        {
            return ValidateOptionsResult.Success;
        }

        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(options.User))
        {
            errors.Add("Smtp:User (đăng nhập SMTP, vd. email tài khoản Brevo)");
        }

        if (string.IsNullOrWhiteSpace(options.Password))
        {
            errors.Add("Smtp:Password (SMTP key — đặt bằng biến môi trường Smtp__Password)");
        }

        if (
            string.IsNullOrWhiteSpace(options.From)
            || options.From.Equals(SmtpOptions.DefaultFrom, StringComparison.OrdinalIgnoreCase)
        )
        {
            errors.Add("Smtp:From (địa chỉ gửi đã xác minh với nhà cung cấp)");
        }

        if (options.Port == 25)
        {
            errors.Add("Smtp:Port khác 25 (dùng 587 STARTTLS, hoặc 465 với Smtp:UseSsl=true)");
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                "Smtp:Host không phải máy chủ cục bộ nên cần cấu hình đầy đủ: "
                    + string.Join("; ", errors)
                    + "."
            );
    }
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
            smtp.UseSsl ? SecureSocketOptions.SslOnConnect
                : smtp.IsLocalHost ? SecureSocketOptions.StartTlsWhenAvailable
                : SecureSocketOptions.StartTls,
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
