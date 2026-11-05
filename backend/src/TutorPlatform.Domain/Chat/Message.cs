using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Chat;

/// <summary>
/// Tin nhắn trong <see cref="Conversation"/> — chỉ tạo qua <see cref="Conversation.PostMessage"/>; bất biến sau khi gửi.
/// Nội dung là văn bản thuần lưu nguyên văn; client tự escape khi hiển thị.
/// </summary>
public sealed class Message : Entity
{
    public const int ContentMaxLength = 4000;

    private Message() { }

    internal Message(
        Guid conversationId,
        Guid senderId,
        MessageType type,
        string? content,
        Guid? attachmentId,
        DateTimeOffset sentAt
    )
    {
        ConversationId = conversationId;
        SenderId = senderId;
        Type = type;
        Content = content;
        AttachmentId = attachmentId;
        SentAt = sentAt;
    }

    public Guid ConversationId { get; private set; }

    /// <summary>Id tài khoản người gửi (<c>users.id</c>).</summary>
    public Guid SenderId { get; private set; }

    public MessageType Type { get; private set; }

    /// <summary>Văn bản (bắt buộc với <see cref="MessageType.Text"/>, chú thích tuỳ chọn với ảnh/tệp).</summary>
    public string? Content { get; private set; }

    /// <summary>Đính kèm (<see cref="ChatAttachment"/>) với tin ảnh/tệp.</summary>
    public Guid? AttachmentId { get; private set; }

    public DateTimeOffset SentAt { get; private set; }
}
