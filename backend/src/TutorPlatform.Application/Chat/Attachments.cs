using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Chat.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Files;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Chat;

/// <summary>
/// Thành viên tải tệp lên hội thoại (R4) trước khi gửi tin <c>Image</c>/<c>File</c>: ≤ 10 MB, trong hạn mức dung lượng
/// của người tải (429 <c>chat.attachment_quota_exceeded</c>), loại nhận diện bằng nội dung
/// (<see cref="ChatFileSignature"/>) và khớp đuôi tên. Luồng <paramref name="Content"/> thuộc bên gọi.
/// </summary>
public sealed record UploadChatAttachmentCommand(
    Guid ConversationId,
    Stream? Content,
    string? FileName,
    long Length
) : ICommand<Result<ChatAttachmentDto>>;

public sealed partial class UploadChatAttachmentCommandHandler(
    IChatRepository chats,
    IAppDbContext db,
    IFileStorage storage,
    ICurrentUser currentUser,
    TimeProvider time,
    ILogger<UploadChatAttachmentCommandHandler> logger,
    IQueryExecutor executor,
    ChatSettings settings
) : ICommandHandler<UploadChatAttachmentCommand, Result<ChatAttachmentDto>>
{
    public const string StorageCategory = "chat";

    public async ValueTask<Result<ChatAttachmentDto>> Handle(
        UploadChatAttachmentCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var conversation = await chats.GetConversationAsync(
            command.ConversationId,
            cancellationToken
        );
        if (conversation is null || !conversation.IsParticipant(userId))
        {
            return ChatErrors.ConversationNotFound;
        }

        if (command.Content is null)
        {
            return ChatErrors.FileRequired;
        }

        if (command.Length <= 0)
        {
            return ChatErrors.FileEmpty;
        }

        if (command.Length > ChatAttachment.MaxFileSizeBytes)
        {
            return ChatErrors.FileTooLarge;
        }

        var now = time.GetUtcNow();
        if (await ExceedsQuotaAsync(userId, command.Length, now, cancellationToken))
        {
            return ChatErrors.AttachmentQuotaExceeded;
        }

        await using var buffered = command.Content.CanSeek ? null : new MemoryStream();
        var content = command.Content;
        if (buffered is not null)
        {
            await command.Content.CopyToAsync(buffered, cancellationToken);
            content = buffered;
        }

        var kind = await ChatFileSignature.DetectAsync(
            content,
            command.FileName,
            cancellationToken
        );
        if (kind is null)
        {
            return ChatErrors.FileInvalidType;
        }

        var key = await storage.SaveAsync(
            StorageCategory,
            content,
            kind.Extension,
            cancellationToken
        );
        try
        {
            var attachment = ChatAttachment.Upload(
                conversation,
                userId,
                key,
                command.FileName,
                kind.ContentType,
                command.Length,
                now
            );
            db.Add(attachment);
            await db.SaveChangesAsync(cancellationToken);
            return ToDto(attachment);
        }
        catch (DomainException ex)
        {
            await DeleteFileAsync(key);
            return ChatErrors.FromDomain(ex);
        }
        catch
        {
            await DeleteFileAsync(key);
            throw;
        }
    }

    /// <summary>
    /// Hạn mức dung lượng của người tải (SQL <c>SUM</c>): tệp chưa gắn tin ≤ <see cref="ChatSettings.PendingAttachmentQuotaBytes"/>
    /// và tổng tải lên 24 giờ gần nhất ≤ <see cref="ChatSettings.DailyAttachmentQuotaBytes"/>, tính cả tệp đang tải. Tệp mồ
    /// côi đã bị job dọn không còn được tính.
    /// </summary>
    private async Task<bool> ExceedsQuotaAsync(
        Guid userId,
        long incoming,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var mine = db.ChatAttachments.Where(a => a.UploaderId == userId);
        var pending = await executor.SumAsync(
            mine.Where(a => a.AttachedAt == null).Select(a => a.SizeBytes),
            cancellationToken
        );
        if (pending + incoming > settings.PendingAttachmentQuotaBytes)
        {
            return true;
        }

        var since = now - TimeSpan.FromDays(1);
        var daily = await executor.SumAsync(
            mine.Where(a => a.UploadedAt >= since).Select(a => a.SizeBytes),
            cancellationToken
        );
        return daily + incoming > settings.DailyAttachmentQuotaBytes;
    }

    public static ChatAttachmentDto ToDto(ChatAttachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        return new ChatAttachmentDto(
            attachment.Id,
            attachment.FileName,
            attachment.ContentType,
            attachment.SizeBytes,
            attachment.IsImage
        );
    }

    private async Task DeleteFileAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
#pragma warning disable CA1031 // Dọn dẹp best-effort: không để lỗi xoá file che lỗi gốc.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogCleanupFailed(logger, ex, key);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không xoá được tệp chat mồ côi {StorageKey}"
    )]
    private static partial void LogCleanupFailed(
        ILogger logger,
        Exception exception,
        string storageKey
    );
}

