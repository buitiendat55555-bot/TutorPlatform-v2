namespace TutorPlatform.Domain.Chat;

/// <summary>
/// Thành viên của <see cref="Conversation"/> (khoá ghép hội thoại + người dùng). Thuộc aggregate hội thoại; mốc
/// <see cref="LastReadAt"/> chỉ tiến lên qua <see cref="Conversation.MarkRead"/>.
/// </summary>
public sealed class ConversationParticipant
{
    private ConversationParticipant() { }

    internal ConversationParticipant(Guid conversationId, Guid userId, DateTimeOffset joinedAt)
    {
        ConversationId = conversationId;
        UserId = userId;
        JoinedAt = joinedAt;
    }

    public Guid ConversationId { get; private set; }

    /// <summary>Id tài khoản (<c>users.id</c>).</summary>
    public Guid UserId { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    /// <summary>Đã đọc mọi tin gửi tới thời điểm này (UTC); <c>null</c> = chưa đọc tin nào.</summary>
    public DateTimeOffset? LastReadAt { get; private set; }

    /// <summary>Đặt mốc đã đọc; không lùi thời gian. Trả <c>true</c> khi mốc thay đổi.</summary>
    internal bool MarkRead(DateTimeOffset readUpTo)
    {
        var utc = readUpTo.ToUniversalTime();
        if (LastReadAt is { } current && current >= utc)
        {
            return false;
        }

        LastReadAt = utc;
        return true;
    }
}
