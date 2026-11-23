using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Bookings;

/// <summary>
/// Một buổi học của <see cref="Booking"/>. Lưu thêm <see cref="TutorProfileId"/> (phi chuẩn hoá) để ràng buộc loại trừ
/// ở CSDL chặn hai buổi <see cref="SessionStatus.Scheduled"/> chồng giờ của cùng gia sư (D1). Chỉ đổi trạng thái qua
/// aggregate <see cref="Booking"/>. Tiền escrow theo từng buổi (<see cref="PayoutStatus"/>, P3).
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
        PayoutStatus = PayoutStatus.Unpaid;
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

    /// <summary>
    /// Phần giảm giá (coupon) phân bổ cho buổi (VND, 0 nếu không có): học viên chỉ trả <see cref="PayableAmount"/>, gia
    /// sư vẫn nhận theo <see cref="Amount"/> (nền tảng chịu phần giảm — ADR 0016).
    /// </summary>
    public decimal DiscountAmount { get; private set; }

    /// <summary>Số tiền học viên thực trả cho buổi = <see cref="Amount"/> − <see cref="DiscountAmount"/>.</summary>
    public decimal PayableAmount => Amount - DiscountAmount;

    /// <summary>Trạng thái tiền escrow của buổi (P3).</summary>
    public PayoutStatus PayoutStatus { get; private set; }

    /// <summary>
    /// Mốc hết cửa sổ khiếu nại (UTC): buổi <see cref="PayoutStatus.ReleasePending"/> được giải ngân từ mốc này; trước
    /// mốc này học viên được khiếu nại.
    /// </summary>
    public DateTimeOffset? ReleaseAfter { get; private set; }

    /// <summary>Link phòng học trực tuyến (giai đoạn 4).</summary>
    public string? MeetingUrl { get; private set; }

    /// <summary>Đã gửi email nhắc lịch (D9) — chỉ nhắc một lần.</summary>
    public bool ReminderSent { get; private set; }

    /// <summary>Thời điểm gia sư đánh dấu hoàn thành/vắng mặt.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>
    /// Hệ thống tự đánh dấu hoàn thành vì gia sư không chốt buổi đã qua giờ (xem
    /// <see cref="BookingPolicy.AutoCompleteAfter"/>), không phải gia sư xác nhận.
    /// </summary>
    public bool CompletedAutomatically { get; private set; }

    public int DurationMinutes => (int)(EndsAt - StartsAt).TotalMinutes;

    /// <summary>Gắn link phòng học (qua <see cref="Booking.AssignMeetingUrl"/>).</summary>
    internal void SetMeetingUrl(string meetingUrl)
    {
        if (
            string.IsNullOrWhiteSpace(meetingUrl)
            || meetingUrl.Length > MeetingUrlMaxLength
            || !Uri.TryCreate(meetingUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
        )
        {
            throw new DomainException(
                "booking.invalid_meeting_url",
                DomainMessages.BookingInvalidMeetingUrl
            );
        }

        MeetingUrl = meetingUrl;
    }

    /// <summary>Đánh dấu đã nhắc lịch (gọi sau khi gửi email thành công).</summary>
    public void MarkReminderSent() => ReminderSent = true;

    /// <summary>
    /// Bỏ đánh dấu khi gửi email nhắc thất bại sau khi job đã "giữ chỗ" buổi này (đánh dấu trước khi gửi để nhiều
    /// instance không gửi đôi) — lần chạy sau sẽ thử lại.
    /// </summary>
    public void ClearReminderSent() => ReminderSent = false;

    /// <summary>Buổi đã học/vắng mặt: tiền đang giữ chuyển sang chờ giải ngân sau cửa sổ khiếu nại.</summary>
    internal void Complete(DateTimeOffset now, TimeSpan disputeWindow)
    {
        Status = SessionStatus.Completed;
        CompletedAt = now;
        StartReleaseWindow(now, disputeWindow);
    }

    /// <summary>Hệ thống tự hoàn thành buổi gia sư bỏ quên: như <see cref="Complete"/>, kèm cờ <see cref="CompletedAutomatically"/>.</summary>
    internal void CompleteAutomatically(DateTimeOffset now, TimeSpan disputeWindow)
    {
        Complete(now, disputeWindow);
        CompletedAutomatically = true;
    }

    internal void MarkNoShow(DateTimeOffset now, TimeSpan disputeWindow)
    {
        Status = SessionStatus.NoShow;
        CompletedAt = now;
        StartReleaseWindow(now, disputeWindow);
    }

    /// <summary>Gán phần giảm giá phân bổ (chỉ qua <see cref="Booking.ApplyCoupon"/>, trước khi thanh toán).</summary>
    internal void SetDiscount(decimal discount)
    {
        if (discount < 0 || discount > Amount || PayoutStatus != PayoutStatus.Unpaid)
        {
            throw new DomainException(
                "booking.invalid_discount",
                DomainMessages.BookingInvalidDiscount
            );
        }

        DiscountAmount = discount;
    }

    /// <summary>
    /// Huỷ buổi; tiền đang giữ (nếu có) được hoàn. Trả về số tiền cần hoàn (0 nếu chưa trả) = số học viên đã trả cho
    /// buổi (<see cref="PayableAmount"/>) — phần giảm giá không hoàn.
    /// </summary>
    internal decimal Cancel()
    {
        Status = SessionStatus.Cancelled;
        if (PayoutStatus != PayoutStatus.Held)
        {
            return 0m;
        }

        PayoutStatus = PayoutStatus.Refunded;
        return PayableAmount;
    }

    internal void Hold()
    {
        EnsurePayout(PayoutStatus.Unpaid);
        PayoutStatus = PayoutStatus.Held;
    }

    /// <summary>Giải ngân khi hết cửa sổ khiếu nại (job — P3).</summary>
    internal void Release(DateTimeOffset now)
    {
        EnsurePayout(PayoutStatus.ReleasePending);
        if (now < ReleaseAfter)
        {
            throw new DomainException("payout.not_due", DomainMessages.PayoutNotDue);
        }

        PayoutStatus = PayoutStatus.Released;
    }

    /// <summary>Học viên khiếu nại trong cửa sổ khiếu nại (P10): dừng giải ngân.</summary>
    internal void Dispute(DateTimeOffset now)
    {
        if (PayoutStatus != PayoutStatus.ReleasePending || now >= ReleaseAfter)
        {
            throw new DomainException("dispute.window_closed", DomainMessages.DisputeWindowClosed);
        }

        PayoutStatus = PayoutStatus.Disputed;
    }

    /// <summary>Admin chốt khiếu nại: trả gia sư (<paramref name="release"/>) hoặc hoàn học viên.</summary>
    internal void ResolveDispute(bool release)
    {
        EnsurePayout(PayoutStatus.Disputed);
        PayoutStatus = release ? PayoutStatus.Released : PayoutStatus.Refunded;
    }

    private void StartReleaseWindow(DateTimeOffset now, TimeSpan disputeWindow)
    {
        if (PayoutStatus != PayoutStatus.Held)
        {
            // Dữ liệu GD2 chưa thanh toán: không có tiền để giải ngân.
            return;
        }

        PayoutStatus = PayoutStatus.ReleasePending;
        ReleaseAfter = (now + disputeWindow).ToUniversalTime();
    }

    private void EnsurePayout(PayoutStatus expected)
    {
        if (PayoutStatus != expected)
        {
            throw new DomainException("payout.invalid_status", DomainMessages.PayoutInvalidStatus);
        }
    }
}
