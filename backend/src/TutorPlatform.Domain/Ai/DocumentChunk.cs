using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Ai;

/// <summary>
/// Một đoạn (~500 token) của <see cref="LearningDocument"/> đã embedding. Vector embedding là thuộc tính bóng (shadow
/// property <c>Embedding</c>, kiểu <c>vector(768)</c>) do Infrastructure quản lý — Domain không phụ thuộc thư viện vector.
/// <see cref="OwnerId"/>/<see cref="BookingId"/> sao chép từ tài liệu; quyền đọc vẫn tính theo tài liệu.
/// </summary>
public sealed class DocumentChunk : Entity
{
    public const int ContentMaxLength = 2000;
    public const int SectionMaxLength = 200;

    private DocumentChunk() { }

    public DocumentChunk(
        Guid documentId,
        Guid ownerId,
        Guid? bookingId,
        int ordinal,
        int? page,
        string? section,
        string content,
        bool suspicious,
        DateTimeOffset now
    )
    {
        DocumentId = documentId;
        OwnerId = ownerId;
        BookingId = bookingId;
        Ordinal = ordinal;
        Page = page;
        Section = section is { Length: > SectionMaxLength } ? section[..SectionMaxLength] : section;
        Content = content.Length > ContentMaxLength ? content[..ContentMaxLength] : content;
        CharCount = Content.Length;
        Suspicious = suspicious;
        CreatedAt = now.ToUniversalTime();
    }

    public Guid DocumentId { get; private set; }

    public Guid OwnerId { get; private set; }

    public Guid? BookingId { get; private set; }

    public int Ordinal { get; private set; }

    /// <summary>Số trang (PDF) hoặc số mục (DOCX, "§n"); <c>null</c> với ghi chú.</summary>
    public int? Page { get; private set; }

    public string? Section { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public int CharCount { get; private set; }

    /// <summary>Chứa mẫu giống câu ra lệnh (heuristic chống prompt injection) — vẫn dùng nhưng kèm cảnh báo trong ngữ cảnh.</summary>
    public bool Suspicious { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
