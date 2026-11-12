using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Ai.Documents;

/// <summary>
/// Tải tài liệu học (PDF/DOCX/MD/TXT) làm nguồn RAG. Kiểm: kích thước, hạn mức dung lượng người dùng (429), buổi học gắn
/// kèm (thành viên, còn hiệu lực — người khác 404), loại nhận diện bằng nội dung + khớp đuôi tên (DOCX qua chống zip bomb,
/// không macro). Cùng chủ + cùng nội dung (SHA-256) + cùng buổi ⇒ trả lại bản cũ (bản lỗi được xếp hàng xử lý lại). Việc
/// trích văn bản/embedding chạy nền; trả ngay tài liệu ở trạng thái <c>Pending</c>. Luồng <paramref name="Content"/> thuộc bên gọi.
/// </summary>
public sealed record UploadDocumentCommand(
    Stream? Content,
    string? FileName,
    long Length,
    Guid? BookingId,
    string? Title
) : ICommand<Result<LearningDocumentDto>>;

public sealed partial class UploadDocumentCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    DocumentAccess access,
    IFileStorage storage,
    IUnitOfWork unitOfWork,
    IDocumentUserLock userLock,
    AiSettings settings,
    TimeProvider time,
    ILogger<UploadDocumentCommandHandler> logger
) : ICommandHandler<UploadDocumentCommand, Result<LearningDocumentDto>>
{
    public const string StorageCategory = "ai-documents";

    public async ValueTask<Result<LearningDocumentDto>> Handle(
        UploadDocumentCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (command.Content is null)
        {
            return AiErrors.DocumentFileRequired;
        }

        if (command.Length <= 0)
        {
            return AiErrors.DocumentEmpty;
        }

        if (command.Length > settings.Documents.MaxBytes)
        {
            return AiErrors.DocumentTooLarge(settings.Documents.MaxBytes);
        }

        if (command.Title is { } t && t.Trim().Length > LearningDocument.TitleMaxLength)
        {
            return AiErrors.DocumentTitleRequired;
        }

        if (
            command.BookingId is { } bookingId
            && !await access.IsActiveBookingMemberAsync(userId, bookingId, cancellationToken)
        )
        {
            // Chống IDOR: buổi của người khác nhận 404 như không tồn tại.
            return BookingErrors.NotFound;
        }

        // Đọc tối đa MaxBytes+1 vào bộ nhớ: không tin Content-Length do client khai.
        await using var buffer = new MemoryStream();
        await CopyLimitedAsync(
            command.Content,
            buffer,
            settings.Documents.MaxBytes,
            cancellationToken
        );
        if (buffer.Length > settings.Documents.MaxBytes)
        {
            return AiErrors.DocumentTooLarge(settings.Documents.MaxBytes);
        }

        if (buffer.Length == 0)
        {
            return AiErrors.DocumentEmpty;
        }

        var kind = await DocumentSignature.DetectAsync(buffer, command.FileName, cancellationToken);
        if (kind is null)
        {
            return AiErrors.DocumentInvalidType;
        }

        var sha = Convert.ToHexStringLower(
            SHA256.HashData(buffer.GetBuffer().AsSpan(0, (int)buffer.Length))
        );
        var now = time.GetUtcNow();
        var title = ResolveTitle(command.Title, command.FileName);
        string? savedKey = null;
        try
        {
            // Khoá theo người dùng trong giao dịch: kiểm trùng + hạn mức + INSERT của cùng một người chạy tuần tự (T4/L3).
            return await unitOfWork.ExecuteInTransactionAsync<Result<LearningDocumentDto>>(
                async ct =>
                {
                    await userLock.LockAsync(userId, ct);
                    var existing = await FindExistingAsync(userId, sha, command.BookingId, ct);
                    if (existing is not null)
                    {
                        if (existing.Status == DocumentStatus.Failed)
                        {
                            existing.Requeue(now);
                            await db.SaveChangesAsync(ct);
                        }

                        return DocumentAccess.ToDto(existing, userId, canDelete: true);
                    }

                    var used = await executor.SumAsync(
                        db.LearningDocuments.Where(d => d.OwnerId == userId)
                            .Select(d => d.SizeBytes),
                        ct
                    );
                    if (used + buffer.Length > settings.Documents.PerUserStorageBytes)
                    {
                        return AiErrors.DocumentQuotaExceeded(
                            settings.Documents.PerUserStorageBytes
                        );
                    }

                    if (kind.IsText)
                    {
                        var text = DocumentText.Normalize(
                            await DocumentSignature.ReadTextAsync(buffer, ct)
                        );
                        if (text.Length == 0)
                        {
                            return AiErrors.DocumentEmpty;
                        }

                        if (text.Length > settings.Documents.MaxChars)
                        {
                            return Error.Validation(
                                "ai.document_too_long",
                                Messages.AiDocumentTooLong
                            );
                        }

                        var note = LearningDocument.CreateNote(
                            userId,
                            command.BookingId,
                            title,
                            text,
                            sha,
                            now,
                            command.FileName,
                            settings.Documents.MaxChars
                        );
                        db.Add(note);
                        await db.SaveChangesAsync(ct);
                        return DocumentAccess.ToDto(note, userId, canDelete: true);
                    }

                    savedKey = await storage.SaveAsync(StorageCategory, buffer, kind.Extension, ct);
                    var document = LearningDocument.UploadFile(
                        userId,
                        command.BookingId,
                        kind.Kind,
                        title,
                        Path.GetFileName(command.FileName!.Trim()),
                        kind.ContentType,
                        buffer.Length,
                        sha,
                        savedKey,
                        now
                    );
                    db.Add(document);
                    await db.SaveChangesAsync(ct);
                    return DocumentAccess.ToDto(document, userId, canDelete: true);
                },
                cancellationToken
            );
        }
        catch (UniqueConstraintViolationException)
        {
            // Chốt cuối: unique (owner, booking, sha256) bị vi phạm ⇒ tiến trình khác vừa commit cùng nội dung. Xoá tệp vừa
            // lưu và trả bản đã có.
            await DeleteFileAsync(savedKey);
            var winner = await FindExistingAsync(userId, sha, command.BookingId, cancellationToken);
            if (winner is null)
            {
                throw;
            }

            return DocumentAccess.ToDto(winner, userId, canDelete: true);
        }
        catch (DomainException)
        {
            await DeleteFileAsync(savedKey);
            return AiErrors.DocumentTitleRequired;
        }
        catch
        {
            await DeleteFileAsync(savedKey);
            throw;
        }
    }

    private Task<LearningDocument?> FindExistingAsync(
        Guid userId,
        string sha,
        Guid? bookingId,
        CancellationToken cancellationToken
    ) =>
        executor.FirstOrDefaultAsync(
            db.LearningDocuments.Where(d =>
                d.OwnerId == userId && d.Sha256 == sha && d.BookingId == bookingId
            ),
            cancellationToken
        );

    private static string ResolveTitle(string? title, string? fileName)
    {
        var chosen = string.IsNullOrWhiteSpace(title)
            ? Path.GetFileNameWithoutExtension(fileName ?? string.Empty)
            : title;
        chosen = chosen.Trim();
        if (chosen.Length == 0)
        {
            chosen = Messages.AiDocumentDefaultTitle;
        }

        return chosen.Length > LearningDocument.TitleMaxLength
            ? chosen[..LearningDocument.TitleMaxLength]
            : chosen;
    }

    private static async Task CopyLimitedAsync(
        Stream source,
        Stream destination,
        long maxBytes,
        CancellationToken cancellationToken
    )
    {
        var chunk = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
        {
            total += read;
            await destination.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            if (total > maxBytes)
            {
                return;
            }
        }
    }

    private async Task DeleteFileAsync(string? key)
    {
        if (key is null)
        {
            return;
        }

        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
#pragma warning disable CA1031 // Dọn dẹp best-effort: không để lỗi xoá file che lỗi gốc.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogCleanupFailed(logger, ex.GetType().Name);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không xoá được tệp tài liệu mồ côi ({ExceptionType})"
    )]
    private static partial void LogCleanupFailed(ILogger logger, string exceptionType);
}

