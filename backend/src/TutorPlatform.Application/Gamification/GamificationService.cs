using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Gamification;

/// <summary>
/// Cài <see cref="IGamificationService"/>: chèn XP idempotent qua <see cref="IGamificationStore"/>; chỉ khi chèn được mới xét
/// huy hiệu từ số liệu đếm trên <c>xp_events</c> (dữ liệu thật) rồi chèn huy hiệu mới (cũng idempotent) và thông báo.
/// </summary>
public sealed class GamificationService(
    IGamificationStore store,
    IAppDbContext db,
    IQueryExecutor executor,
    INotificationService notifications,
    TimeProvider time
) : IGamificationService
{
    public Task<bool> AwardAsync(
        Guid userId,
        XpKind kind,
        Guid? refId,
        CancellationToken cancellationToken = default
    ) => AwardAsync(userId, kind, refId, new XpContext(), cancellationToken);

    public async Task<bool> AwardAsync(
        Guid userId,
        XpKind kind,
        Guid? refId,
        XpContext context,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(context);
        var now = time.GetUtcNow();
        var points = GamificationRules.Points(kind, context.IsTutor, context.Score);
        var score = kind == XpKind.AssignmentGraded && !context.IsTutor ? context.Score : null;
        var xpEvent = XpEvent.Create(userId, kind, points, refId, score, now);
        if (!await store.TryAddXpAsync(xpEvent, cancellationToken))
        {
            return false;
        }

        await AwardBadgesAsync(userId, context, now, cancellationToken);
        return true;
    }

    private async Task AwardBadgesAsync(
        Guid userId,
        XpContext context,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var audience = context.IsTutor ? BadgeAudience.Tutor : BadgeAudience.Student;
        var stats = await LoadStatsAsync(userId, cancellationToken);
        foreach (var badge in BadgeCatalog.All.Where(b => b.Audience == audience))
        {
            if (
                GamificationRules.IsEarned(badge.Code, stats)
                && await store.TryAddBadgeAsync(
                    UserBadge.Create(userId, badge.Code, now),
                    cancellationToken
                )
                && context.Notify
            )
            {
                notifications.Notify(
                    userId,
                    NotificationType.BadgeEarned,
                    new NotificationArgs { BadgeName = BadgeText.Name(badge.Code) }
                );
            }
        }
    }

    private async Task<XpStats> LoadStatsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var counts = await executor.ToListAsync(
            db.XpEvents.Where(e => e.UserId == userId)
                .GroupBy(e => e.Kind)
                .Select(g => new KindCount(g.Key, g.Count())),
            cancellationToken
        );
        var best = await executor.FirstOrDefaultAsync(
            db.XpEvents.Where(e =>
                    e.UserId == userId && e.Kind == XpKind.AssignmentGraded && e.Score != null
                )
                .OrderByDescending(e => e.Score)
                .Select(e => e.Score),
            cancellationToken
        );
        return new XpStats(
            CountOf(counts, XpKind.SessionCompleted),
            CountOf(counts, XpKind.ReviewGiven),
            CountOf(counts, XpKind.AssignmentSubmitted),
            best,
            CountOf(counts, XpKind.QuizBattleWon)
        );
    }

    private static int CountOf(List<KindCount> counts, XpKind kind) =>
        counts.Where(c => c.Kind == kind).Select(c => c.Count).FirstOrDefault();

    private sealed record KindCount(XpKind Kind, int Count);
}
