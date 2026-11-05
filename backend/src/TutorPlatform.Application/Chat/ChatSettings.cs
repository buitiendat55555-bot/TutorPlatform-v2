namespace TutorPlatform.Application.Chat;

/// <summary>
/// Cấu hình chat (singleton, mục <c>Chat:*</c>; Infrastructure dựng từ cấu hình): giới hạn gửi tin theo người dùng
/// <see cref="MessagePermitLimit"/> tin mỗi <see cref="MessageWindow"/> (mặc định 30 tin / 10 giây, R6) — dùng chung cho
/// REST và hub; đánh dấu đã đọc <see cref="ReadPermitLimit"/> lần mỗi <see cref="ReadWindow"/> (mặc định 20 / 10 giây);
/// sự kiện đang gõ tối đa 1 lần mỗi <see cref="TypingInterval"/> mỗi hội thoại (mặc định 2 giây); tuổi tối đa của đính kèm
/// chưa gắn tin trước khi job dọn (mặc định 1 giờ); hạn mức dung lượng đính kèm mỗi người: tổng tệp chưa gắn tin
/// (mặc định 50 MB) và tổng tải lên trong 24 giờ gần nhất (mặc định 200 MB).
/// </summary>
public sealed class ChatSettings
{
    public const int DefaultMessagePermitLimit = 30;
    public const int DefaultMessageWindowSeconds = 10;
    public const int DefaultOrphanAttachmentHours = 1;
    public const int DefaultReadPermitLimit = 20;
    public const int DefaultReadWindowSeconds = 10;
    public const int DefaultTypingIntervalSeconds = 2;
    public const int DefaultPendingAttachmentQuotaMegabytes = 50;
    public const int DefaultDailyAttachmentQuotaMegabytes = 200;

    private const long Megabyte = 1024 * 1024;

    public ChatSettings(
        int messagePermitLimit = DefaultMessagePermitLimit,
        int messageWindowSeconds = DefaultMessageWindowSeconds,
        int orphanAttachmentHours = DefaultOrphanAttachmentHours,
        int readPermitLimit = DefaultReadPermitLimit,
        int readWindowSeconds = DefaultReadWindowSeconds,
        int typingIntervalSeconds = DefaultTypingIntervalSeconds,
        int pendingAttachmentQuotaMegabytes = DefaultPendingAttachmentQuotaMegabytes,
        int dailyAttachmentQuotaMegabytes = DefaultDailyAttachmentQuotaMegabytes
    )
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(messagePermitLimit, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(messageWindowSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(orphanAttachmentHours, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(readPermitLimit, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(readWindowSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(typingIntervalSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pendingAttachmentQuotaMegabytes, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(dailyAttachmentQuotaMegabytes, 1);
        MessagePermitLimit = messagePermitLimit;
        MessageWindow = TimeSpan.FromSeconds(messageWindowSeconds);
        OrphanAttachmentAge = TimeSpan.FromHours(orphanAttachmentHours);
        ReadPermitLimit = readPermitLimit;
        ReadWindow = TimeSpan.FromSeconds(readWindowSeconds);
        TypingInterval = TimeSpan.FromSeconds(typingIntervalSeconds);
        PendingAttachmentQuotaBytes = pendingAttachmentQuotaMegabytes * Megabyte;
        DailyAttachmentQuotaBytes = dailyAttachmentQuotaMegabytes * Megabyte;
    }

    public static ChatSettings Default { get; } = new();

    public int MessagePermitLimit { get; }

    public TimeSpan MessageWindow { get; }

    public TimeSpan OrphanAttachmentAge { get; }

    public int ReadPermitLimit { get; }

    public TimeSpan ReadWindow { get; }

    public TimeSpan TypingInterval { get; }

    /// <summary>Tổng dung lượng tối đa các tệp đã tải mà chưa gắn tin của một người.</summary>
    public long PendingAttachmentQuotaBytes { get; }

    /// <summary>Tổng dung lượng tối đa một người tải lên trong 24 giờ gần nhất.</summary>
    public long DailyAttachmentQuotaBytes { get; }
}
