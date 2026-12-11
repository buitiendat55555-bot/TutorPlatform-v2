using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Chat.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Chat;

/// <summary>
/// Lịch sử tin nhắn theo con trỏ (R2): tối đa <paramref name="Limit"/> tin (1–<see cref="MaxLimit"/>, mặc định
/// <see cref="DefaultLimit"/>), mới nhất trước, cũ hơn tin <paramref name="Before"/> (cùng hội thoại). Sắp theo
/// (sent_at, id) nên tin mới chen vào không làm trùng/mất tin ở các trang cũ hơn.
/// </summary>
public sealed record ListMessagesQuery(
    Guid ConversationId,
    Guid? Before,
    int Limit = ListMessagesQuery.DefaultLimit
) : IQuery<Result<MessagePageDto>>
{
    public const int DefaultLimit = 30;
    public const int MaxLimit = 100;
}

public sealed class ListMessagesQueryValidator : AbstractValidator<ListMessagesQuery>
{
    public ListMessagesQueryValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, ListMessagesQuery.MaxLimit)
            .WithMessage(ChatText.Format(Messages.ChatLimitRange, ListMessagesQuery.MaxLimit));
    }
}

public sealed class ListMessagesQueryHandler(
    IChatRepository chats,
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<ListMessagesQuery, Result<MessagePageDto>>
{
    public async ValueTask<Result<MessagePageDto>> Handle(
        ListMessagesQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var conversation = await chats.GetConversationAsync(
            query.ConversationId,
            cancellationToken
        );
        if (conversation is null || !conversation.IsParticipant(userId))
        {
            return ChatErrors.ConversationNotFound;
        }

        MessageCursor? cursor = null;
        if (query.Before is { } beforeId)
        {
            cursor = await executor.FirstOrDefaultAsync(
                db.Messages.Where(m => m.Id == beforeId && m.ConversationId == conversation.Id)
                    .Select(m => new MessageCursor(m.SentAt, m.Id)),
                cancellationToken
            );
            if (cursor is null)
            {
                return ChatErrors.InvalidCursor;
            }
        }

        var rows = await chats.GetMessagesAsync(
            conversation.Id,
            cursor,
            query.Limit + 1,
            cancellationToken
        );
        var hasMore = rows.Count > query.Limit;
        var items = hasMore ? rows.Take(query.Limit).ToList() : rows;
        return new MessagePageDto(items, hasMore, hasMore ? items[^1].Id : null);
    }
}

/// <summary>
/// Gửi tin (R3) — dùng chung cho REST <c>POST /api/conversations/{id}/messages</c> và hub <c>SendMessage</c>. Giới hạn
/// tần suất theo người dùng (<see cref="ChatMessageRateLimiter"/>, 429). Tin <c>Text</c> cần nội dung; <c>Image</c>/<c>File</c>
/// cần đính kèm do chính người gửi tải lên trong hội thoại này, chưa dùng (ảnh phải là tệp ảnh). Sau khi lưu, sự kiện
/// <c>MessageReceived</c> đẩy tới mọi kết nối của <b>cả hai</b> thành viên (kể cả thiết bị khác của người gửi). Không log nội
/// dung tin.
/// </summary>
public sealed record SendMessageCommand(
    Guid ConversationId,
    MessageType? Type,
    string? Content,
    Guid? AttachmentId,
    string? ClientMessageId
) : ICommand<Result<MessageDto>>
{
    public const int ClientMessageIdMaxLength = Message.ClientMessageIdMaxLength;
}

public sealed class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.Type)
            .Must(t => t is { } type && Enum.IsDefined(type))
            .WithMessage(Messages.ChatMessageTypeRequired);
        RuleFor(x => x.Content)
            .MaximumLength(Message.ContentMaxLength)
            .WithMessage(ChatText.Format(Messages.ChatContentTooLong, Message.ContentMaxLength));
        RuleFor(x => x.ClientMessageId)
            .MaximumLength(SendMessageCommand.ClientMessageIdMaxLength)
            .WithMessage(
                ChatText.Format(
                    Messages.ChatClientMessageIdTooLong,
                    SendMessageCommand.ClientMessageIdMaxLength
                )
            );
    }
}

