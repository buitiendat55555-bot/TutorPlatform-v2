using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Ai;

/// <summary>
/// Cuộc trò chuyện của một người dùng với trợ giảng AI. Riêng tư: chỉ chủ sở hữu đọc/xoá (kể cả Admin cũng không đọc).
/// Tuỳ chọn gắn môn học (<see cref="SubjectId"/>) và buổi học (<see cref="BookingId"/>, người gắn phải là học viên/gia sư của buổi —
/// use case kiểm).
/// </summary>
public sealed class AiConversation : AuditableEntity
{
    public const int TitleMaxLength = 120;
    public const int AutoTitleLength = 60;
    public const int MaxMessages = 200;
    public const int MaxPerOwner = 100;

    private AiConversation() { }

    private AiConversation(
        Guid ownerId,
        string title,
        Guid? subjectId,
        Guid? bookingId,
        DateTimeOffset now
    )
    {
        OwnerId = ownerId;
        Title = title;
        SubjectId = subjectId;
        BookingId = bookingId;
        CreatedAt = now;
        LastMessageAt = now;
    }

    public Guid OwnerId { get; private set; }

    /// <summary>Rỗng cho tới khi có câu hỏi đầu (khi đó lấy 60 ký tự đầu của câu hỏi).</summary>
    public string Title { get; private set; } = string.Empty;

    public Guid? SubjectId { get; private set; }

    public Guid? BookingId { get; private set; }

    public int MessageCount { get; private set; }

    public DateTimeOffset LastMessageAt { get; private set; }

    /// <summary>Không còn chỗ cho cả câu hỏi lẫn câu trả lời.</summary>
    public bool IsFull => MessageCount + 2 > MaxMessages;

    public static AiConversation Start(
        Guid ownerId,
        string? title,
        Guid? subjectId,
        Guid? bookingId,
        DateTimeOffset now
    )
    {
        DomainGuard.NotEmpty(ownerId, "ai.invalid_argument", DomainMessages.AiInvalidArgument);
        var clean =
            DomainGuard.OptionalText(
                title,
                TitleMaxLength,
                "ai.invalid_argument",
                DomainMessages.AiInvalidArgument
            ) ?? string.Empty;
        return new AiConversation(ownerId, clean, subjectId, bookingId, now.ToUniversalTime());
    }

    public void Rename(string? title) =>
        Title = DomainGuard.RequiredText(
            title,
            TitleMaxLength,
            "ai.invalid_argument",
            DomainMessages.AiInvalidArgument
        );

    /// <summary>
    /// Thời điểm cho tin kế tiếp: không bao giờ bằng hay lùi so với tin trước (cách ít nhất 1 micro giây — độ phân giải của
    /// PostgreSQL), để thứ tự theo thời gian luôn xác định kể cả khi đồng hồ đứng yên.
    /// </summary>
    public DateTimeOffset NextTimestamp(DateTimeOffset now)
    {
        var floor = LastMessageAt.AddTicks(10);
        var utc = now.ToUniversalTime();
        return utc > floor ? utc : floor;
    }

    /// <summary>Ghi nhận một tin mới; câu hỏi đầu tiên đặt tiêu đề tự động.</summary>
    public void RegisterMessage(DateTimeOffset now, string? firstQuestion = null)
    {
        if (MessageCount >= MaxMessages)
        {
            throw new DomainException("ai.conversation_full", DomainMessages.AiInvalidArgument);
        }

        MessageCount++;
        LastMessageAt = now.ToUniversalTime();
        if (Title.Length == 0 && !string.IsNullOrWhiteSpace(firstQuestion))
        {
            var oneLine = string.Join(
                ' ',
                firstQuestion.Split(['\n', '\r', '\t', ' '], StringSplitOptions.RemoveEmptyEntries)
            );
            Title = oneLine.Length <= AutoTitleLength ? oneLine : oneLine[..AutoTitleLength];
        }
    }
}