/// <summary>Tệp đính kèm để tải. Luồng <see cref="Content"/> do bên nhận đóng.</summary>
public sealed record ChatAttachmentFile(
    Stream Content,
    string ContentType,
    string FileName,
    bool IsImage
);

/// <summary>
/// Thành viên hội thoại tải đính kèm. Đính kèm chưa gắn vào tin chỉ người tải lên xem được. Không phải thành viên/không
/// thuộc hội thoại → 404.
/// </summary>
public sealed record GetChatAttachmentFileQuery(Guid ConversationId, Guid AttachmentId)
    : IQuery<Result<ChatAttachmentFile>>;

public sealed class GetChatAttachmentFileQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IFileStorage storage,
    ICurrentUser currentUser
) : IQueryHandler<GetChatAttachmentFileQuery, Result<ChatAttachmentFile>>
{
    public async ValueTask<Result<ChatAttachmentFile>> Handle(
        GetChatAttachmentFileQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var attachment = await executor.FirstOrDefaultAsync(
            from a in db.ChatAttachments
            join c in db.Conversations on a.ConversationId equals c.Id
            where
                a.Id == query.AttachmentId
                && a.ConversationId == query.ConversationId
                && (c.StudentId == userId || c.TutorId == userId)
                && (a.AttachedAt != null || a.UploaderId == userId)
            select new
            {
                a.StorageKey,
                a.ContentType,
                a.FileName,
            },
            cancellationToken
        );
        if (attachment is null)
        {
            return ChatErrors.AttachmentNotFound;
        }

        var stream = await storage.OpenReadAsync(attachment.StorageKey, cancellationToken);
        if (stream is null)
        {
            return ChatErrors.FileMissing;
        }

        return new ChatAttachmentFile(
            stream,
            attachment.ContentType,
            attachment.FileName,
            attachment.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
        );
    }
}

/// <summary>
/// Job dọn đính kèm mồ côi (R4): chưa gắn tin và tải lên trước <see cref="ChatSettings.OrphanAttachmentAge"/> (mặc định 1 giờ), tối
/// đa <paramref name="BatchSize"/> tệp mỗi lần. Mỗi tệp: xoá bản ghi (giao dịch riêng) rồi xoá file; lỗi của một tệp chỉ
/// được log. Trả số tệp đã dọn.
/// </summary>
public sealed record CleanupOrphanChatAttachmentsCommand(int BatchSize = 100) : ICommand<int>;

public sealed partial class CleanupOrphanChatAttachmentsCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    IFileStorage storage,
    ChatSettings settings,
    TimeProvider time,
    ILogger<CleanupOrphanChatAttachmentsCommandHandler> logger
) : ICommandHandler<CleanupOrphanChatAttachmentsCommand, int>
{
    public async ValueTask<int> Handle(
        CleanupOrphanChatAttachmentsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(command.BatchSize);

        var cutoff = time.GetUtcNow() - settings.OrphanAttachmentAge;
        var due = await executor.ToListAsync(
            db.ChatAttachments.Where(a => a.AttachedAt == null && a.UploadedAt < cutoff)
                .OrderBy(a => a.UploadedAt)
                .Select(a => a.Id)
                .Take(command.BatchSize),
            cancellationToken
        );

        var removed = 0;
        foreach (var id in due)
        {
            try
            {
                var key = await RemoveRecordAsync(id, cutoff, cancellationToken);
                if (key is null)
                {
                    continue;
                }

                removed++;
                await storage.DeleteAsync(key, CancellationToken.None);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
#pragma warning disable CA1031 // Một tệp lỗi không chặn cả lô.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogCleanupFailed(logger, ex, id);
            }
        }

        return removed;
    }

    /// <summary>Xoá bản ghi nếu vẫn còn mồ côi; trả khoá file đã xoá hoặc <c>null</c>.</summary>
    private async Task<string?> RemoveRecordAsync(
        Guid id,
        DateTimeOffset cutoff,
        CancellationToken cancellationToken
    )
    {
        var result = await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var attachment = await executor.FirstOrDefaultAsync(
                    db.ChatAttachments.Where(a =>
                        a.Id == id && a.AttachedAt == null && a.UploadedAt < cutoff
                    ),
                    ct
                );
                if (attachment is null)
                {
                    return Result<string?>.Success(null);
                }

                db.Remove(attachment);
                await db.SaveChangesAsync(ct);
                return Result<string?>.Success(attachment.StorageKey);
            },
            cancellationToken
        );
        return result.Value;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không dọn được đính kèm chat mồ côi {AttachmentId}"
    )]
    private static partial void LogCleanupFailed(
        ILogger logger,
        Exception exception,
        Guid attachmentId
    );
}
