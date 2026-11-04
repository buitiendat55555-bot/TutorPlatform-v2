using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Bookings;

/// <summary>
/// Một buổi học của <see cref="Booking"/>. Lưu thêm <see cref="TutorProfileId"/> (phi chuẩn hoá) để ràng buộc loại trừ
/// ở CSDL chặn hai buổi <see cref="SessionStatus.Scheduled"/> chồng giờ của cùng gia sư (D1). Chỉ đổi trạng thái qua
/// aggregate <see cref="Booking"/>.
/// </summary>
public sealed class BookingSession : Entity
{
    public const int MeetingUrlMaxLength = 500;

    private BookingSession() { }

    internal BookingSession(
        Guid bookingId,
        Guid tutorProfileId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        decimal amount
    )
    {
        BookingId = bookingId;
        TutorProfileId = tutorProfileId;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Amount = amount;
        Status = SessionStatus.Scheduled;
    }

    public Guid BookingId { get; private set; }

    public Guid TutorProfileId { get; private set; }

    /// <summary>Giờ bắt đầu (UTC).</summary>
    public DateTimeOffset StartsAt { get; private set; }

    /// <summary>Giờ kết thúc (UTC).</summary>
    public DateTimeOffset EndsAt { get; private set; }

    /// <summary>Tiền của buổi (VND nguyên) = round(giá/giờ × phút / 60) — D4.</summary>
    public decimal Amount { get; private set; }

    public SessionStatus Status { get; private set; }

    /// <summary>Link phòng học trực tuyến (giai đoạn 4).</summary>
    public string? MeetingUrl { get; private set; }

    /// <summary>Đã gửi email nhắc lịch (D9) — chỉ nhắc một lần.</summary>
    public bool ReminderSent { get; private set; }

    /// <summary>Thời điểm gia sư đánh dấu hoàn thành/vắng mặt.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    public int DurationMinutes => (int)(EndsAt - StartsAt).TotalMinutes;

    /// <summary>Đánh dấu đã nhắc lịch (gọi sau khi gửi email thành công).</summary>
    public void MarkReminderSent() => ReminderSent = true;

    /// <summary>
    /// Bỏ đánh dấu khi gửi email nhắc thất bại sau khi job đã "giữ chỗ" buổi này (đánh dấu trước khi gửi để nhiều
    /// instance không gửi đôi) — lần chạy sau sẽ thử lại.
    /// </summary>
    public void ClearReminderSent() => ReminderSent = false;

    internal void Complete(DateTimeOffset now)
    {
        Status = SessionStatus.Completed;
        CompletedAt = now;
    }

    internal void MarkNoShow(DateTimeOffset now)
    {
        Status = SessionStatus.NoShow;
        CompletedAt = now;
    }

    internal void Cancel() => Status = SessionStatus.Cancelled;
}
