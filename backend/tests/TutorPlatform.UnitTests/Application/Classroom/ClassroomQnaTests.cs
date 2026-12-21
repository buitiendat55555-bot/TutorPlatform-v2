using TutorPlatform.Application.Classroom;

namespace TutorPlatform.UnitTests.Application.Classroom;

/// <summary>Hỏi đáp kiểu Slido (Đợt 17): chuẩn hoá câu hỏi, khoảng chờ, thứ tự, thích một lần, ẩn, giới hạn số câu.</summary>
public class ClassroomQnaTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 13, 0, 0, TimeSpan.Zero);
    private static readonly Guid Session = Guid.NewGuid();
    private static readonly Guid An = Guid.NewGuid();
    private static readonly Guid Binh = Guid.NewGuid();

    [Theory]
    [InlineData("  Vì sao   Δ < 0? ", "Vì sao Δ < 0?")]
    [InlineData("abc", "abc")]
    public void NormalizeText_CollapsesSpaces(string input, string expected) =>
        QnaRules.NormalizeText(input).ShouldBe(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("ab")]
    [InlineData("Câu\u0007hỏi")]
    [InlineData("Câu‮hỏi")]
    public void NormalizeText_RejectsShortOrControl(string? input) =>
        QnaRules.NormalizeText(input).ShouldBeNull();

    [Fact]
    public void NormalizeText_RejectsTooLong() =>
        QnaRules.NormalizeText(new string('a', QnaRules.TextMaxLength + 1)).ShouldBeNull();

    [Fact]
    public void Ask_Cooldown_PerAuthor()
    {
        var store = new ClassroomQnaStore();
        store.Ask(Session, An, false, "Câu một?", T0).ShouldBe(QnaAskStatus.Asked);
        store.Ask(Session, An, false, "Câu hai?", T0.AddSeconds(5)).ShouldBe(QnaAskStatus.TooFast);
        store.Ask(Session, Binh, true, "Câu ba?", T0.AddSeconds(5)).ShouldBe(QnaAskStatus.Asked);
        store
            .Ask(Session, An, false, "Câu hai?", T0 + QnaRules.AskCooldown)
            .ShouldBe(QnaAskStatus.Asked);
    }

    [Fact]
    public void Order_UnansweredFirst_ThenLikes_ThenOldest_LikeOncePerVoter()
    {
        var store = new ClassroomQnaStore();
        store.Ask(Session, An, false, "Câu cũ?", T0);
        store.Ask(Session, Binh, true, "Câu mới?", T0.AddSeconds(1));
        var snapshot = store.Snapshot(Session, T0);
        var old = snapshot.Questions[0].Id;
        var fresh = snapshot.Questions[1].Id;

        store.Like(Session, fresh, An, true, T0).ShouldBeTrue();
        store.Like(Session, fresh, An, true, T0).ShouldBeTrue();
        store
            .Snapshot(Session, T0)
            .Questions.Select(q => (q.Id, q.Likes))
            .ShouldBe([(fresh, 1), (old, 0)]);
        store.State(Session, An, T0).Liked.ShouldBe([fresh]);

        store.Moderate(Session, fresh, QnaModeration.Answered, T0).ShouldBeTrue();
        store.Snapshot(Session, T0).Questions.Select(q => q.Id).ShouldBe([old, fresh]);

        store.Like(Session, fresh, An, false, T0);
        store.State(Session, An, T0).Liked.ShouldBeEmpty();

        store.Moderate(Session, old, QnaModeration.Hidden, T0).ShouldBeTrue();
        store.Snapshot(Session, T0).Questions.Select(q => q.Id).ShouldBe([fresh]);
        store.Like(Session, old, Binh, true, T0).ShouldBeFalse();
        store.Moderate(Session, Guid.NewGuid(), QnaModeration.Answered, T0).ShouldBeFalse();
    }

    [Fact]
    public void Full_AfterMaxQuestions_AndIdleRoomsArePurged()
    {
        var store = new ClassroomQnaStore();
        for (var i = 0; i < QnaRules.MaxQuestions; i++)
        {
            store.Ask(Session, Guid.NewGuid(), true, $"Câu {i}?", T0).ShouldBe(QnaAskStatus.Asked);
        }

        store.Ask(Session, Guid.NewGuid(), true, "Thừa?", T0).ShouldBe(QnaAskStatus.Full);
        store
            .Snapshot(Session, T0 + QnaRules.IdleExpiry + TimeSpan.FromMinutes(1))
            .Questions.ShouldBeEmpty();
    }
}
