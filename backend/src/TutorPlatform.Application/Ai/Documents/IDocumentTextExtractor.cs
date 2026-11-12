using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Documents;

/// <summary>Giới hạn khi trích văn bản.</summary>
/// <param name="Timeout">Quá hạn trích (tệp độc hại/PDF quái dị) ⇒ Unreadable, tài liệu Failed chứ không thử lại mãi. Bỏ trống = 60 giây.</param>
public sealed record ExtractionLimits(int MaxPages, int MaxChars, TimeSpan? Timeout = null)
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    public TimeSpan EffectiveTimeout => Timeout ?? DefaultTimeout;
}

public enum ExtractionFailure
{
    None = 0,

    /// <summary>Không có lớp chữ (PDF quét ảnh, tài liệu rỗng). OCR là backlog.</summary>
    NoText,

    /// <summary>Hỏng, mã hoá hoặc không đọc được.</summary>
    Unreadable,

    /// <summary>Quá số trang cho phép.</summary>
    TooManyPages,

    /// <summary>Quá số ký tự cho phép.</summary>
    TooLong,
}

public sealed record ExtractionResult(
    IReadOnlyList<ExtractedPage> Pages,
    int PageCount,
    ExtractionFailure Failure
)
{
    public static ExtractionResult Fail(ExtractionFailure failure) => new([], 0, failure);
}

/// <summary>
/// Trích văn bản từ PDF/DOCX (cài ở Infrastructure bằng PdfPig / DocumentFormat.OpenXml — Application không phụ thuộc thư
/// viện). Không thực thi macro hay nội dung chủ động; văn bản đã chuẩn hoá (<see cref="DocumentText.Normalize"/>).
/// </summary>
public interface IDocumentTextExtractor
{
    Task<ExtractionResult> ExtractAsync(
        Stream content,
        DocumentKind kind,
        ExtractionLimits limits,
        CancellationToken cancellationToken = default
    );
}

/// <summary>Đoạn đã tính embedding, sẵn sàng ghi.</summary>
public sealed record ChunkToStore(TextChunk Chunk, bool Suspicious, float[] Embedding);

/// <summary>
/// Ghi/xoá đoạn của tài liệu (Infrastructure: cột vector là thuộc tính bóng nên chỉ lớp này đụng tới). Ghi là thay thế toàn
/// bộ trong một giao dịch ⇒ xử lý lại tài liệu là idempotent.
/// </summary>
public interface IDocumentChunkStore
{
    Task ReplaceAsync(
        Guid documentId,
        Guid ownerId,
        Guid? bookingId,
        IReadOnlyList<ChunkToStore> chunks,
        DateTimeOffset now,
        CancellationToken cancellationToken = default
    );
}

/// <summary>Nhận việc xử lý nền: chuyển nguyên tử Pending (đến hạn) hoặc Processing quá cũ sang Processing (SKIP LOCKED).</summary>
public interface IDocumentClaimer
{
    Task<IReadOnlyList<Guid>> ClaimAsync(
        int batchSize,
        DateTimeOffset now,
        TimeSpan staleAfter,
        CancellationToken cancellationToken = default
    );
}
