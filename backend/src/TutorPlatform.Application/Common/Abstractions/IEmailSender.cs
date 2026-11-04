namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>Một email gửi đi: có cả bản HTML và bản văn bản thuần (cho trình đọc mail không hiển thị HTML).</summary>
public sealed record EmailMessage(
    string To,
    string? ToName,
    string Subject,
    string HtmlBody,
    string TextBody
);

/// <summary>
/// Gửi email (dev: SMTP Mailpit; demo: Brevo). Bản production chỉ xếp mail vào hàng đợi và trả về ngay (gửi thật ở dịch
/// vụ nền, lỗi SMTP chỉ được log ở đó). Ném exception nếu không nhận được mail (vd. hàng đợi đầy) — use case bắt và
/// log, không làm hỏng phản hồi.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
