using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Chat.Abstractions;
using TutorPlatform.Domain.Chat;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// <see cref="IChatRepository"/> bằng EF Core: hội thoại kèm thành viên (theo dõi thay đổi); lịch sử theo so sánh hàng
/// PostgreSQL <c>(sent_at, id) &lt; (@sentAt, @id)</c> — khớp index <c>(conversation_id, sent_at desc, id desc)</c>, ổn định
/// cả khi nhiều tin cùng thời điểm (id UUID v7 làm khoá phụ).
/// </summary>
public sealed class ChatRepository(AppDbContext db) : IChatRepository
{
    public Task<Conversation?> GetConversationAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) =>
        db
            .Conversations.Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<MessageDto>> GetMessagesAsync(
        Guid conversationId,
        MessageCursor? before,
        int take,
        CancellationToken cancellationToken = default
    )
    {
        var messages = db.Messages.AsNoTracking().Where(m => m.ConversationId == conversationId);
        if (before is not null)
        {
            var sentAt = before.SentAt;
            var id = before.Id;
            messages = messages.Where(m =>
                EF.Functions.LessThan(
                    ValueTuple.Create(m.SentAt, m.Id),
                    ValueTuple.Create(sentAt, id)
                )
            );
        }

        return await (
            from m in messages
                .OrderByDescending(m => m.SentAt)
                .ThenByDescending(m => m.Id)
                .Take(take)
            join a in db.ChatAttachments on m.AttachmentId equals a.Id into attachments
            from a in attachments.DefaultIfEmpty()
            orderby m.SentAt descending, m.Id descending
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
                null
            )
        ).ToListAsync(cancellationToken);
    }
}

/// <summary>Dựng <see cref="ChatSettings"/> từ mục cấu hình <c>Chat</c>.</summary>
internal static class ChatSettingsFactory
{
    public const string MessagePermitLimitKey = "Chat:MessagePermitLimit";
    public const string MessageWindowSecondsKey = "Chat:MessageWindowSeconds";
    public const string OrphanAttachmentHoursKey = "Chat:OrphanAttachmentHours";

    public static ChatSettings Create(IConfiguration configuration)
    {
        try
        {
            return new ChatSettings(
                configuration.GetValue(
                    MessagePermitLimitKey,
                    ChatSettings.DefaultMessagePermitLimit
                ),
                configuration.GetValue(
                    MessageWindowSecondsKey,
                    ChatSettings.DefaultMessageWindowSeconds
                ),
                configuration.GetValue(
                    OrphanAttachmentHoursKey,
                    ChatSettings.DefaultOrphanAttachmentHours
                )
            );
        }
        catch (ArgumentOutOfRangeException ex)
        {
            throw new InvalidOperationException(
                "Cấu hình Chat:MessagePermitLimit, Chat:MessageWindowSeconds, Chat:OrphanAttachmentHours phải ≥ 1.",
                ex
            );
        }
    }
}
