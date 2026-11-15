using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Chat.Common;

/// <summary>
/// Đọc hội thoại của một người dùng kèm đối phương, tin cuối, số tin chưa đọc (tin của đối phương gửi sau mốc đã đọc),
/// sắp theo thời điểm tin cuối (chưa có tin thì theo lúc tạo), mới nhất trước.
/// </summary>
public sealed class ConversationReader(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users
)
{
    public async Task<PagedResult<ConversationDto>> PageAsync(
        Guid userId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(page);
        var query = Rows(userId)
            .OrderByDescending(r => r.LastMessageAt ?? r.CreatedAt)
            .ThenByDescending(r => r.Id);
        var total = await executor.CountAsync(query, cancellationToken);
        var rows =
            total == 0
                ? []
                : await executor.ToListAsync(
                    query.Skip(page.Skip).Take(page.PageSize),
                    cancellationToken
                );
        return new PagedResult<ConversationDto>(
            await MapAsync(userId, rows, cancellationToken),
            page.Page,
            page.PageSize,
            total
        );
    }

    public async Task<ConversationDto?> GetAsync(
        Guid userId,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        var rows = await executor.ToListAsync(
            Rows(userId).Where(r => r.Id == conversationId),
            cancellationToken
        );
        var mapped = await MapAsync(userId, rows, cancellationToken);
        return mapped.Count == 0 ? null : mapped[0];
    }

    private IQueryable<ConversationRow> Rows(Guid userId) =>
        from p in db.ConversationParticipants
        where p.UserId == userId
        join c in db.Conversations on p.ConversationId equals c.Id
        select new ConversationRow
        {
            Id = c.Id,
            StudentId = c.StudentId,
            TutorId = c.TutorId,
            CreatedAt = c.CreatedAt,
            LastMessageAt = c.LastMessageAt,
            UnreadCount = db.Messages.Count(m =>
                m.ConversationId == c.Id
                && m.SenderId != userId
                && (p.LastReadAt == null || m.SentAt > p.LastReadAt)
            ),
            Last = db
                .Messages.Where(m => m.ConversationId == c.Id)
                .OrderByDescending(m => m.SentAt)
                .ThenByDescending(m => m.Id)
                .Select(m => new LastMessageRow
                {
                    Id = m.Id,
                    SenderId = m.SenderId,
                    Type = m.Type,
                    Content = m.Content,
                    SentAt = m.SentAt,
                })
                .FirstOrDefault(),
        };

    private async Task<IReadOnlyList<ConversationDto>> MapAsync(
        Guid userId,
        List<ConversationRow> rows,
        CancellationToken cancellationToken
    )
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var counterpartIds = rows.Select(r => r.StudentId == userId ? r.TutorId : r.StudentId)
            .Distinct()
            .ToList();
        var names = await users.GetByIdsAsync(counterpartIds, cancellationToken);
        var tutorUserIds = rows.Select(r => r.TutorId).Distinct().ToList();
        var profiles = (
            await executor.ToListAsync(
                db.TutorProfiles.Where(p => tutorUserIds.Contains(p.UserId))
                    .Select(p => new { p.UserId, p.Id }),
                cancellationToken
            )
        ).ToDictionary(p => p.UserId, p => p.Id);

        return rows.Select(r =>
            {
                var isStudent = r.StudentId == userId;
                var otherId = isStudent ? r.TutorId : r.StudentId;
                var avatarKey = names.TryGetValue(otherId, out var other) ? other.AvatarKey : null;
                var counterpart = new ConversationCounterpartDto(
                    otherId,
                    names.TryGetValue(otherId, out var user) ? user.FullName : string.Empty,
                    isStudent ? Roles.Tutor : Roles.Student,
                    isStudent && profiles.TryGetValue(otherId, out var profileId)
                        ? profileId
                        : null,
                    avatarKey is null ? null
                        : isStudent && profiles.TryGetValue(otherId, out var pid)
                            ? AvatarUrls.ForTutor(pid, avatarKey)
                        : AvatarUrls.ForUser(otherId, avatarKey)
                );
                var last = r.Last is null
                    ? null
                    : new LastMessageDto(
                        r.Last.Id,
                        r.Last.SenderId,
                        r.Last.Type,
                        Preview(r.Last.Content),
                        r.Last.SentAt
                    );
                return new ConversationDto(
                    r.Id,
                    counterpart,
                    last,
                    r.UnreadCount,
                    r.LastMessageAt,
                    r.CreatedAt
                );
            })
            .ToList();
    }

    /// <summary>Rút gọn nội dung tin cuối (không cắt đôi cặp surrogate).</summary>
    public static string? Preview(string? content)
    {
        if (content is null || content.Length <= ConversationDto.PreviewLength)
        {
            return content;
        }

        var length = ConversationDto.PreviewLength;
        if (char.IsHighSurrogate(content[length - 1]))
        {
            length--;
        }

        return content[..length] + "…";
    }

    private sealed class ConversationRow
    {
        public Guid Id { get; init; }

        public Guid StudentId { get; init; }

        public Guid TutorId { get; init; }

        public DateTimeOffset CreatedAt { get; init; }

        public DateTimeOffset? LastMessageAt { get; init; }

        public int UnreadCount { get; init; }

        public LastMessageRow? Last { get; init; }
    }

    private sealed class LastMessageRow
    {
        public Guid Id { get; init; }

        public Guid SenderId { get; init; }

        public MessageType Type { get; init; }

        public string? Content { get; init; }

        public DateTimeOffset SentAt { get; init; }
    }
}
