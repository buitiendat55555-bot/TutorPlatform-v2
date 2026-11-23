using NSubstitute;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Domain.Gamification;

namespace TutorPlatform.UnitTests.Application.Gamification;

/// <summary>Một lần gọi <see cref="IGamificationService.AwardAsync(Guid, XpKind, Guid?, CancellationToken)"/> đã ghi lại.</summary>
internal sealed record RecordedAward(Guid UserId, XpKind Kind, Guid? RefId, XpContext Context);

/// <summary><see cref="IGamificationService"/> giả cho test handler: ghi lại các lần cộng XP.</summary>
internal sealed class RecordingGamification : IGamificationService
{
    public List<RecordedAward> Awards { get; } = [];

    public Task<bool> AwardAsync(
        Guid userId,
        XpKind kind,
        Guid? refId,
        CancellationToken cancellationToken = default
    ) => AwardAsync(userId, kind, refId, new XpContext(), cancellationToken);

    public Task<bool> AwardAsync(
        Guid userId,
        XpKind kind,
        Guid? refId,
        XpContext context,
        CancellationToken cancellationToken = default
    )
    {
        Awards.Add(new RecordedAward(userId, kind, refId, context));
        return Task.FromResult(true);
    }
}

/// <summary>Kho XP/huy hiệu trong bộ nhớ với ngữ nghĩa unique như CSDL (trùng ⇒ <c>false</c>).</summary>
internal sealed class InMemoryGamificationStore : IGamificationStore
{
    public List<XpEvent> Xp { get; } = [];

    public List<UserBadge> Badges { get; } = [];

    public Task<bool> TryAddXpAsync(XpEvent xpEvent, CancellationToken cancellationToken = default)
    {
        if (
            xpEvent.RefId is not null
            && Xp.Exists(e =>
                e.UserId == xpEvent.UserId && e.Kind == xpEvent.Kind && e.RefId == xpEvent.RefId
            )
        )
        {
            return Task.FromResult(false);
        }

        Xp.Add(xpEvent);
        return Task.FromResult(true);
    }

    public Task<bool> TryAddBadgeAsync(
        UserBadge badge,
        CancellationToken cancellationToken = default
    )
    {
        if (Badges.Exists(b => b.UserId == badge.UserId && b.Code == badge.Code))
        {
            return Task.FromResult(false);
        }

        Badges.Add(badge);
        return Task.FromResult(true);
    }

    /// <summary><see cref="IAppDbContext"/> giả đọc từ kho này.</summary>
    public IAppDbContext Db()
    {
        var db = Substitute.For<IAppDbContext>();
        db.XpEvents.Returns(_ => Xp.AsQueryable());
        db.UserBadges.Returns(_ => Badges.AsQueryable());
        return db;
    }
}
