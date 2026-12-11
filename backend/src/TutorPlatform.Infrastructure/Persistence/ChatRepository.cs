using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Chat.Abstractions;
using TutorPlatform.Domain.Chat;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// <see cref="IChatRepository"/> bằng EF Core: hội thoại kèm thành viên (theo dõi thay đổi); lịch sử theo so sánh hàng
/// PostgreSQL <c>(sent_at, id) &lt; (@sentAt, @id)</c> — khớp index <c>(conversation_id, sent_at desc, id desc)</c>, ổn định
/// cả khi nhiều tin cùng thời điểm (id UUID v7 làm khoá phụ). Mốc thời gian (tin mới nhất, đã đọc) cập nhật bằng UPDATE có
/// điều kiện "chỉ tiến" để ghi đồng thời không làm mốc lùi.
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
                m.ClientMessageId
            )
        ).ToListAsync(cancellationToken);
    }

    public async Task<bool> AdvanceLastMessageAtAsync(
        Guid conversationId,
        DateTimeOffset sentAt,
        CancellationToken cancellationToken = default
    )
    {
        var utc = sentAt.ToUniversalTime();
        // Aggregate đang được theo dõi (PostMessage đã đổi LastMessageAt trong bộ nhớ): không để SaveChanges ghi đè giá trị
        // này bằng UPDATE vô điều kiện.
        foreach (
            var entry in db
                .ChangeTracker.Entries<Conversation>()
                .Where(e => e.Entity.Id == conversationId)
        )
        {
            entry.Property(c => c.LastMessageAt).IsModified = false;
        }

        var rows = await db
            .Conversations.Where(c =>
                c.Id == conversationId && (c.LastMessageAt == null || c.LastMessageAt < utc)
            )
            .ExecuteUpdateAsync(
                s => s.SetProperty(c => c.LastMessageAt, utc).SetProperty(c => c.UpdatedAt, utc),
                cancellationToken
            );
        return rows > 0;
    }

    public async Task<bool> AdvanceLastReadAtAsync(
        Guid conversationId,
        Guid userId,
        DateTimeOffset readUpTo,
        CancellationToken cancellationToken = default
    )
    {
        var utc = readUpTo.ToUniversalTime();
        var rows = await db
            .ConversationParticipants.Where(p =>
                p.ConversationId == conversationId
                && p.UserId == userId
                && (p.LastReadAt == null || p.LastReadAt < utc)
            )
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.LastReadAt, utc), cancellationToken);
        return rows > 0;
    }
}

/// <summary>Dựng <see cref="ChatSettings"/> từ mục cấu hình <c>Chat</c>.</summary>
internal static class ChatSettingsFactory
{
    public const string Section = "Chat";

    public static ChatSettings Create(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var section = configuration.GetSection(Section);
        try
        {
            return new ChatSettings(
                section.GetValue("MessagePermitLimit", ChatSettings.DefaultMessagePermitLimit),
                section.GetValue("MessageWindowSeconds", ChatSettings.DefaultMessageWindowSeconds),
                section.GetValue(
                    "OrphanAttachmentHours",
                    ChatSettings.DefaultOrphanAttachmentHours
                ),
                section.GetValue("ReadPermitLimit", ChatSettings.DefaultReadPermitLimit),
                section.GetValue("ReadWindowSeconds", ChatSettings.DefaultReadWindowSeconds),
                section.GetValue(
                    "TypingIntervalSeconds",
                    ChatSettings.DefaultTypingIntervalSeconds
                ),
                section.GetValue(
                    "PendingAttachmentQuotaMegabytes",
                    ChatSettings.DefaultPendingAttachmentQuotaMegabytes
                ),
                section.GetValue(
                    "DailyAttachmentQuotaMegabytes",
                    ChatSettings.DefaultDailyAttachmentQuotaMegabytes
                )
            );
        }
        catch (ArgumentOutOfRangeException ex)
        {
            throw new InvalidOperationException(
                "Cấu hình Chat:* (MessagePermitLimit, MessageWindowSeconds, OrphanAttachmentHours, ReadPermitLimit, "
                    + "ReadWindowSeconds, TypingIntervalSeconds, PendingAttachmentQuotaMegabytes, "
                    + "DailyAttachmentQuotaMegabytes) phải ≥ 1.",
                ex
            );
        }
    }
}
