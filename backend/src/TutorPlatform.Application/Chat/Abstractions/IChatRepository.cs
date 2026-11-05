using TutorPlatform.Domain.Chat;

namespace TutorPlatform.Application.Chat.Abstractions;

/// <summary>Mốc phân trang con trỏ: tin có (SentAt, Id) nhỏ hơn mốc này (R2).</summary>
public sealed record MessageCursor(DateTimeOffset SentAt, Guid Id);

/// <summary>
/// Truy cập dữ liệu chat cần tính năng riêng của EF/PostgreSQL: nạp aggregate hội thoại kèm thành viên (theo dõi thay đổi)
/// và trang lịch sử theo so sánh hàng <c>(sent_at, id) &lt; (...)</c> (khớp index, ổn định khi trùng thời điểm).
/// </summary>
public interface IChatRepository
{
    /// <summary>Hội thoại kèm hai thành viên (theo dõi thay đổi); <c>null</c> khi không có.</summary>
    Task<Conversation?> GetConversationAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );

    /// <summary>Tối đa <paramref name="take"/> tin của hội thoại, mới nhất trước, cũ hơn <paramref name="before"/> (nếu có).</summary>
    Task<IReadOnlyList<MessageDto>> GetMessagesAsync(
        Guid conversationId,
        MessageCursor? before,
        int take,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Đặt <c>last_message_at = sentAt</c> chỉ khi giá trị hiện tại <c>NULL</c> hoặc nhỏ hơn (UPDATE có điều kiện, chạy
    /// ngay — gọi trong giao dịch cùng việc lưu tin; khoá dòng hội thoại nên hai lần gửi đồng thời không làm mốc lùi).
    /// Thay đổi <c>LastMessageAt</c> trong bộ nhớ của aggregate đang theo dõi không được SaveChanges ghi nữa.
    /// </summary>
    Task<bool> AdvanceLastMessageAtAsync(
        Guid conversationId,
        DateTimeOffset sentAt,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Đặt mốc đã đọc của <paramref name="userId"/> = <paramref name="readUpTo"/> chỉ khi mốc hiện tại <c>NULL</c> hoặc
    /// nhỏ hơn (UPDATE có điều kiện, chạy ngay); <c>true</c> nếu có dòng thay đổi.
    /// </summary>
    Task<bool> AdvanceLastReadAtAsync(
        Guid conversationId,
        Guid userId,
        DateTimeOffset readUpTo,
        CancellationToken cancellationToken = default
    );
}
