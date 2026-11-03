using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Common.Abstractions;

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
/// mã hoá HTML để chống chèn mã qua họ tên).
/// </summary>
public sealed class EmailTemplates(IOptions<AppOptions> appOptions) : IEmailTemplates
{
    private const string ResourcePrefix = "TutorPlatform.Infrastructure.Email.Templates.";

    private static readonly ConcurrentDictionary<string, string> Cache = new(
        StringComparer.Ordinal
    );

    public EmailMessage EmailConfirmation(
        string toEmail,
        string fullName,
        Guid userId,
        string token
    )
    {
        var values = Values(fullName, BuildLink("confirm-email", userId, token));

        return new EmailMessage(
            toEmail,
            fullName,
            "Xác nhận email tài khoản TutorPlatform",
            Render("EmailConfirmation.html", values, html: true),
            Render("EmailConfirmation.txt", values, html: false)
        );
    }

    public EmailMessage PasswordReset(string toEmail, string fullName, Guid userId, string token)
    {
        var values = Values(fullName, BuildLink("reset-password", userId, token));

        return new EmailMessage(
            toEmail,
            fullName,
            "Đặt lại mật khẩu tài khoản TutorPlatform",
            Render("PasswordReset.html", values, html: true),
            Render("PasswordReset.txt", values, html: false)
        );
    }

    /// <summary>Link về web: <c>{WebBaseUrl}/{path}?userId=..&amp;token=..</c> (giá trị đã URL-encode).</summary>
    private string BuildLink(string path, Guid userId, string token) =>
        $"{appOptions.Value.WebBaseUrl.TrimEnd('/')}/{path}"
        + $"?userId={Uri.EscapeDataString(userId.ToString())}&token={Uri.EscapeDataString(token)}";

    private static Dictionary<string, string> Values(string fullName, string link) =>
        new(StringComparer.Ordinal) { ["FullName"] = fullName, ["Link"] = link };

    private static string Render(
        string templateName,
        IReadOnlyDictionary<string, string> values,
        bool html
    )
    {
        var template = Cache.GetOrAdd(templateName, LoadTemplate);
        foreach (var (key, value) in values)
        {
            template = template.Replace(
                "{{" + key + "}}",
                html ? WebUtility.HtmlEncode(value) : value,
                StringComparison.Ordinal
            );
        }

        return template;
    }

    private static string LoadTemplate(string templateName)
    {
        using var stream =
            typeof(EmailTemplates).Assembly.GetManifestResourceStream(ResourcePrefix + templateName)
            ?? throw new InvalidOperationException($"Không tìm thấy mẫu email '{templateName}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
