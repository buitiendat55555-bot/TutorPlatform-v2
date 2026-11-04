namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// Dựng nội dung email từ mẫu (nội dung tiếng Việt nằm trong file mẫu ở Infrastructure, không hard-code trong
/// use case). Link trỏ về web (<c>App:WebBaseUrl</c>).
/// Mail xác thực KHÔNG chèn họ tên người dùng nhập: tài khoản chưa xác nhận có thể do kẻ xấu đăng ký bằng email của
/// người khác, họ tên khi đó là nội dung do kẻ xấu chọn (vd. lời dụ dỗ) — mail dùng lời chào chung.
/// </summary>
public interface IEmailTemplates
{
    /// <summary>Email xác nhận, link <c>/confirm-email?userId=&amp;token=</c>.</summary>
    /// <param name="toEmail">Địa chỉ nhận.</param>
    /// <param name="userId">Id người dùng (đưa vào link).</param>
    /// <param name="token">Token xác nhận đã mã hoá Base64Url (an toàn trong URL).</param>
    EmailMessage EmailConfirmation(string toEmail, Guid userId, string token);

    /// <summary>Email đặt lại mật khẩu, link <c>/reset-password?userId=&amp;token=</c>.</summary>
    /// <param name="toEmail">Địa chỉ nhận.</param>
    /// <param name="userId">Id người dùng (đưa vào link).</param>
    /// <param name="token">Token đặt lại mật khẩu đã mã hoá Base64Url.</param>
    EmailMessage PasswordReset(string toEmail, Guid userId, string token);
}
