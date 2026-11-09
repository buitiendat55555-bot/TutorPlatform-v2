using System.Text.Json.Serialization;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai;

/// <summary>
/// Sự kiện của luồng trả lời (SSE, xem <c>docs/ai-contract.md</c>): <c>meta</c> → <c>citations</c> → nhiều <c>delta</c> →
/// <c>done</c>; hoặc <c>error</c>; <c>moderated</c> khi bộ lọc đầu ra chặn. Dữ liệu JSON camelCase.
/// </summary>
public abstract record AiStreamEvent
{
    /// <summary>Tên sự kiện SSE (<c>event:</c>).</summary>
    [JsonIgnore]
    public abstract string Name { get; }
}

public sealed record AiMetaEvent(
    Guid? ConversationId,
    Guid? UserMessageId,
    Guid? AssistantMessageId,
    AiMode Mode,
    string PromptVersion,
    string Model,
    bool Grounded
) : AiStreamEvent
{
    [JsonIgnore]
    public override string Name => "meta";
}

/// <summary>Đoạn trích dẫn cấp cho model (RAG); gửi trước token, rỗng khi không RAG.</summary>
public sealed record AiCitationDto(
    int Index,
    Guid DocumentId,
    Guid ChunkId,
    string Title,
    int? Page,
    string Snippet
);

public sealed record AiCitationsEvent(IReadOnlyList<AiCitationDto> Items) : AiStreamEvent
{
    [JsonIgnore]
    public override string Name => "citations";
}

public sealed record AiDeltaEvent(string Text) : AiStreamEvent
{
    [JsonIgnore]
    public override string Name => "delta";
}

public sealed record AiUsageDto(int InputTokens, int OutputTokens);

public sealed record AiDoneEvent(
    string FinishReason,
    IReadOnlyList<int> CitationsUsed,
    AiUsageDto Usage,
    long TtftMs
) : AiStreamEvent
{
    [JsonIgnore]
    public override string Name => "done";
}

public sealed record AiErrorEvent(string Code) : AiStreamEvent
{
    [JsonIgnore]
    public override string Name => "error";
}

/// <summary>Bộ lọc đầu ra dừng sinh; client thay phần trả lời bằng <paramref name="Replacement"/>.</summary>
public sealed record AiModeratedEvent(string Replacement) : AiStreamEvent
{
    [JsonIgnore]
    public override string Name => "moderated";
}
