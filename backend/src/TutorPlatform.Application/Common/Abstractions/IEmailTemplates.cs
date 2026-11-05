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

    /// <summary>
    /// Email nhắc buổi học sắp tới (D9) cho học viên hoặc gia sư, link <c>/bookings/{bookingId}</c>. Giờ hiển thị là
    /// <see cref="SessionReminderEmail.LocalStartsAt"/> (đã quy đổi <c>Asia/Ho_Chi_Minh</c>). Hai bên đều là tài khoản đã xác
    /// nhận email và đã có lịch với nhau, nên được chèn họ tên (mã hoá HTML).
    /// </summary>
    EmailMessage SessionReminder(SessionReminderEmail reminder);
}

/// <summary>Dữ liệu một email nhắc lịch.</summary>
/// <param name="ToEmail">Địa chỉ nhận.</param>
/// <param name="ToName">Họ tên người nhận.</param>
/// <param name="ToTutor"><c>true</c>: gửi gia sư (bên kia là học viên); <c>false</c>: gửi học viên.</param>
/// <param name="CounterpartName">Họ tên bên kia.</param>
/// <param name="SubjectName">Tên môn học.</param>
/// <param name="LocalStartsAt">Giờ bắt đầu theo giờ Việt Nam.</param>
/// <param name="DurationMinutes">Thời lượng (phút).</param>
/// <param name="BookingId">Lịch đặt (đưa vào link).</param>
public sealed record SessionReminderEmail(
    string ToEmail,
    string? ToName,
    bool ToTutor,
    string CounterpartName,
    string SubjectName,
    DateTimeOffset LocalStartsAt,
    int DurationMinutes,
    Guid BookingId
);