/// <summary>Tạo ghi chú học tập (văn bản thuần/Markdown) làm nguồn RAG; xử lý nền như tệp tải lên.</summary>
public sealed record CreateNoteCommand(string? Title, string? Text, Guid? BookingId)
    : ICommand<Result<LearningDocumentDto>>;

public sealed class CreateNoteCommandValidator : AbstractValidator<CreateNoteCommand>
{
    public CreateNoteCommandValidator()
    {
        RuleFor(x => x.Title)
            .Must(t =>
                !string.IsNullOrWhiteSpace(t) && t.Trim().Length <= LearningDocument.TitleMaxLength
            )
            .WithMessage(Messages.AiDocumentTitleRequired);
        RuleFor(x => x.Text)
            .Must(t => !string.IsNullOrWhiteSpace(t) && t.Length <= LearningDocument.NoteMaxChars)
            .WithMessage(AiText.Format(Messages.AiNoteRequired, LearningDocument.NoteMaxChars));
    }
}

public sealed class CreateNoteCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    DocumentAccess access,
    IUnitOfWork unitOfWork,
    IDocumentUserLock userLock,
    AiSettings settings,
    TimeProvider time
) : ICommandHandler<CreateNoteCommand, Result<LearningDocumentDto>>
{
    public async ValueTask<Result<LearningDocumentDto>> Handle(
        CreateNoteCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (
            command.BookingId is { } bookingId
            && !await access.IsActiveBookingMemberAsync(userId, bookingId, cancellationToken)
        )
        {
            return BookingErrors.NotFound;
        }

        var text = DocumentText.Normalize(command.Text);
        if (text.Length == 0)
        {
            return AiErrors.DocumentEmpty;
        }

        var sha = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        var now = time.GetUtcNow();
        Task<LearningDocument?> FindAsync(CancellationToken ct) =>
            executor.FirstOrDefaultAsync(
                db.LearningDocuments.Where(d =>
                    d.OwnerId == userId && d.Sha256 == sha && d.BookingId == command.BookingId
                ),
                ct
            );

        try
        {
            // Khoá theo người dùng: kiểm trùng + hạn mức + INSERT tuần tự (T4/L3).
            return await unitOfWork.ExecuteInTransactionAsync<Result<LearningDocumentDto>>(
                async ct =>
                {
                    await userLock.LockAsync(userId, ct);
                    var existing = await FindAsync(ct);
                    if (existing is not null)
                    {
                        return DocumentAccess.ToDto(existing, userId, canDelete: true);
                    }

                    var used = await executor.SumAsync(
                        db.LearningDocuments.Where(d => d.OwnerId == userId)
                            .Select(d => d.SizeBytes),
                        ct
                    );
                    if (
                        used + Encoding.UTF8.GetByteCount(text)
                        > settings.Documents.PerUserStorageBytes
                    )
                    {
                        return AiErrors.DocumentQuotaExceeded(
                            settings.Documents.PerUserStorageBytes
                        );
                    }

                    var note = LearningDocument.CreateNote(
                        userId,
                        command.BookingId,
                        command.Title!,
                        text,
                        sha,
                        now
                    );
                    db.Add(note);
                    await db.SaveChangesAsync(ct);
                    return DocumentAccess.ToDto(note, userId, canDelete: true);
                },
                cancellationToken
            );
        }
        catch (UniqueConstraintViolationException)
        {
            // Chốt cuối: bản trùng vừa được tiến trình khác commit ⇒ trả bản đó.
            var winner = await FindAsync(cancellationToken);
            if (winner is null)
            {
                throw;
            }

            return DocumentAccess.ToDto(winner, userId, canDelete: true);
        }
        catch (DomainException)
        {
            return AiErrors.DocumentTitleRequired;
        }
    }
}