public sealed class SendMessageCommandHandler(
    IChatRepository chats,
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    ChatMessageRateLimiter rateLimiter,
    IRealtimePublisher realtime,
    TimeProvider time,
    IPresenceTracker presence,
    IUserDirectory users,
    INotificationService notifications,
    IUnitOfWork unitOfWork
) : ICommandHandler<SendMessageCommand, Result<MessageDto>>
{
    public async ValueTask<Result<MessageDto>> Handle(
        SendMessageCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (!rateLimiter.TryAcquire(userId))
        {
            return ChatErrors.RateLimited;
        }

        var conversation = await chats.GetConversationAsync(
            command.ConversationId,
            cancellationToken
        );
        if (conversation is null || !conversation.IsParticipant(userId))
        {
            return ChatErrors.ConversationNotFound;
        }

        // Gửi lại sau lỗi mơ hồ (Đợt 10): tin cùng mã client đã lưu ⇒ trả đúng tin đó, không lưu bản thứ hai.
        if (
            await FindExistingAsync(
                conversation.Id,
                userId,
                command.ClientMessageId,
                cancellationToken
            ) is
            { } existing
        )
        {
            return existing;
        }

        ChatAttachment? attachment = null;
        if (command.AttachmentId is { } attachmentId)
        {
            // Tìm theo cả hội thoại: đính kèm của hội thoại khác coi như không hợp lệ (không lộ sự tồn tại).
            attachment = await executor.FirstOrDefaultAsync(
                db.ChatAttachments.Where(a =>
                    a.Id == attachmentId && a.ConversationId == conversation.Id
                ),
                cancellationToken
            );
            if (attachment is null)
            {
                return ChatErrors.InvalidAttachment;
            }
        }

        Message message;
        try
        {
            message = conversation.PostMessage(
                userId,
                command.Type!.Value,
                command.Content,
                attachment,
                time.GetUtcNow(),
                command.ClientMessageId
            );
        }
        catch (DomainException ex)
        {
            return ChatErrors.FromDomain(ex);
        }

        var dto = new MessageDto(
            message.Id,
            conversation.Id,
            userId,
            message.Type,
            message.Content,
            attachment is null
                ? null
                : new ChatAttachmentDto(
                    attachment.Id,
                    attachment.FileName,
                    attachment.ContentType,
                    attachment.SizeBytes,
                    attachment.IsImage
                ),
            message.SentAt,
            command.ClientMessageId
        );
        var recipientId = conversation.OtherParticipant(userId);
        try
        {
            return await unitOfWork.ExecuteInTransactionAsync<Result<MessageDto>>(
                async ct =>
                {
                    // Mốc tin mới nhất: UPDATE có điều kiện (không lùi khi hai bên gửi đồng thời), khoá dòng hội thoại.
                    await chats.AdvanceLastMessageAtAsync(conversation.Id, message.SentAt, ct);
                    db.Add(message);
                    // Xếp hàng trước khi lưu: chỉ gửi khi giao dịch commit (R2).
                    realtime.ToUsers(
                        [conversation.StudentId, conversation.TutorId],
                        RealtimeEvents.MessageReceived,
                        dto
                    );
                    await NotifyIfOfflineAsync(recipientId, userId, message, attachment, ct);
                    await db.SaveChangesAsync(ct);
                    return dto;
                },
                cancellationToken
            );
        }
        catch (UniqueConstraintViolationException)
        {
            // Hai lần gửi cùng mã client chạy song song ⇒ trả tin của lần thắng; còn lại: hai tin dùng cùng một đính kèm.
            return
                await FindExistingAsync(
                    conversation.Id,
                    userId,
                    command.ClientMessageId,
                    CancellationToken.None
                )
                    is { } winner
                && winner.Id != message.Id
                ? winner
                : ChatErrors.InvalidAttachment;
        }
        catch (ConcurrencyConflictException)
        {
            // Đính kèm vừa bị job dọn xoá.
            return ChatErrors.Conflict;
        }
    }

    private async Task<MessageDto?> FindExistingAsync(
        Guid conversationId,
        Guid senderId,
        string? clientMessageId,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(clientMessageId))
        {
            return null;
        }

        return await executor.FirstOrDefaultAsync(
            from m in db.Messages
            where
                m.ConversationId == conversationId
                && m.SenderId == senderId
                && m.ClientMessageId == clientMessageId
            join a in db.ChatAttachments on m.AttachmentId equals a.Id into attachments
            from a in attachments.DefaultIfEmpty()
            select new MessageDto(
                m.Id,
                m.ConversationId,
                m.SenderId,
                m.Type,
                m.Content,
                a == null
                    ? null
                    : new ChatAttachmentDto(
                        a.Id,
                        a.FileName,
                        a.ContentType,
                        a.SizeBytes,
                        a.ContentType.StartsWith("image/")
                    ),
                m.SentAt,
                m.ClientMessageId
            ),
            cancellationToken
        );
    }

    /// <summary>
    /// Thông báo <see cref="NotificationType.NewMessage"/> chỉ khi người nhận KHÔNG có kết nối <c>ChatHub</c> đang mở (đang mở
    /// thì đã nhận <c>MessageReceived</c> — tránh trùng). Gộp theo hội thoại ở <see cref="INotificationService"/>. Lưu cùng
    /// lần lưu tin nhắn.
    /// </summary>
    private async Task NotifyIfOfflineAsync(
        Guid recipientId,
        Guid senderId,
        Message message,
        ChatAttachment? attachment,
        CancellationToken cancellationToken
    )
    {
        if (presence.IsConnected(RealtimeHub.Chat, recipientId))
        {
            return;
        }

        var senderName = await executor.FirstOrDefaultAsync(
            users.Users.Where(u => u.Id == senderId).Select(u => u.FullName),
            cancellationToken
        );
        await notifications.NotifyNewMessageAsync(
            recipientId,
            new NewMessageNotice(
                message.ConversationId,
                message.Id,
                senderName ?? string.Empty,
                message.Type,
                message.Content,
                attachment?.FileName
            ),
            cancellationToken
        );
    }
}

