using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Ai;

/// <summary>Một tin trong <see cref="AiConversation"/>; bất biến sau khi lưu.</summary>
public sealed class AiMessage : Entity
{
    public const int UserContentMaxLength = 2000;
    public const int AssistantContentMaxLength = 16_000;

    private AiMessage() { }

    private AiMessage(Guid id, Guid conversationId, AiMessageRole role, AiMode mode, string content)
        : base(id)
    {
        ConversationId = conversationId;
        Role = role;
        Mode = mode;
        Content = content;
    }

    public Guid ConversationId { get; private set; }

    public AiMessageRole Role { get; private set; }

    public AiMode Mode { get; private set; }

    public string Content { get; private set; } = string.Empty;

    /// <summary>JSON mảng trích dẫn <c>[{index, documentId, chunkId, title, page}]</c> (RAG).</summary>
    public string Citations { get; private set; } = "[]";

    public AiMessageStatus Status { get; private set; }

    public string? PromptVersion { get; private set; }

    public string? Model { get; private set; }

    public int InputTokens { get; private set; }

    public int OutputTokens { get; private set; }

    public long? TtftMs { get; private set; }

    public long? DurationMs { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static AiMessage FromUser(
        Guid conversationId,
        AiMode mode,
        string content,
        DateTimeOffset now
    )
    {
        DomainGuard.NotEmpty(
            conversationId,
            "ai.invalid_argument",
            DomainMessages.AiInvalidArgument
        );
        var text = DomainGuard.RequiredText(
            content,
            UserContentMaxLength,
            "ai.invalid_argument",
            DomainMessages.AiInvalidArgument
        );
        return new AiMessage(Guid.CreateVersion7(), conversationId, AiMessageRole.User, mode, text)
        {
            Status = AiMessageStatus.Completed,
            CreatedAt = now.ToUniversalTime(),
        };
    }

    /// <summary>Tin trợ giảng (kể cả phần dở khi huỷ/hết hạn; nội dung có thể rỗng).</summary>
    public static AiMessage FromAssistant(
        Guid id,
        Guid conversationId,
        AiMode mode,
        string content,
        AiMessageStatus status,
        string? promptVersion,
        string? model,
        int inputTokens,
        int outputTokens,
        long? ttftMs,
        long? durationMs,
        DateTimeOffset now,
        string citationsJson = "[]"
    )
    {
        DomainGuard.NotEmpty(
            conversationId,
            "ai.invalid_argument",
            DomainMessages.AiInvalidArgument
        );
        var text =
            content.Length > AssistantContentMaxLength
                ? content[..AssistantContentMaxLength]
                : content;
        return new AiMessage(id, conversationId, AiMessageRole.Assistant, mode, text)
        {
            Status = status,
            PromptVersion = promptVersion,
            Model = model,
            InputTokens = Math.Max(0, inputTokens),
            OutputTokens = Math.Max(0, outputTokens),
            TtftMs = ttftMs,
            DurationMs = durationMs,
            CreatedAt = now.ToUniversalTime(),
            Citations = citationsJson,
        };
    }
}
