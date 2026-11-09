using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Ai;

/// <summary>
/// Nội dung học tập do AI sinh (quiz, flashcard, tóm tắt buổi học, kế hoạch học tập) đã qua kiểm tra schema. <see cref="Payload"/>
/// là JSON theo schema phiên bản <see cref="SchemaVersion"/> (cột <c>jsonb</c>). Của người sinh (<see cref="OwnerId"/>); gia sư
/// của buổi học có thể chia sẻ (<see cref="SharedWithBooking"/>) cho học viên của buổi — use case kiểm quyền.
/// </summary>
public sealed class StudyItem : Entity
{
    public const int TitleMaxLength = 200;
    public const int PayloadMaxLength = 200_000;
    public const int CurrentSchemaVersion = 1;

    private StudyItem() { }

    private StudyItem(
        Guid ownerId,
        StudyItemKind kind,
        Guid? bookingId,
        List<Guid> sourceDocumentIds,
        string title,
        string payload,
        string promptVersion,
        string model,
        DateTimeOffset now
    )
    {
        OwnerId = ownerId;
        Kind = kind;
        BookingId = bookingId;
        SourceDocumentIds = sourceDocumentIds;
        Title = title;
        Payload = payload;
        SchemaVersion = CurrentSchemaVersion;
        PromptVersion = promptVersion;
        Model = model;
        CreatedAt = now.ToUniversalTime();
    }

    public Guid OwnerId { get; private set; }

    public StudyItemKind Kind { get; private set; }

    public Guid? BookingId { get; private set; }

    /// <summary>Tài liệu làm nguồn (cột <c>uuid[]</c>); chỉ để hiển thị "dựa trên", không phải khoá ngoại.</summary>
    public List<Guid> SourceDocumentIds { get; private set; } = [];

    public string Title { get; private set; } = string.Empty;

    /// <summary>JSON đã kiểm tra (cột <c>jsonb</c>).</summary>
    public string Payload { get; private set; } = "{}";

    public int SchemaVersion { get; private set; }

    public bool SharedWithBooking { get; private set; }

    public string PromptVersion { get; private set; } = string.Empty;

    public string Model { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public static StudyItem Create(
        Guid ownerId,
        StudyItemKind kind,
        Guid? bookingId,
        IEnumerable<Guid> sourceDocumentIds,
        string title,
        string payload,
        string promptVersion,
        string model,
        DateTimeOffset now
    )
    {
        ArgumentNullException.ThrowIfNull(sourceDocumentIds);
        DomainGuard.NotEmpty(ownerId, "ai.invalid_argument", DomainMessages.AiInvalidArgument);
        if (
            !Enum.IsDefined(kind)
            || string.IsNullOrWhiteSpace(payload)
            || payload.Length > PayloadMaxLength
        )
        {
            throw new DomainException("ai.invalid_argument", DomainMessages.AiInvalidArgument);
        }

        return new StudyItem(
            ownerId,
            kind,
            bookingId,
            [.. sourceDocumentIds.Distinct()],
            DomainGuard.RequiredText(
                title,
                TitleMaxLength,
                "ai.invalid_argument",
                DomainMessages.AiInvalidArgument
            ),
            payload,
            promptVersion,
            model,
            now
        );
    }

    /// <summary>Chia sẻ/thu hồi cho học viên của buổi học; chỉ nội dung gắn buổi học mới chia sẻ được.</summary>
    public void SetShared(bool shared)
    {
        if (shared && BookingId is null)
        {
            throw new DomainException("ai.invalid_argument", DomainMessages.AiInvalidArgument);
        }

        SharedWithBooking = shared;
    }
}
