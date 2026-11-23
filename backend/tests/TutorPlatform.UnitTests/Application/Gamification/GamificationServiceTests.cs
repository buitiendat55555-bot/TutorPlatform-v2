using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.UnitTests.Application.Notifications;

namespace TutorPlatform.UnitTests.Application.Gamification;

/// <summary>Cộng XP idempotent, huy hiệu từ số liệu đếm thật, thông báo khi nhận huy hiệu mới.</summary>
public class GamificationServiceTests
{
    private readonly InMemoryGamificationStore _store = new();
    private readonly RecordingNotificationService _notifications = new();
    private readonly FakeTimeProvider _time = new(
        new DateTimeOffset(2026, 11, 4, 1, 0, 0, TimeSpan.Zero)
    );
    private readonly Guid _student = Guid.CreateVersion7();
    private readonly Guid _tutor = Guid.CreateVersion7();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private GamificationService Service()
    {
        IAppDbContext db = _store.Db();
        return new GamificationService(_store, db, new EfQueryExecutor(), _notifications, _time);
    }

    [Fact]
    public async Task Award_FirstTime_AddsPoints_AndFirstSessionBadge_AndNotifies()
    {
        var awarded = await Service()
            .AwardAsync(_student, XpKind.SessionCompleted, Guid.NewGuid(), Ct);

        awarded.ShouldBeTrue();
        _store.Xp.ShouldHaveSingleItem().Points.ShouldBe(50);
        _store.Badges.ShouldHaveSingleItem().Code.ShouldBe(BadgeCatalog.FirstSession);
        var sent = _notifications.OfType(NotificationType.BadgeEarned).ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_student);
        sent.Args.BadgeName.ShouldBe("Buổi học đầu tiên");
    }

    [Fact]
    public async Task Award_SameKindAndRef_IsIgnored_NoDoublePointsOrBadge()
    {
        var sessionId = Guid.NewGuid();
        var service = Service();

        (await service.AwardAsync(_student, XpKind.SessionCompleted, sessionId, Ct)).ShouldBeTrue();
        (
            await service.AwardAsync(_student, XpKind.SessionCompleted, sessionId, Ct)
        ).ShouldBeFalse();

        _store.Xp.Count.ShouldBe(1);
        _store.Badges.Count.ShouldBe(1);
        _notifications.OfType(NotificationType.BadgeEarned).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Award_SameRefForDifferentUsers_BothCounted()
    {
        var sessionId = Guid.NewGuid();
        var service = Service();

        await service.AwardAsync(_student, XpKind.SessionCompleted, sessionId, Ct);
        await service.AwardAsync(
            _tutor,
            XpKind.SessionCompleted,
            sessionId,
            new XpContext(IsTutor: true),
            Ct
        );

        _store.Xp.Count.ShouldBe(2);
        _store.Badges.Single(b => b.UserId == _tutor).Code.ShouldBe(BadgeCatalog.TutorFirstSession);
        _store.Badges.Single(b => b.UserId == _student).Code.ShouldBe(BadgeCatalog.FirstSession);
    }

    [Fact]
    public async Task Award_FifthSession_GivesFiveSessionsBadge_OnlyOnce()
    {
        var service = Service();
        for (var i = 0; i < 6; i++)
        {
            await service.AwardAsync(_student, XpKind.SessionCompleted, Guid.NewGuid(), Ct);
        }

        _store
            .Badges.Select(b => b.Code)
            .ShouldBe([BadgeCatalog.FirstSession, BadgeCatalog.FiveSessions], ignoreOrder: true);
        _store.Xp.Sum(e => e.Points).ShouldBe(300);
    }

    [Fact]
    public async Task Award_TenTutorSessions_GivesTutorTenSessionsBadge()
    {
        var service = Service();
        for (var i = 0; i < 10; i++)
        {
            await service.AwardAsync(
                _tutor,
                XpKind.SessionCompleted,
                Guid.NewGuid(),
                new XpContext(IsTutor: true),
                Ct
            );
        }

        _store
            .Badges.Select(b => b.Code)
            .ShouldBe(
                [BadgeCatalog.TutorFirstSession, BadgeCatalog.TutorTenSessions],
                ignoreOrder: true
            );
    }

    [Fact]
    public async Task Award_Review_GivesFirstReviewBadge_NotSessionBadges()
    {
        await Service().AwardAsync(_student, XpKind.ReviewGiven, Guid.NewGuid(), Ct);

        _store.Xp.Single().Points.ShouldBe(10);
        _store.Badges.ShouldHaveSingleItem().Code.ShouldBe(BadgeCatalog.FirstReview);
    }

    [Fact]
    public async Task Award_AssignmentKinds_PointsAndHighScorerFromStoredScore()
    {
        var service = Service();
        await service.AwardAsync(_student, XpKind.AssignmentSubmitted, Guid.NewGuid(), Ct);
        await service.AwardAsync(
            _student,
            XpKind.AssignmentGraded,
            Guid.NewGuid(),
            new XpContext(Score: 8.5m),
            Ct
        );
        _store.Badges.Select(b => b.Code).ShouldBe([BadgeCatalog.FirstSubmission]);

        await service.AwardAsync(
            _student,
            XpKind.AssignmentGraded,
            Guid.NewGuid(),
            new XpContext(Score: 9m),
            Ct
        );
        await service.AwardAsync(
            _tutor,
            XpKind.AssignmentGraded,
            Guid.NewGuid(),
            new XpContext(IsTutor: true, Score: 10m),
            Ct
        );

        _store
            .Xp.Where(e => e.UserId == _student)
            .Select(e => e.Points)
            .ShouldBe([20, 30, 30], ignoreOrder: true);
        _store.Xp.Single(e => e.UserId == _tutor).Points.ShouldBe(10);
        _store.Xp.Single(e => e.UserId == _tutor).Score.ShouldBeNull();
        _store.Badges.Select(b => b.Code).ShouldContain(BadgeCatalog.HighScorer);
        _store.Badges.ShouldNotContain(b => b.UserId == _tutor);
    }

    [Fact]
    public async Task Award_NotifyFalse_StillAwardsBadgeButSendsNothing()
    {
        await Service()
            .AwardAsync(
                _student,
                XpKind.SessionCompleted,
                Guid.NewGuid(),
                new XpContext(Notify: false),
                Ct
            );

        _store.Badges.Count.ShouldBe(1);
        _notifications.Sent.ShouldBeEmpty();
    }
}
