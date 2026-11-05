using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Infrastructure.Resources;

namespace TutorPlatform.Infrastructure.Email;

/// <summary>Cấu hình ứng dụng chung (mục <c>App</c>).</summary>
public sealed class AppOptions
{
    public const string SectionName = "App";

    /// <summary>Gốc của web React, dùng dựng link trong email (vd. <c>http://localhost:5173</c>).</summary>
    public string WebBaseUrl { get; set; } = "http://localhost:5173";
}

/// <summary>
/// Dựng email từ file mẫu nhúng (<c>Email/Templates/*.html|*.txt</c>), thay <c>{{Tên}}</c> bằng giá trị (bản HTML được
/// mã hoá HTML). Mail xác thực/đặt lại mật khẩu không chèn họ tên; mail nhắc lịch thì có — xem <see cref="IEmailTemplates"/>.
/// </summary>
public sealed partial class EmailTemplates(IOptions<AppOptions> appOptions) : IEmailTemplates
{
    private const string ResourcePrefix = "TutorPlatform.Infrastructure.Email.Templates.";

    private static readonly CompositeFormat SessionReminderSubjectFormat = CompositeFormat.Parse(
        InfrastructureMessages.SessionReminderSubject
    );

    private static readonly ConcurrentDictionary<string, string> Cache = new(
        StringComparer.Ordinal
    );

    public EmailMessage EmailConfirmation(string toEmail, Guid userId, string token)
    {
        var values = Values(BuildLink("confirm-email", userId, token));

        return new EmailMessage(
            toEmail,
            null,
            InfrastructureMessages.EmailConfirmationSubject,
            Render("EmailConfirmation.html", values, html: true),
            Render("EmailConfirmation.txt", values, html: false)
        );
    }

    public EmailMessage PasswordReset(string toEmail, Guid userId, string token)
    {
        var values = Values(BuildLink("reset-password", userId, token));

        return new EmailMessage(
            toEmail,
            null,
            InfrastructureMessages.PasswordResetSubject,
            Render("PasswordReset.html", values, html: true),
            Render("PasswordReset.txt", values, html: false)
        );
    }

    public EmailMessage SessionReminder(SessionReminderEmail reminder)
    {
        ArgumentNullException.ThrowIfNull(reminder);
        var time = reminder.LocalStartsAt.ToString(
            InfrastructureMessages.SessionReminderTimeFormat,
            CultureInfo.InvariantCulture
        );
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Name"] = string.IsNullOrWhiteSpace(reminder.ToName)
                ? InfrastructureMessages.SessionReminderNameFallback
                : reminder.ToName,
            ["Subject"] = reminder.SubjectName,
            ["Time"] = time,
            ["Duration"] = reminder.DurationMinutes.ToString(CultureInfo.InvariantCulture),
            ["CounterpartRole"] = reminder.ToTutor
                ? InfrastructureMessages.SessionReminderRoleStudent
                : InfrastructureMessages.SessionReminderRoleTutor,
            ["CounterpartName"] = reminder.CounterpartName,
            ["Link"] =
                $"{appOptions.Value.WebBaseUrl.TrimEnd('/')}/bookings/"
                + Uri.EscapeDataString(reminder.BookingId.ToString()),
        };

        return new EmailMessage(
            reminder.ToEmail,
            reminder.ToName,
            string.Format(
                CultureInfo.InvariantCulture,
                SessionReminderSubjectFormat,
                reminder.SubjectName,
                time
            ),
            Render("SessionReminder.html", values, html: true),
            Render("SessionReminder.txt", values, html: false)
        );
    }

    /// <summary>Link về web: <c>{WebBaseUrl}/{path}?userId=..&amp;token=..</c> (giá trị đã URL-encode).</summary>
    private string BuildLink(string path, Guid userId, string token) =>
        $"{appOptions.Value.WebBaseUrl.TrimEnd('/')}/{path}"
        + $"?userId={Uri.EscapeDataString(userId.ToString())}&token={Uri.EscapeDataString(token)}";

    private static Dictionary<string, string> Values(string link) =>
        new(StringComparer.Ordinal) { ["Link"] = link };

    private static string Render(
        string templateName,
        Dictionary<string, string> values,
        bool html
    )
    {
        // Thay MỘT lượt trên mẫu gốc: giá trị đã chèn (vd. họ tên người dùng chứa "{{Link}}") không bị thay tiếp.
        var template = Cache.GetOrAdd(templateName, LoadTemplate);
        return Placeholder()
            .Replace(
                template,
                match =>
                    values.TryGetValue(match.Groups[1].Value, out var value)
                        ? html
                            ? WebUtility.HtmlEncode(value)
                            : value
                        : match.Value
            );
    }

    [GeneratedRegex(
        @"\{\{([A-Za-z]+)\}\}",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Placeholder();

    private static string LoadTemplate(string templateName)
    {
        using var stream =
            typeof(EmailTemplates).Assembly.GetManifestResourceStream(ResourcePrefix + templateName)
            ?? throw new InvalidOperationException($"Không tìm thấy mẫu email '{templateName}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
