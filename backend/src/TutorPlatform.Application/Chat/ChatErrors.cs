using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Chat;

/// <summary>Lỗi nghiệp vụ của chat (<c>chat.*</c>). Không phải thành viên ⇒ cùng lỗi "không tìm thấy" (chống IDOR).</summary>
public static class ChatErrors
{
    public static Error ConversationNotFound { get; } =
        Error.NotFound("chat.conversation_not_found", Messages.ChatConversationNotFound);

    public static Error TutorNotFound { get; } =
        Error.NotFound("chat.tutor_not_found", Messages.ChatTutorNotFound);

    public static Error StudentNotFound { get; } =
        Error.NotFound("chat.student_not_found", Messages.ChatStudentNotFound);

    public static Error InvalidTarget { get; } =
        Error.Validation("chat.invalid_target", Messages.ChatInvalidTarget);

    public static Error RateLimited { get; } =
        Error.TooManyRequests("chat.rate_limited", Messages.ChatRateLimited);

    public static Error InvalidCursor { get; } =
        Error.Validation("chat.invalid_cursor", Messages.ChatInvalidCursor);

    public static Error MessageNotFound { get; } =
        Error.Validation("chat.message_not_found", Messages.ChatMessageNotFound);

    public static Error AttachmentNotFound { get; } =
        Error.NotFound("chat.attachment_not_found", Messages.ChatAttachmentNotFound);

    /// <summary>Đính kèm không tồn tại/không thuộc hội thoại/không phải của người gửi/đã dùng/ảnh sai loại → 400.</summary>
    public static Error InvalidAttachment { get; } =
        Error.Validation("chat.invalid_attachment", Messages.ChatAttachmentInvalid);

    public static Error FileRequired { get; } =
        Error.Validation("chat.file_required", Messages.ChatFileRequired);

    public static Error FileEmpty { get; } =
        Error.Validation("chat.file_empty", Messages.ChatFileEmpty);

    public static Error FileTooLarge { get; } =
        Error.Validation(
            "chat.file_too_large",
            ChatText.Format(
                Messages.ChatFileTooLarge,
                ChatAttachment.MaxFileSizeBytes / (1024 * 1024)
            )
        );

    public static Error FileInvalidType { get; } =
        Error.Validation("chat.file_invalid_type", Messages.ChatFileInvalidType);

    public static Error FileMissing { get; } =
        Error.NotFound("chat.file_missing", Messages.ChatFileMissing);

    public static Error Conflict { get; } = Error.Conflict("chat.conflict", Messages.ChatConflict);

    /// <summary>Vượt hạn mức dung lượng đính kèm (chưa gắn tin hoặc trong 24 giờ) → 429.</summary>
    public static Error AttachmentQuotaExceeded { get; } =
        Error.TooManyRequests(
            "chat.attachment_quota_exceeded",
            Messages.ChatAttachmentQuotaExceeded
        );

    /// <summary>Vi phạm bất biến miền: không phải thành viên → 404; đính kèm → 400 chung; còn lại → 400 theo mã.</summary>
    public static Error FromDomain(DomainException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception.Code switch
        {
            "chat.not_participant" => ConversationNotFound,
            "chat.invalid_attachment" => InvalidAttachment,
            _ => Error.Validation(exception.Code, exception.Message),
        };
    }
}

internal static class ChatText
{
    public static string Format(string template, params object?[] args) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, template, args);
}
