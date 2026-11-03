namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// Dựng nội dung email từ mẫu (nội dung tiếng Việt nằm trong file mẫu ở Infrastructure, không hard-code trong
/// use case). Link trỏ về web (<c>App:WebBaseUrl</c>).
/// </summary>
public interface IEmailTemplates
{
    /// <param name="toEmail">Địa chỉ nhận.</param>
    /// <param name="fullName">Tên hiển thị của người nhận.</param>
    /// <param name="userId">Id người dùng (đưa vào link).</param>
    /// <param name="token">Token xác nhận đã mã hoá Base64Url (an toàn trong URL).</param>
    EmailMessage EmailConfirmation(string toEmail, string fullName, Guid userId, string token);

    /// <summary>Email đặt lại mật khẩu, link <c>/reset-password?userId=&amp;token=</c>.</summary>
    /// <param name="toEmail">Địa chỉ nhận.</param>
    /// <param name="fullName">Tên hiển thị của người nhận.</param>
    /// <param name="userId">Id người dùng (đưa vào link).</param>
    /// <param name="token">Token đặt lại mật khẩu đã mã hoá Base64Url.</param>
    EmailMessage PasswordReset(string toEmail, string fullName, Guid userId, string token);
}
