using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Documents;

/// <summary>Tài liệu học trả cho client. <c>CanDelete</c>: người tải hoặc gia sư của buổi học gắn kèm.</summary>
public sealed record LearningDocumentDto(
    Guid Id,
    string Title,
    DocumentKind Kind,
    DocumentStatus Status,
    string? ErrorCode,
    string? FileName,
    long SizeBytes,
    int PageCount,
    int ChunkCount,
    Guid? BookingId,
    bool IsMine,
    bool CanDelete,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ProcessedAt
);

/// <summary>Một đoạn tài liệu (mở từ trích dẫn <c>[n]</c>).</summary>
public sealed record DocumentChunkDto(
    Guid Id,
    Guid DocumentId,
    string DocumentTitle,
    int Ordinal,
    int? Page,
    string? Section,
    string Content
);

/// <summary>Tệp tài liệu để tải về. Luồng <see cref="Content"/> do bên nhận đóng.</summary>
public sealed record DocumentFile(Stream Content, string ContentType, string FileName);
