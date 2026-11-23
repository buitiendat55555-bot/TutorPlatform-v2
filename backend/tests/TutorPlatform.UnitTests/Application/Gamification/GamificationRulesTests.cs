using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Gamification;

namespace TutorPlatform.UnitTests.Application.Gamification;

/// <summary>Bảng điểm, cấp độ, điều kiện huy hiệu và bất biến của entity gamification.</summary>
public class GamificationRulesTests
{
    [Theory]
    [InlineData(XpKind.SessionCompleted, false, null, 50)]
    [InlineData(XpKind.SessionCompleted, true, null, 50)]
    [InlineData(XpKind.ReviewGiven, false, null, 10)]
    [InlineData(XpKind.AssignmentSubmitted, false, null, 20)]
    [InlineData(XpKind.AssignmentGraded, false, null, 15)]
    [InlineData(XpKind.AssignmentGraded, false, 7.9, 15)]
    [InlineData(XpKind.AssignmentGraded, false, 8.0, 30)]
    [InlineData(XpKind.AssignmentGraded, false, 10.0, 30)]
    [InlineData(XpKind.AssignmentGraded, true, 10.0, 10)]
    public void Points_FollowFixedTable(XpKind kind, bool isTutor, double? score, int expected) =>
        GamificationRules.Points(kind, isTutor, (decimal?)score).ShouldBe(expected);

    [Theory]
    [InlineData(0, 1, 0, 100)]
    [InlineData(99, 1, 99, 100)]
    [InlineData(100, 2, 0, 300)]
    [InlineData(250, 2, 150, 300)]
    [InlineData(399, 2, 299, 300)]
    [InlineData(400, 3, 0, 500)]
    [InlineData(899, 3, 499, 500)]
    [InlineData(900, 4, 0, 700)]
    [InlineData(10_000, 11, 0, 2100)]
    public void Level_FloorSqrtOfXpOver100PlusOne(long totalXp, int level, long into, long forNext)
    {
        var info = GamificationRules.Level(totalXp);

        info.Level.ShouldBe(level);
        info.XpIntoLevel.ShouldBe(into);
        info.XpForNextLevel.ShouldBe(forNext);
    }

    [Fact]
    public void Level_NegativeXp_TreatedAsZero() => GamificationRules.Level(-5).Level.ShouldBe(1);

    [Theory]
    [InlineData(BadgeCatalog.FirstSession, 1, 0, 0, null, true)]
    [InlineData(BadgeCatalog.FirstSession, 0, 3, 0, null, false)]
    [InlineData(BadgeCatalog.FiveSessions, 4, 0, 0, null, false)]
    [InlineData(BadgeCatalog.FiveSessions, 5, 0, 0, null, true)]
    [InlineData(BadgeCatalog.FirstReview, 0, 1, 0, null, true)]
    [InlineData(BadgeCatalog.FirstSubmission, 0, 0, 1, null, true)]
    [InlineData(BadgeCatalog.HighScorer, 0, 0, 0, 8.9, false)]
    [InlineData(BadgeCatalog.HighScorer, 0, 0, 0, 9.0, true)]
    [InlineData(BadgeCatalog.HighScorer, 0, 0, 0, null, false)]
    [InlineData(BadgeCatalog.TutorFirstSession, 1, 0, 0, null, true)]
    [InlineData(BadgeCatalog.TutorTenSessions, 9, 0, 0, null, false)]
    [InlineData(BadgeCatalog.TutorTenSessions, 10, 0, 0, null, true)]
    [InlineData("khong_ton_tai", 99, 99, 99, 10.0, false)]
    public void IsEarned_ComputedFromStats(
        string code,
        int sessions,
        int reviews,
        int submissions,
        double? best,
        bool expected
    ) =>
        GamificationRules
            .IsEarned(code, new XpStats(sessions, reviews, submissions, (decimal?)best))
            .ShouldBe(expected);

    [Fact]
    public void Catalog_HasEightUniqueBadges_AllWithText()
    {
        BadgeCatalog.All.Count.ShouldBe(8);
        BadgeCatalog.All.Select(b => b.Code).Distinct().Count().ShouldBe(8);
        foreach (var badge in BadgeCatalog.All)
        {
            TutorPlatform
                .Application.Gamification.BadgeText.Name(badge.Code)
                .ShouldNotBeNullOrWhiteSpace();
            TutorPlatform
                .Application.Gamification.BadgeText.Description(badge.Code)
                .ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Entities_RejectInvalidInput()
    {
        var now = DateTimeOffset.UtcNow;
        Should.Throw<DomainException>(() =>
            XpEvent.Create(Guid.Empty, XpKind.ReviewGiven, 10, null, null, now)
        );
        Should.Throw<DomainException>(() =>
            XpEvent.Create(Guid.NewGuid(), XpKind.ReviewGiven, 0, null, null, now)
        );
        Should.Throw<DomainException>(() => UserBadge.Create(Guid.NewGuid(), "bogus", now));
        Should.Throw<DomainException>(() =>
            UserBadge.Create(Guid.Empty, BadgeCatalog.FirstSession, now)
        );
    }
}
