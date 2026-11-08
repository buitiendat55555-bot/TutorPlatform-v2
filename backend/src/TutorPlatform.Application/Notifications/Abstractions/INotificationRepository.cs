using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Notifications.Abstractions;

/// <summary>Cập nhật thông báo cần câu UPDATE có điều kiện (chạy ngay, trong giao dịch của bên gọi nếu có).</summary>
public interface INotificationRepository
{
    /// <summary>
    /// Ghi nội dung gộp của <paramref name="notification"/> (đã <see cref="Notification.Refresh"/> trong bộ nhớ) chỉ khi
    /// thông báo VẪN chưa đọc (<c>read_at IS NULL</c>); <c>false</c> nếu người dùng vừa đọc song song ⇒ bên gọi tạo bản
    /// mới. Thay đổi trong bộ nhớ không được SaveChanges ghi lại nữa.
    /// </summary>
    Task<bool> TryRefreshUnreadAsync(
        Notification notification,
        CancellationToken cancellationToken = default
    );

    /// <summary>Đánh dấu mọi thông báo chưa đọc của người dùng đã đọc (một câu UPDATE); trả số dòng đã đổi.</summary>
    Task<int> MarkAllReadAsync(
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default
    );
}
