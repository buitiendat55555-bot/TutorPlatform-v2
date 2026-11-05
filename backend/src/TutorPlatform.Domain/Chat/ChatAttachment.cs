using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Chat;

/// <summary>
/// Tệp tải lên cho chat (R4): tải trước, nhận id, rồi gửi tin ảnh/tệp tham chiếu nó. Thuộc một hội thoại, do một thành
/// viên tải lên; dùng cho tối đa một tin (<see cref="AttachedAt"/>). Tệp chưa gắn quá <c>Chat:OrphanAttachmentHours</c> (mặc định 1 giờ) bị job dọn. File nằm ở kho
/// riêng (<see cref="StorageKey"/>), chỉ tải qua endpoint có phân quyền.
/// </summary>
public sealed class ChatAttachment : Entity
{
    public const int StorageKeyMaxLength = 200;
    public const int FileNameMaxLength = 255;
    public const int ContentTypeMaxLength = 100;

    /// <summary>Dung lượng tối đa mỗi tệp (10 MB).</summary>
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;

    /// <summary>Tên dùng khi tên gốc rỗng.</summary>
    public const string DefaultFileName = "tep-dinh-kem";

    private ChatAttachment() { }

    private ChatAttachment(
        Guid conversationId,
        Guid uploaderId,
        string storageKey,
        string fileName,
        string contentType,
        long sizeBytes,
        DateTimeOffset uploadedAt
    )
    {
        ConversationId = conversationId;
        UploaderId = uploaderId;
        StorageKey = storageKey;
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        UploadedAt = uploadedAt;
    }

    public Guid ConversationId { get; private set; }

    /// <summary>Id tài khoản người tải lên (<c>users.id</c>).</summary>
    public Guid UploaderId { get; private set; }

    /// <summary>Khoá file trong kho lưu trữ (<c>IFileStorage</c>), không phải đường dẫn công khai.</summary>
    public string StorageKey { get; private set; } = string.Empty;

    /// <summary>Tên file gốc (chỉ phần tên, đã bỏ đường dẫn) để hiển thị/tải về.</summary>
    public string FileName { get; private set; } = string.Empty;

    /// <summary>Kiểu nội dung xác định từ magic bytes (không tin header của client).</summary>
    public string ContentType { get; private set; } = string.Empty;

    public long SizeBytes { get; private set; }

    public DateTimeOffset UploadedAt { get; private set; }

    /// <summary>Thời điểm gắn vào tin nhắn; <c>null</c> = mồ côi.</summary>
    public DateTimeOffset? AttachedAt { get; private set; }

    public bool IsImage => ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);

    /// <summary>Thành viên <paramref name="uploaderId"/> của <paramref name="conversation"/> tải tệp lên.</summary>
    public static ChatAttachment Upload(
        Conversation conversation,
        Guid uploaderId,
        string storageKey,
        string? fileName,
        string contentType,
        long sizeBytes,
        DateTimeOffset now
    )
    {
        ArgumentNullException.ThrowIfNull(conversation);
        if (!conversation.IsParticipant(uploaderId))
        {
            throw new DomainException("chat.not_participant", DomainMessages.ChatNotParticipant);
        }

        if (sizeBytes is <= 0 or > MaxFileSizeBytes)
        {
            throw new DomainException(
                "chat.attachment_too_large",
                MessageFormat.Format(
                    DomainMessages.ChatAttachmentTooLarge,
                    MaxFileSizeBytes / (1024 * 1024)
                )
            );
        }

        var key = DomainGuard.RequiredText(
            storageKey,
            StorageKeyMaxLength,
            "chat.invalid_attachment",
            DomainMessages.ChatInvalidAttachment
        );
        var type = DomainGuard.RequiredText(
            contentType,
            ContentTypeMaxLength,
            "chat.invalid_attachment",
            DomainMessages.ChatInvalidAttachment
        );

        return new ChatAttachment(
            conversation.Id,
            uploaderId,
            key,
            SanitizeFileName(fileName),
            type,
            sizeBytes,
            now.ToUniversalTime()
        );
    }

    /// <summary>
    /// Chỉ giữ phần tên (bỏ đường dẫn kiểu Windows/Unix, ký tự điều khiển và ký tự định dạng vô hình như U+202E đảo chiều,
    /// U+200B — chống giả đuôi tệp kiểu <c>anh‮gpj.exe</c>), cắt nếu quá dài.
    /// </summary>
    public static string SanitizeFileName(string? fileName)
    {
        var normalized = (fileName ?? string.Empty).Replace('\\', '/');
        var name = new string(
            normalized[(normalized.LastIndexOf('/') + 1)..]
                .Where(c =>
                    !char.IsControl(c)
                    && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format
                )
                .ToArray()
        ).Trim();
        if (name.Length == 0)
        {
            return DefaultFileName;
        }

        return name.Length > FileNameMaxLength ? name[..FileNameMaxLength] : name;
    }

    internal void MarkAttached(DateTimeOffset now)
    {
        if (AttachedAt is not null)
        {
            throw Conversation.InvalidAttachment();
        }

        AttachedAt = now.ToUniversalTime();
    }
}