/// <summary>Tài liệu tôi đọc được (của tôi hoặc của buổi học tôi tham gia), mới nhất trước; <c>bookingId</c> lọc theo buổi.</summary>
public sealed record ListDocumentsQuery(
    Guid? BookingId,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<LearningDocumentDto>>>;

public sealed class ListDocumentsQueryHandler(
    ICurrentUser currentUser,
    IQueryExecutor executor,
    DocumentAccess access
) : IQueryHandler<ListDocumentsQuery, Result<PagedResult<LearningDocumentDto>>>
{
    public async ValueTask<Result<PagedResult<LearningDocumentDto>>> Handle(
        ListDocumentsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var readable = access.Readable(userId);
        if (query.BookingId is { } bookingId)
        {
            readable = readable.Where(d => d.BookingId == bookingId);
        }

        var page = await readable
            .OrderByDescending(d => d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
        var ids = page.Items.Select(d => d.Id).ToList();
        var deletable = (
            await executor.ToListAsync(
                access.Deletable(userId).Where(d => ids.Contains(d.Id)).Select(d => d.Id),
                cancellationToken
            )
        ).ToHashSet();
        return new PagedResult<LearningDocumentDto>(
            page.Items.Select(d => DocumentAccess.ToDto(d, userId, deletable.Contains(d.Id)))
                .ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }
}

/// <summary>Một tài liệu tôi đọc được; người khác nhận 404 <c>ai.document_not_found</c>.</summary>
public sealed record GetDocumentQuery(Guid Id) : IQuery<Result<LearningDocumentDto>>;

public sealed class GetDocumentQueryHandler(
    ICurrentUser currentUser,
    IQueryExecutor executor,
    DocumentAccess access
) : IQueryHandler<GetDocumentQuery, Result<LearningDocumentDto>>
{
    public async ValueTask<Result<LearningDocumentDto>> Handle(
        GetDocumentQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var document = await executor.FirstOrDefaultAsync(
            access.Readable(userId).Where(d => d.Id == query.Id),
            cancellationToken
        );
        if (document is null)
        {
            return AiErrors.DocumentNotFound;
        }

        var canDelete = await executor.AnyAsync(
            access.Deletable(userId).Where(d => d.Id == query.Id),
            cancellationToken
        );
        return DocumentAccess.ToDto(document, userId, canDelete);
    }
}

/// <summary>Mở một đoạn được trích dẫn (<c>[n]</c>). Đoạn của tài liệu tôi không đọc được ⇒ 404.</summary>
public sealed record GetDocumentChunkQuery(Guid DocumentId, Guid ChunkId)
    : IQuery<Result<DocumentChunkDto>>;

public sealed class GetDocumentChunkQueryHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    DocumentAccess access
) : IQueryHandler<GetDocumentChunkQuery, Result<DocumentChunkDto>>
{
    public async ValueTask<Result<DocumentChunkDto>> Handle(
        GetDocumentChunkQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var chunk = await executor.FirstOrDefaultAsync(
            from c in db.DocumentChunks
            join d in access.Readable(userId) on c.DocumentId equals d.Id
            where c.Id == query.ChunkId && c.DocumentId == query.DocumentId
            select new DocumentChunkDto(
                c.Id,
                c.DocumentId,
                d.Title,
                c.Ordinal,
                c.Page,
                c.Section,
                c.Content
            ),
            cancellationToken
        );
        return chunk is null ? AiErrors.DocumentNotFound : chunk;
    }
}

/// <summary>Tải tệp gốc (tôi đọc được tài liệu). Ghi chú trả dạng văn bản. Luôn tải về, kèm sandbox + nosniff.</summary>
public sealed record GetDocumentFileQuery(Guid Id) : IQuery<Result<DocumentFile>>;

public sealed class GetDocumentFileQueryHandler(
    ICurrentUser currentUser,
    IQueryExecutor executor,
    DocumentAccess access,
    IFileStorage storage
) : IQueryHandler<GetDocumentFileQuery, Result<DocumentFile>>
{
    public async ValueTask<Result<DocumentFile>> Handle(
        GetDocumentFileQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var document = await executor.FirstOrDefaultAsync(
            access
                .Readable(userId)
                .Where(d => d.Id == query.Id)
                .Select(d => new
                {
                    d.Kind,
                    d.Title,
                    d.FileName,
                    d.ContentType,
                    d.StorageKey,
                    d.NoteText,
                }),
            cancellationToken
        );
        if (document is null)
        {
            return AiErrors.DocumentNotFound;
        }

        if (document.Kind == DocumentKind.Note)
        {
            var bytes = Encoding.UTF8.GetBytes(document.NoteText ?? string.Empty);
            return new DocumentFile(
                new MemoryStream(bytes),
                "text/plain; charset=utf-8",
                document.FileName ?? document.Title + ".txt"
            );
        }

        var stream = await storage.OpenReadAsync(document.StorageKey!, cancellationToken);
        return stream is null
            ? AiErrors.DocumentFileMissing
            : new DocumentFile(stream, document.ContentType!, document.FileName ?? document.Title);
    }
}

/// <summary>
/// Xoá tài liệu: xoá cả đoạn (khoá ngoại cascade) và tệp. Chỉ người tải hoặc gia sư của buổi học gắn kèm; người khác 404.
/// </summary>
public sealed record DeleteDocumentCommand(Guid Id) : ICommand<Result>;

public sealed partial class DeleteDocumentCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    DocumentAccess access,
    IFileStorage storage,
    ILogger<DeleteDocumentCommandHandler> logger
) : ICommandHandler<DeleteDocumentCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteDocumentCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var document = await executor.FirstOrDefaultAsync(
            access.Deletable(userId).Where(d => d.Id == command.Id),
            cancellationToken
        );
        if (document is null)
        {
            return AiErrors.DocumentNotFound;
        }

        var key = document.StorageKey;
        db.Remove(document);
        await db.SaveChangesAsync(cancellationToken);
        if (key is not null)
        {
            try
            {
                await storage.DeleteAsync(key, CancellationToken.None);
            }
#pragma warning disable CA1031 // Bản ghi đã xoá; lỗi xoá file chỉ ghi log.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogFileDeleteFailed(logger, ex.GetType().Name);
            }
        }

        return Result.Success();
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không xoá được tệp của tài liệu đã xoá ({ExceptionType})"
    )]
    private static partial void LogFileDeleteFailed(ILogger logger, string exceptionType);
}
