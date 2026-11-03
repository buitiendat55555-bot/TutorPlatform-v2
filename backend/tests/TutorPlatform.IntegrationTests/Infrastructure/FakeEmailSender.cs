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
    public static (Guid UserId, string Token) ParseConfirmationLink(EmailMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var match = ConfirmLinkRegex().Match(message.TextBody);
        if (!match.Success)
        {
            throw new InvalidOperationException("Mail không có link xác nhận.");
        }

        return (
            Guid.Parse(Uri.UnescapeDataString(match.Groups["userId"].Value)),
            Uri.UnescapeDataString(match.Groups["token"].Value)
        );
    }

    [GeneratedRegex(@"/confirm-email\?userId=(?<userId>[^&\s]+)&token=(?<token>[^\s]+)")]
    private static partial Regex ConfirmLinkRegex();
}
