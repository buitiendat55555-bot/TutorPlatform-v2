using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Notifications;

/// <summary>
/// Thông báo trong ứng dụng (R5). <see cref="Notify"/> chỉ <b>thêm</b> bản ghi <c>notifications</c> vào DbContext hiện tại
/// — nó được lưu cùng giao dịch nghiệp vụ của handler (không tự <c>SaveChanges</c>) — rồi xếp hàng các việc sau commit:
/// đẩy <c>NotificationReceived</c> + <c>UnreadCountChanged</c> qua <c>/hubs/notifications</c> và push mobile
/// (<see cref="IPushSender"/>). Giao dịch rollback ⇒ không có bản ghi, không đẩy gì. Tiêu đề/nội dung tiếng Việt dựng từ
/// resx theo <see cref="NotificationType"/> (<see cref="NotificationContent"/>).
/// </summary>
public interface INotificationService
{
    NotificationDto Notify(Guid userId, NotificationType type, NotificationArgs args);

    /// <summary>
    /// Tin nhắn mới cho <paramref name="recipientId"/> (người gọi đã kiểm người nhận KHÔNG mở <c>ChatHub</c>). Gộp: đã có
    /// thông báo <see cref="NotificationType.NewMessage"/> chưa đọc của cùng hội thoại ⇒ cập nhật nó (tăng đếm, nội dung tin
    /// mới nhất, đưa lên đầu) thay vì tạo mới.
    /// </summary>
    Task<NotificationDto> NotifyNewMessageAsync(
        Guid recipientId,
        NewMessageNotice message,
        CancellationToken cancellationToken = default
    );
}

/// <summary>Tin nhắn cần báo (nội dung dùng làm đoạn xem trước, rút gọn).</summary>
public sealed record NewMessageNotice(
    Guid ConversationId,
    Guid MessageId,
    string SenderName,
    MessageType Type,
    string? Content,
    string? FileName
);

/// <summary>
/// Tham số dựng nội dung + id điều hướng của thông báo. Chỉ điền trường liên quan tới loại thông báo; id khác <c>null</c>
/// được lưu vào cột <c>data</c> (jsonb).
/// </summary>
public sealed record NotificationArgs
{
    /// <summary>Tên người còn lại (học viên/gia sư/người gửi) hiển thị trong nội dung.</summary>
    public string? ActorName { get; init; }

    public string? SubjectName { get; init; }

    /// <summary>Giờ bắt đầu buổi (UTC) — hiển thị theo Asia/Ho_Chi_Minh.</summary>
    public DateTimeOffset? StartsAt { get; init; }

    /// <summary>Số tiền VND (rút tiền, giải ngân).</summary>
    public decimal? Amount { get; init; }

    /// <summary>Số tiền hoàn về ví (VND) — &gt; 0 thì thêm câu "đã hoàn ...".</summary>
    public decimal? RefundAmount { get; init; }

    /// <summary>Lý do (từ chối/huỷ) hoặc ghi chú của admin.</summary>
    public string? Reason { get; init; }

    public DisputeResolution? Resolution { get; init; }

    /// <summary>Đoạn xem trước tin nhắn (đã rút gọn).</summary>
    public string? Preview { get; init; }

    /// <summary>Số tin nhắn gộp.</summary>
    public int? Count { get; init; }

    public Guid? BookingId { get; init; }

    /// <summary>Tài liệu học vừa xử lý xong/lỗi.</summary>
    public Guid? DocumentId { get; init; }

    public string? DocumentTitle { get; init; }

    public Guid? SessionId { get; init; }

    public Guid? ConversationId { get; init; }

    public Guid? MessageId { get; init; }

    public Guid? WithdrawalId { get; init; }

    public Guid? DisputeId { get; init; }

    public Guid? TutorProfileId { get; init; }

    /// <summary>Tên huy hiệu vừa nhận.</summary>
    public string? BadgeName { get; init; }

    public Guid? AssignmentId { get; init; }

    public string? AssignmentTitle { get; init; }

    /// <summary>Hạn nộp bài tập (UTC) — hiển thị theo Asia/Ho_Chi_Minh.</summary>
    public DateTimeOffset? DueAt { get; init; }

    /// <summary>Điểm cuối của bài tập (thang 10).</summary>
    public decimal? Score { get; init; }
}

/// <summary>
/// Việc sau commit của thông báo (cài ở Infrastructure, xếp vào hàng đợi sau commit của DbContext hiện tại): đếm lại số
/// chưa đọc và đẩy <c>UnreadCountChanged</c>; gửi push mobile. Bỏ khi giao dịch rollback.
/// </summary>
public interface INotificationDelivery
{
    /// <summary>Sau commit: đếm thông báo chưa đọc của <paramref name="userId"/> rồi đẩy <c>UnreadCountChanged</c>.</summary>
    void UnreadCountChanged(Guid userId);

    /// <summary>Sau commit: gửi push mobile qua <see cref="IPushSender"/> (lỗi chỉ ghi log).</summary>
    void Push(Guid userId, NotificationDto notification);
}

/// <summary>Nội dung push mobile.</summary>
public sealed record PushMessage(
    Guid NotificationId,
    NotificationType Type,
    string Title,
    string Body,
    NotificationDataDto Data
);

/// <summary>
/// Gửi push tới thiết bị di động của người dùng. Bản cục bộ không gửi gì (no-op); FCM thêm ở GD6/GD8 sau interface này.
/// Chỉ được gọi sau commit.
/// </summary>
public interface IPushSender
{
    Task SendAsync(Guid userId, PushMessage message, CancellationToken cancellationToken = default);
}