/// <summary>
/// Đánh dấu đã đọc (R7) — REST <c>POST /api/conversations/{id}/read</c> và hub <c>MarkRead</c>: tới tin
/// <paramref name="UpToMessageId"/> (phải thuộc hội thoại, 400) hoặc tới tin mới nhất (<c>MAX(sent_at)</c> của tin trong
/// hội thoại). Giới hạn <see cref="ChatSettings.ReadPermitLimit"/> lần mỗi <see cref="ChatSettings.ReadWindow"/> (429).
/// Mốc không lùi kể cả khi đánh dấu đồng thời (UPDATE có điều kiện); chỉ khi có dòng thay đổi, sự kiện
/// <c>ConversationRead</c> đẩy tới đối phương sau commit.
/// </summary>
public sealed record MarkConversationReadCommand(Guid ConversationId, Guid? UpToMessageId)
    : ICommand<Result<ConversationReadDto>>;

public sealed class MarkConversationReadCommandHandler(
    IChatRepository chats,
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    IRealtimePublisher realtime,
    ChatReadRateLimiter rateLimiter,
    IUnitOfWork unitOfWork
) : ICommandHandler<MarkConversationReadCommand, Result<ConversationReadDto>>
{
    public async ValueTask<Result<ConversationReadDto>> Handle(
        MarkConversationReadCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (!rateLimiter.TryAcquire(userId))
        {
            return ChatErrors.RateLimited;
        }

        var conversation = await chats.GetConversationAsync(
            command.ConversationId,
            cancellationToken
        );
        if (conversation is null || !conversation.IsParticipant(userId))
        {
            return ChatErrors.ConversationNotFound;
        }

        var messages = db.Messages.Where(m => m.ConversationId == conversation.Id);
        DateTimeOffset? readUpTo;
        if (command.UpToMessageId is { } messageId)
        {
            readUpTo = await executor.FirstOrDefaultAsync(
                messages.Where(m => m.Id == messageId).Select(m => (DateTimeOffset?)m.SentAt),
                cancellationToken
            );
            if (readUpTo is null)
            {
                return ChatErrors.MessageNotFound;
            }
        }
        else
        {
            // Không dựa vào conversations.last_message_at (có thể lệch khi gửi đồng thời): lấy MAX(sent_at) thật.
            readUpTo = await executor.FirstOrDefaultAsync(
                messages.OrderByDescending(m => m.SentAt).Select(m => (DateTimeOffset?)m.SentAt),
                cancellationToken
            );
        }

        if (readUpTo is { } upTo)
        {
            var dto = new ConversationReadDto(conversation.Id, userId, upTo.ToUniversalTime());
            var other = conversation.OtherParticipant(userId);
            var advanced = await unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    var changed = await chats.AdvanceLastReadAtAsync(
                        conversation.Id,
                        userId,
                        upTo,
                        ct
                    );
                    if (changed)
                    {
                        // Phát sau commit, chỉ khi mốc thực sự tiến.
                        realtime.ToUser(other, RealtimeEvents.ConversationRead, dto);
                    }

                    return Result<bool>.Success(changed);
                },
                cancellationToken
            );
            if (advanced.Value)
            {
                return dto;
            }
        }

        var current = await executor.FirstOrDefaultAsync(
            db.ConversationParticipants.Where(p =>
                    p.ConversationId == conversation.Id && p.UserId == userId
                )
                .Select(p => p.LastReadAt),
            cancellationToken
        );
        return new ConversationReadDto(conversation.Id, userId, current);
    }
}

