using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Ai;

/// <summary>
/// Tài liệu học (PDF/DOCX/ghi chú) làm nguồn RAG. Của người tải (<see cref="OwnerId"/>); nếu gắn buổi học
/// (<see cref="BookingId"/>) thì cả học viên và gia sư của buổi đều đọc được (use case kiểm). Xử lý nền theo vòng
/// <see cref="DocumentStatus"/>; xử lý lại là idempotent (đoạn cũ bị thay).
/// </summary>
public sealed class LearningDocument : Entity
{
    public const int TitleMaxLength = 200;
    public const int FileNameMaxLength = 255;
    public const int NoteMaxChars = 20_000;
    public const int MaxAttempts = 3;

    private LearningDocument() { }

    private LearningDocument(
        Guid ownerId,
        Guid? bookingId,
        DocumentKind kind,
        string title,
        DateTimeOffset now
    )
    {
        OwnerId = ownerId;
        BookingId = bookingId;
        Kind = kind;
        Title = title;
        Status = DocumentStatus.Pending;
        CreatedAt = now.ToUniversalTime();
        NextAttemptAt = CreatedAt;
    }

    public Guid OwnerId { get; private set; }

    public Guid? BookingId { get; private set; }

    public DocumentKind Kind { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? FileName { get; private set; }

    public string? ContentType { get; private set; }

    public long SizeBytes { get; private set; }

    /// <summary>SHA-256 (hex thường) của nội dung — tải trùng cùng chủ thì dùng lại bản cũ.</summary>
    public string Sha256 { get; private set; } = string.Empty;

    /// <summary>Khoá file trong <c>IFileStorage</c>; <c>null</c> với ghi chú.</summary>
    public string? StorageKey { get; private set; }

    public string? NoteText { get; private set; }

    public DocumentStatus Status { get; private set; }

    public string? ErrorCode { get; private set; }

    public int PageCount { get; private set; }

    public int ChunkCount { get; private set; }

    /// <summary>Số lần thử xử lý đã lỗi (không tính lần chờ máy chạy mô hình bật).</summary>
    public int Attempts { get; private set; }

    /// <summary>Không nhận việc trước mốc này (thử lại có lùi).</summary>
    public DateTimeOffset NextAttemptAt { get; private set; }

    public DateTimeOffset? ProcessingStartedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    public static LearningDocument UploadFile(
        Guid ownerId,
        Guid? bookingId,
        DocumentKind kind,
        string title,
        string fileName,
        string contentType,
        long sizeBytes,
        string sha256,
        string storageKey,
        DateTimeOffset now
    )
    {
        if (kind == DocumentKind.Note)
        {
            throw new DomainException("ai.invalid_argument", DomainMessages.AiInvalidArgument);
        }

        var document = Create(ownerId, bookingId, kind, title, now);
        document.FileName = DomainGuard.RequiredText(
            fileName,
            FileNameMaxLength,
            "ai.invalid_argument",
            DomainMessages.AiInvalidArgument
        );
        document.ContentType = contentType;
        document.SizeBytes = sizeBytes;
        document.Sha256 = sha256;
        document.StorageKey = storageKey;
        return document;
    }

    public static LearningDocument CreateNote(
        Guid ownerId,
        Guid? bookingId,
        string title,
        string text,
        string sha256,
        DateTimeOffset now,
        string? fileName = null,
        int maxChars = NoteMaxChars
    )
    {
        var document = Create(ownerId, bookingId, DocumentKind.Note, title, now);
        var body = DomainGuard.RequiredText(
            text,
            maxChars,
            "ai.invalid_argument",
            DomainMessages.AiInvalidArgument
        );
        document.NoteText = body;
        document.SizeBytes = System.Text.Encoding.UTF8.GetByteCount(body);
        document.Sha256 = sha256;
        document.FileName = fileName;
        document.ContentType = "text/markdown";
        return document;
    }

    private static LearningDocument Create(
        Guid ownerId,
        Guid? bookingId,
        DocumentKind kind,
        string title,
        DateTimeOffset now
    )
    {
        DomainGuard.NotEmpty(ownerId, "ai.invalid_argument", DomainMessages.AiInvalidArgument);
        var cleanTitle = DomainGuard.RequiredText(
            title,
            TitleMaxLength,
            "ai.invalid_argument",
            DomainMessages.AiInvalidArgument
        );
        return new LearningDocument(ownerId, bookingId, kind, cleanTitle, now);
    }

    /// <summary>Worker nhận việc.</summary>
    public void BeginProcessing(DateTimeOffset now)
    {
        Status = DocumentStatus.Processing;
        ProcessingStartedAt = now.ToUniversalTime();
        ErrorCode = null;
    }

    public void MarkReady(int pageCount, int chunkCount, DateTimeOffset now)
    {
        Status = DocumentStatus.Ready;
        PageCount = Math.Max(0, pageCount);
        ChunkCount = Math.Max(0, chunkCount);
        ErrorCode = null;
        Attempts = 0;
        ProcessedAt = now.ToUniversalTime();
        ProcessingStartedAt = null;
    }

    public void MarkFailed(string errorCode, DateTimeOffset now)
    {
        Status = DocumentStatus.Failed;
        ErrorCode = errorCode;
        ProcessedAt = now.ToUniversalTime();
        ProcessingStartedAt = null;
    }

    /// <summary>
    /// Máy chạy mô hình chưa sẵn sàng: giữ <see cref="DocumentStatus.Pending"/>, thử lại sau <paramref name="delay"/> (không
    /// tính vào số lần lỗi).
    /// </summary>
    public void DeferUntilAiAvailable(DateTimeOffset now, TimeSpan delay)
    {
        Status = DocumentStatus.Pending;
        ProcessingStartedAt = null;
        NextAttemptAt = now.ToUniversalTime() + delay;
    }

    /// <summary>Lỗi tạm thời: tăng số lần lỗi; quá <see cref="MaxAttempts"/> thì <see cref="DocumentStatus.Failed"/>.</summary>
    public void RegisterFailure(DateTimeOffset now, TimeSpan baseDelay, string finalErrorCode)
    {
        Attempts++;
        if (Attempts >= MaxAttempts)
        {
            MarkFailed(finalErrorCode, now);
            return;
        }

        Status = DocumentStatus.Pending;
        ProcessingStartedAt = null;
        NextAttemptAt = now.ToUniversalTime() + (baseDelay * Math.Pow(2, Attempts - 1));
    }

    /// <summary>Tải lại đúng tệp đã lỗi: xếp hàng xử lý lại từ đầu.</summary>
    public void Requeue(DateTimeOffset now)
    {
        Status = DocumentStatus.Pending;
        ErrorCode = null;
        Attempts = 0;
        ProcessingStartedAt = null;
        NextAttemptAt = now.ToUniversalTime();
    }
}
