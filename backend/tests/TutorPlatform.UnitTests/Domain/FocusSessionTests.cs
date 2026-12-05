using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Focus;
using TutorPlatform.Domain.Gamification;

namespace TutorPlatform.UnitTests.Domain;

/// <summary>Phiên tập trung 25 phút: chỉ xong khi đủ giờ (máy chủ giữ giờ), quá hạn thì héo, héo idempotent, XP.</summary>
public class FocusSessionTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 4, 2, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Start_Running25Minutes()
    {
        var s = FocusSession.Start(Guid.NewGuid(), T0);

        s.Status.ShouldBe(FocusStatus.Running);
        s.DurationSeconds.ShouldBe(25 * 60);
        s.EndsAt.ShouldBe(T0.AddMinutes(25));
        s.XpAwarded.ShouldBe(0);
    }

    [Fact]
    public void Start_EmptyUser_Throws() =>
        Should
            .Throw<DomainException>(() => FocusSession.Start(Guid.Empty, T0))
            .Code.ShouldBe("focus.invalid_user");

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(24 * 60 + 54)] // còn 6 giây: vẫn sớm
    public void Complete_TooEarly_Throws(int seconds)
    {
        var s = FocusSession.Start(Guid.NewGuid(), T0);

        Should
            .Throw<DomainException>(() => s.Complete(T0.AddSeconds(seconds)))
            .Code.ShouldBe("focus.too_early");
        s.Status.ShouldBe(FocusStatus.Running);
    }

    [Theory]
    [InlineData(25 * 60 - 5)] // trong dung sai lệch đồng hồ
    [InlineData(25 * 60)]
    [InlineData(55 * 60)] // sát hạn xác nhận
    public void Complete_InWindow_Completes(int seconds)
    {
        var s = FocusSession.Start(Guid.NewGuid(), T0);

        s.Complete(T0.AddSeconds(seconds));

        s.Status.ShouldBe(FocusStatus.Completed);
        s.EndedAt.ShouldBe(T0.AddSeconds(seconds));
    }

    [Fact]
    public void Complete_AfterWindow_Expired()
    {
        var s = FocusSession.Start(Guid.NewGuid(), T0);
        var late = T0.AddMinutes(55).AddSeconds(1);

        s.IsExpired(late).ShouldBeTrue();
        Should.Throw<DomainException>(() => s.Complete(late)).Code.ShouldBe("focus.expired");
    }

    [Fact]
    public void Wilt_Idempotent_ButNotAfterCompleted()
    {
        var s = FocusSession.Start(Guid.NewGuid(), T0);
        s.Wilt(T0.AddMinutes(3));
        s.Wilt(T0.AddMinutes(4));

        s.Status.ShouldBe(FocusStatus.Wilted);
        s.EndedAt.ShouldBe(T0.AddMinutes(3));
        Should
            .Throw<DomainException>(() => s.Complete(T0.AddMinutes(25)))
            .Code.ShouldBe("focus.not_running");

        var done = FocusSession.Start(Guid.NewGuid(), T0);
        done.Complete(T0.AddMinutes(25));
        Should
            .Throw<DomainException>(() => done.Wilt(T0.AddMinutes(26)))
            .Code.ShouldBe("focus.not_running");
    }

    [Fact]
    public void RecordXp_OnlyAfterCompleted()
    {
        var s = FocusSession.Start(Guid.NewGuid(), T0);
        Should.Throw<DomainException>(() => s.RecordXp(15));

        s.Complete(T0.AddMinutes(25));
        s.RecordXp(15);

        s.XpAwarded.ShouldBe(15);
    }

    [Fact]
    public void Gamification_FocusCompleted_Is15Xp() =>
        GamificationRules.Points(XpKind.FocusCompleted, isTutor: false, score: null).ShouldBe(15);

    [Fact]
    public void Start_ShortDemoDuration_CompletesAfter60Seconds()
    {
        var s = FocusSession.Start(Guid.NewGuid(), T0, TimeSpan.FromSeconds(60));

        s.DurationSeconds.ShouldBe(60);
        Should.Throw<DomainException>(() => s.Complete(T0.AddSeconds(30)));
        s.Complete(T0.AddSeconds(60));
        s.Status.ShouldBe(FocusStatus.Completed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(29)]
    [InlineData(25 * 60 + 1)]
    public void Start_DurationOutOfRange_Throws(int seconds) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            FocusSession.Start(Guid.NewGuid(), T0, TimeSpan.FromSeconds(seconds))
        );
}