/// <summary>Người nhận và nội dung sự kiện <c>TypingChanged</c> (hub gửi ngay, không lưu).</summary>
public sealed record TypingNotice(Guid RecipientId, TypingChangedDto Payload);

/// <summary>
/// Hub <c>Typing</c>: chặn dồn theo (người, hội thoại) bằng <see cref="ChatTypingThrottle"/> TRƯỚC khi truy vấn CSDL — bị
/// chặn ⇒ thành công với <c>null</c> (hub bỏ qua im lặng); được qua ⇒ kiểm thành viên rồi trả người nhận (đối phương). Không
/// lưu, không qua hàng đợi sau commit.
/// </summary>
public sealed record NotifyTypingCommand(Guid ConversationId, bool IsTyping)
    : ICommand<Result<TypingNotice?>>;

public sealed class NotifyTypingCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    ChatTypingThrottle throttle
) : ICommandHandler<NotifyTypingCommand, Result<TypingNotice?>>
{
    public async ValueTask<Result<TypingNotice?>> Handle(
        NotifyTypingCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (!throttle.TryAcquire(userId, command.ConversationId, command.IsTyping))
        {
            return Result<TypingNotice?>.Success(null);
        }

        var pair = await executor.FirstOrDefaultAsync(
            db.Conversations.Where(c =>
                    c.Id == command.ConversationId && (c.StudentId == userId || c.TutorId == userId)
                )
                .Select(c => new { c.StudentId, c.TutorId }),
            cancellationToken
        );
        if (pair is null)
        {
            return ChatErrors.ConversationNotFound;
        }

        var recipient = pair.StudentId == userId ? pair.TutorId : pair.StudentId;
        return new TypingNotice(
            recipient,
            new TypingChangedDto(command.ConversationId, userId, command.IsTyping)
        );
    }
}
