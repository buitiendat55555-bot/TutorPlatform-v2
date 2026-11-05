namespace TutorPlatform.Application.Chat;

/// <summary>
/// Cấu hình chat (singleton, mục <c>Chat:*</c>; Infrastructure dựng từ cấu hình): giới hạn gửi tin theo người dùng
/// <see cref="MessagePermitLimit"/> tin mỗi <see cref="MessageWindow"/> (mặc định 30 tin / 10 giây, R6) — dùng chung cho
/// REST và hub; tuổi tối đa của đính kèm chưa gắn tin trước khi job dọn (mặc định 24 giờ).
/// </summary>
public sealed class ChatSettings
{
    public const int DefaultMessagePermitLimit = 30;
    public const int DefaultMessageWindowSeconds = 10;
    public const int DefaultOrphanAttachmentHours = 24;

    public ChatSettings(
        int messagePermitLimit = DefaultMessagePermitLimit,
        int messageWindowSeconds = DefaultMessageWindowSeconds,
        int orphanAttachmentHours = DefaultOrphanAttachmentHours
    )
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(messagePermitLimit, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(messageWindowSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(orphanAttachmentHours, 1);
        MessagePermitLimit = messagePermitLimit;
        MessageWindow = TimeSpan.FromSeconds(messageWindowSeconds);
        OrphanAttachmentAge = TimeSpan.FromHours(orphanAttachmentHours);
    }

    public static ChatSettings Default { get; } = new();

    public int MessagePermitLimit { get; }

    public TimeSpan MessageWindow { get; }

    public TimeSpan OrphanAttachmentAge { get; }
}
