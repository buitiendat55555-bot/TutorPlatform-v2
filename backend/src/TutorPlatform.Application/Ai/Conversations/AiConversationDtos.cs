using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Conversations;

public sealed record AiConversationDto(
    Guid Id,
    string Title,
    Guid? SubjectId,
    Guid? BookingId,
    int MessageCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastMessageAt
);

/// <summary>Trích dẫn đã lưu cùng tin trả lời (RAG).</summary>
public sealed record AiMessageCitationDto(
    int Index,
    Guid DocumentId,
    Guid ChunkId,
    string Title,
    int? Page
);

public sealed record AiMessageDto(
    Guid Id,
    AiMessageRole Role,
    AiMode Mode,
    string Content,
    AiMessageStatus Status,
    IReadOnlyList<AiMessageCitationDto> Citations,
    string? PromptVersion,
    string? Model,
    long? TtftMs,
    DateTimeOffset CreatedAt
);

/// <summary>Một trang lịch sử theo con trỏ: mới nhất trước; <paramref name="NextBefore"/> = id tin cũ nhất của trang này nếu còn tin cũ hơn.</summary>
public sealed record AiMessagePageDto(IReadOnlyList<AiMessageDto> Items, Guid? NextBefore);
