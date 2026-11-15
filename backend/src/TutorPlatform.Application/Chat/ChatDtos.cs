using TutorPlatform.Domain.Chat;

namespace TutorPlatform.Application.Chat;

/// <summary>Thông tin đính kèm của tin nhắn (tải qua <c>GET /api/conversations/{id}/attachments/{attachmentId}</c>).</summary>
public sealed record ChatAttachmentDto(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    bool IsImage
);

/// <summary>
/// Tin nhắn (REST + sự kiện <c>MessageReceived</c>). Nội dung là văn bản thuần lưu nguyên văn — client tự escape.
/// <paramref name="ClientMessageId"/>: id tạm do client gửi kèm (chỉ có trong phản hồi gửi tin và sự kiện của chính lần gửi
/// đó, không lưu) để client khử trùng tin "đang gửi" với tin nhận qua hub.
/// </summary>
public sealed record MessageDto(
    Guid Id,
    Guid ConversationId,
    Guid SenderId,
    MessageType Type,
    string? Content,
    ChatAttachmentDto? Attachment,
    DateTimeOffset SentAt,
    string? ClientMessageId
);

/// <summary>
/// Một trang lịch sử, mới nhất trước. Trang kế: <c>before = NextBefore</c> (id tin cũ nhất của trang) khi
/// <paramref name="HasMore"/>.
/// </summary>
public sealed record MessagePageDto(
    IReadOnlyList<MessageDto> Items,
    bool HasMore,
    Guid? NextBefore
);

/// <summary>Người còn lại của hội thoại. <paramref name="Id"/> là id tài khoản; <paramref name="TutorProfileId"/> khi là gia sư. <paramref name="AvatarUrl"/>: <c>null</c> khi chưa có ảnh (gia sư theo id hồ sơ, học viên theo id tài khoản — id này đã nằm trong DTO).</summary>
public sealed record ConversationCounterpartDto(
    Guid Id,
    string FullName,
    string Role,
    Guid? TutorProfileId,
    string? AvatarUrl = null
);

/// <summary>Tin cuối của hội thoại (nội dung rút gọn ≤ <see cref="ConversationDto.PreviewLength"/> ký tự).</summary>
public sealed record LastMessageDto(
    Guid Id,
    Guid SenderId,
    MessageType Type,
    string? Preview,
    DateTimeOffset SentAt
);

/// <summary>Một hội thoại trong danh sách của tôi.</summary>
public sealed record ConversationDto(
    Guid Id,
    ConversationCounterpartDto Counterpart,
    LastMessageDto? LastMessage,
    int UnreadCount,
    DateTimeOffset? LastMessageAt,
    DateTimeOffset CreatedAt
)
{
    public const int PreviewLength = 100;
}

/// <summary>Kết quả mở hội thoại: <paramref name="Created"/> = vừa tạo (201), ngược lại đã có (200).</summary>
public sealed record StartConversationResult(ConversationDto Conversation, bool Created);

/// <summary>Sự kiện <c>TypingChanged</c> (chỉ phát, không lưu).</summary>
public sealed record TypingChangedDto(Guid ConversationId, Guid UserId, bool IsTyping);

/// <summary>Sự kiện <c>ConversationRead</c> / kết quả đánh dấu đã đọc.</summary>
public sealed record ConversationReadDto(
    Guid ConversationId,
    Guid UserId,
    DateTimeOffset? LastReadAt
);

/// <summary>Body <c>POST /api/conversations</c>: học viên gửi <c>tutorId</c> (id hồ sơ gia sư), gia sư gửi <c>studentId</c> (id tài khoản học viên).</summary>
public sealed record StartConversationRequest(Guid? TutorId, Guid? StudentId);

/// <summary>Body gửi tin (REST và tham số hub <c>SendMessage</c>).</summary>
public sealed record SendMessageRequest(
    MessageType? Type,
    string? Content,
    Guid? AttachmentId,
    string? ClientMessageId
);

/// <summary>Body <c>POST /api/conversations/{id}/read</c>: đọc tới tin <c>upToMessageId</c>; bỏ trống = tới tin mới nhất.</summary>
public sealed record MarkReadRequest(Guid? UpToMessageId);
