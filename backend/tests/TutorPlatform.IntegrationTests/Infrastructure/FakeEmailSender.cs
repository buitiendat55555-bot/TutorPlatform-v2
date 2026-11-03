using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>Thay SMTP trong test: giữ lại mail đã gửi để đọc link/token.</summary>
public sealed partial class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _messages = new();

    public IReadOnlyList<EmailMessage> Messages => [.. _messages];

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _messages.Enqueue(message);
        return Task.CompletedTask;
    }

    public void Clear() => _messages.Clear();

    public IReadOnlyList<EmailMessage> SentTo(string email) =>
        Messages
            .Where(m => string.Equals(m.To, email, StringComparison.OrdinalIgnoreCase))
            .ToList();

    /// <summary>Lấy <c>userId</c> và <c>token</c> từ link xác nhận trong mail (bản text).</summary>
    public static (Guid UserId, string Token) ParseConfirmationLink(EmailMessage message) =>
        ParseLink(message, ConfirmLinkRegex());

    /// <summary>Lấy <c>userId</c> và <c>token</c> từ link đặt lại mật khẩu trong mail (bản text).</summary>
    public static (Guid UserId, string Token) ParsePasswordResetLink(EmailMessage message) =>
        ParseLink(message, ResetLinkRegex());

    private static (Guid UserId, string Token) ParseLink(EmailMessage message, Regex regex)
    {
        ArgumentNullException.ThrowIfNull(message);
        var match = regex.Match(message.TextBody);
        if (!match.Success)
        {
            throw new InvalidOperationException("Mail không có link cần tìm.");
        }

        return (
            Guid.Parse(Uri.UnescapeDataString(match.Groups["userId"].Value)),
            Uri.UnescapeDataString(match.Groups["token"].Value)
        );
    }

    [GeneratedRegex(@"/confirm-email\?userId=(?<userId>[^&\s]+)&token=(?<token>[^\s]+)")]
    private static partial Regex ConfirmLinkRegex();

    [GeneratedRegex(@"/reset-password\?userId=(?<userId>[^&\s]+)&token=(?<token>[^\s]+)")]
    private static partial Regex ResetLinkRegex();
}
