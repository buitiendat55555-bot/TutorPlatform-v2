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
}
