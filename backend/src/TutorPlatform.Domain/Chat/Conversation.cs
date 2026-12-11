using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Chat;

/// <summary>
/// Hội thoại 1-1 giữa một học viên và một gia sư (R1): mỗi cặp (học viên, gia sư) đúng một hội thoại (unique). Ai được
/// mở hội thoại do use case kiểm (gia sư đã duyệt / đã có booking); entity giữ bất biến: hai thành viên khác nhau, chỉ
/// thành viên được gửi tin và đánh dấu đã đọc. Tin nhắn là bản ghi riêng (<see cref="Message"/>) tạo qua
/// <see cref="PostMessage"/>, không nạp cùng hội thoại.
/// </summary>
public sealed class Conversation : AuditableEntity
{
    private readonly List<ConversationParticipant> _participants = [];

    private Conversation() { }

    private Conversation(Guid studentId, Guid tutorId, DateTimeOffset now)
    {
        StudentId = studentId;
        TutorId = tutorId;
        CreatedAt = now;
        _participants.Add(new ConversationParticipant(Id, studentId, now));
        _participants.Add(new ConversationParticipant(Id, tutorId, now));
    }

    /// <summary>Id tài khoản học viên (<c>users.id</c>).</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Id tài khoản gia sư (<c>users.id</c>, không phải id hồ sơ).</summary>
    public Guid TutorId { get; private set; }

    /// <summary>Thời điểm tin mới nhất (UTC) để sắp xếp danh sách hội thoại; <c>null</c> khi chưa có tin.</summary>
    public DateTimeOffset? LastMessageAt { get; private set; }

    public IReadOnlyCollection<ConversationParticipant> Participants => _participants.AsReadOnly();

    public static Conversation Start(Guid studentId, Guid tutorId, DateTimeOffset now)
    {
        if (studentId == Guid.Empty || tutorId == Guid.Empty || studentId == tutorId)
        {
            throw new DomainException(
                "chat.invalid_participants",
                DomainMessages.ChatInvalidParticipants
            );
        }

        return new Conversation(studentId, tutorId, now.ToUniversalTime());
    }

    public bool IsParticipant(Guid userId) => userId == StudentId || userId == TutorId;

    /// <summary>Người còn lại của hội thoại.</summary>
    public Guid OtherParticipant(Guid userId)
    {
        EnsureParticipant(userId);
        return userId == StudentId ? TutorId : StudentId;
    }

    /// <summary>
    /// Thành viên <paramref name="senderId"/> gửi tin. <see cref="MessageType.Text"/> cần nội dung, không đính kèm;
    /// <see cref="MessageType.Image"/>/<see cref="MessageType.File"/> cần đính kèm của chính hội thoại này, do chính người
    /// gửi tải lên, chưa dùng cho tin khác (ảnh phải là tệp ảnh); nội dung khi đó là chú thích tuỳ chọn. Nội dung lưu
    /// nguyên văn (không cắt khoảng trắng), tối đa <see cref="Message.ContentMaxLength"/> ký tự.
    /// </summary>
    public Message PostMessage(
        Guid senderId,
        MessageType type,
        string? content,
        ChatAttachment? attachment,
        DateTimeOffset now,
        string? clientMessageId = null
    )
    {
        EnsureParticipant(senderId);
        if (!Enum.IsDefined(type))
        {
            throw new DomainException(
                "chat.invalid_message_type",
                DomainMessages.ChatInvalidMessageType
            );
        }

        if (content is { Length: > Message.ContentMaxLength })
        {
            throw InvalidContent();
        }

        var text = string.IsNullOrWhiteSpace(content) ? null : content;
        if (type == MessageType.Text)
        {
            if (text is null)
            {
                throw InvalidContent();
            }

            if (attachment is not null)
            {
                throw InvalidAttachment();
            }
        }
        else
        {
            if (
                attachment is null
                || attachment.ConversationId != Id
                || attachment.UploaderId != senderId
                || (type == MessageType.Image && !attachment.IsImage)
            )
            {
                throw InvalidAttachment();
            }

            attachment.MarkAttached(now);
        }

        var sentAt = now.ToUniversalTime();
        var message = new Message(Id, senderId, type, text, attachment?.Id, sentAt)
        {
            ClientMessageId = string.IsNullOrWhiteSpace(clientMessageId) ? null : clientMessageId,
        };
        if (LastMessageAt is null || LastMessageAt < sentAt)
        {
            LastMessageAt = sentAt;
        }

        return message;
    }

    /// <summary>
    /// Thành viên <paramref name="userId"/> đã đọc tới <paramref name="readUpTo"/>; không lùi mốc đã có. Trả <c>true</c>
    /// khi mốc thay đổi (để phát sự kiện <c>ConversationRead</c>).
    /// </summary>
    public bool MarkRead(Guid userId, DateTimeOffset readUpTo)
    {
        EnsureParticipant(userId);
        return _participants.Single(p => p.UserId == userId).MarkRead(readUpTo);
    }

    private void EnsureParticipant(Guid userId)
    {
        if (!IsParticipant(userId))
        {
            throw new DomainException("chat.not_participant", DomainMessages.ChatNotParticipant);
        }
    }

    private static DomainException InvalidContent() =>
        new(
            "chat.invalid_content",
            MessageFormat.Format(DomainMessages.ChatInvalidContent, Message.ContentMaxLength)
        );

    internal static DomainException InvalidAttachment() =>
        new("chat.invalid_attachment", DomainMessages.ChatInvalidAttachment);
}
