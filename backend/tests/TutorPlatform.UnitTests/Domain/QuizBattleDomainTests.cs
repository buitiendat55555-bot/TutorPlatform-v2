using TutorPlatform.Application.QuizBattle;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.UnitTests.Domain;

/// <summary>Tính điểm, người thắng/hạng, bất biến câu hỏi/trận/đáp án, mã phòng, chọn câu hỏi, XP và huy hiệu của Quiz Battle.</summary>
public class QuizBattleScoringTests
{
    private static readonly TimeSpan Total = TimeSpan.FromSeconds(20);

    [Theory]
    [InlineData(20, 150)] // trả lời tức thì
    [InlineData(10, 125)] // còn nửa thời gian
    [InlineData(5, 112)] // 50 × 5/20 = 12,5 làm tròn xuống
    [InlineData(0, 100)] // sát hạn: chỉ còn điểm đúng
    [InlineData(-3, 100)] // còn âm bị kẹp
    [InlineData(25, 150)] // còn hơn tổng bị kẹp
    public void CorrectAnswer_GetsBasePlusLinearSpeedBonus(double remainingSeconds, int expected) =>
        QuizBattleScoring
            .Points(true, TimeSpan.FromSeconds(remainingSeconds), Total)
            .ShouldBe(expected);

    [Theory]
    [InlineData(20)]
    [InlineData(0)]
    public void WrongAnswer_AlwaysZero(double remainingSeconds) =>
        QuizBattleScoring.Points(false, TimeSpan.FromSeconds(remainingSeconds), Total).ShouldBe(0);

    [Fact]
    public void Points_ZeroTotal_NoBonus() =>
        QuizBattleScoring.Points(true, TimeSpan.Zero, TimeSpan.Zero).ShouldBe(100);

    [Theory]
    [InlineData(300, 200, 0)]
    [InlineData(200, 300, 1)]
    public void Winner_HigherScore(int a, int b, int expected) =>
        QuizBattleScoring.WinnerIndex(a, b).ShouldBe(expected);

    [Fact]
    public void Winner_EqualScores_IsDraw() =>
        QuizBattleScoring.WinnerIndex(250, 250).ShouldBeNull();

    [Fact]
    public void Rank_TiesShareRank()
    {
        int[] scores = [300, 300, 100];

        QuizBattleScoring.Rank(300, scores).ShouldBe(1);
        QuizBattleScoring.Rank(100, scores).ShouldBe(3);
    }
}

public class QuizBattleQuestionTests
{
    private static readonly string[] Options = ["A", "B", "C", "D"];

    private static QuizBattleQuestion Valid(
        string? subject = "toan",
        string[]? options = null,
        int correct = 1,
        string? text = "1 + 1 = ?"
    ) => QuizBattleQuestion.Create(subject, null, text, options ?? Options, correct, "Giải thích");

    [Fact]
    public void Create_Valid_NormalizesAndIsActive()
    {
        var q = QuizBattleQuestion.Create(
            " TOAN ",
            "THCS",
            "  Câu hỏi?  ",
            [" A ", "B", "C", "D"],
            2,
            " vì sao "
        );

        q.SubjectKey.ShouldBe("toan");
        q.GradeLevelKey.ShouldBe("thcs");
        q.Text.ShouldBe("Câu hỏi?");
        q.Options.ShouldBe(["A", "B", "C", "D"]);
        q.CorrectIndex.ShouldBe(2);
        q.Explanation.ShouldBe("vì sao");
        q.IsActive.ShouldBeTrue();
    }

    public static TheoryData<string, Func<QuizBattleQuestion>, string> Invalid =>
        new()
        {
            { "môn rỗng", () => Valid(subject: " "), "quiz_battle.invalid_subject" },
            { "môn sai dạng", () => Valid(subject: "Toán học"), "quiz_battle.invalid_subject" },
            { "nội dung rỗng", () => Valid(text: " "), "quiz_battle.invalid_text" },
            {
                "nội dung quá dài",
                () => Valid(text: new string('x', 501)),
                "quiz_battle.invalid_text"
            },
            { "3 lựa chọn", () => Valid(options: ["A", "B", "C"]), "quiz_battle.invalid_options" },
            {
                "5 lựa chọn",
                () => Valid(options: ["A", "B", "C", "D", "E"]),
                "quiz_battle.invalid_options"
            },
            {
                "lựa chọn rỗng",
                () => Valid(options: ["A", "B", "", "D"]),
                "quiz_battle.invalid_options"
            },
            {
                "lựa chọn trùng",
                () => Valid(options: ["A", "a", "C", "D"]),
                "quiz_battle.invalid_options"
            },
            {
                "lựa chọn quá dài",
                () => Valid(options: ["A", "B", "C", new string('x', 201)]),
                "quiz_battle.invalid_options"
            },
            { "đáp án âm", () => Valid(correct: -1), "quiz_battle.invalid_correct_index" },
            { "đáp án 4", () => Valid(correct: 4), "quiz_battle.invalid_correct_index" },
        };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void Create_Invalid_Throws(string _, Func<QuizBattleQuestion> create, string code) =>
        Should.Throw<DomainException>(() => create()).Code.ShouldBe(code);

    [Fact]
    public void Create_EmptyExplanation_Throws() =>
        Should
            .Throw<DomainException>(() =>
                QuizBattleQuestion.Create("toan", null, "Q?", Options, 0, " ")
            )
            .Code.ShouldBe("quiz_battle.invalid_explanation");

    [Fact]
    public void DeactivateAndActivate_Toggle()
    {
        var q = Valid();

        q.Deactivate();
        q.IsActive.ShouldBeFalse();
        q.Activate();
        q.IsActive.ShouldBeTrue();
    }
}

public class QuizBattleMatchTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 10, 0, 0, TimeSpan.Zero);

    private static QuizBattleMatch NewMatch(string code = "ABC234") =>
        QuizBattleMatch.Create(code, Guid.CreateVersion7(), null, false, 5, Now);

    [Theory]
    [InlineData("ABC234", true)]
    [InlineData("abc234", false)] // chỉ chữ hoa
    [InlineData("ABC23", false)]
    [InlineData("ABC2345", false)]
    [InlineData("ABCI23", false)] // I dễ nhầm với 1
    [InlineData("ABC0O1", false)]
    [InlineData(null, false)]
    public void IsValidCode(string? code, bool expected) =>
        QuizBattleMatch.IsValidCode(code).ShouldBe(expected);

    [Fact]
    public void Create_StartsWaiting()
    {
        var match = NewMatch();

        match.Status.ShouldBe(QuizBattleStatus.Waiting);
        match.IsOpen.ShouldBeTrue();
        match.QuestionCount.ShouldBe(5);
        match.CreatedAt.ShouldBe(Now);
    }

    [Theory]
    [InlineData("BAD", 5, null)]
    [InlineData("ABC234", 0, null)]
    [InlineData("ABC234", 21, null)]
    [InlineData("ABC234", 5, "Môn Toán")]
    public void Create_Invalid_Throws(string code, int count, string? subject) =>
        Should
            .Throw<DomainException>(() =>
                QuizBattleMatch.Create(code, Guid.CreateVersion7(), subject, false, count, Now)
            )
            .Code.ShouldBe("quiz_battle.invalid_match");

    [Fact]
    public void Lifecycle_Waiting_InProgress_Finished()
    {
        var match = NewMatch();

        match.Start(Now.AddMinutes(1));
        match.Status.ShouldBe(QuizBattleStatus.InProgress);
        match.StartedAt.ShouldBe(Now.AddMinutes(1));
        match.Finish(Now.AddMinutes(3));

        match.Status.ShouldBe(QuizBattleStatus.Finished);
        match.EndReason.ShouldBe(QuizBattleEndReason.Completed);
        match.FinishedAt.ShouldBe(Now.AddMinutes(3));
        match.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Abandon_FromWaitingOrInProgress_RecordsReason()
    {
        var waiting = NewMatch();
        waiting.Abandon(Now, QuizBattleEndReason.Expired);
        var playing = NewMatch("XYZ789");
        playing.Start(Now);
        playing.Abandon(Now, QuizBattleEndReason.OpponentDisconnected);

        waiting.Status.ShouldBe(QuizBattleStatus.Abandoned);
        waiting.EndReason.ShouldBe(QuizBattleEndReason.Expired);
        playing.EndReason.ShouldBe(QuizBattleEndReason.OpponentDisconnected);
    }

    [Fact]
    public void InvalidTransitions_Throw()
    {
        var match = NewMatch();
        Should.Throw<DomainException>(() => match.Finish(Now)); // chưa bắt đầu
        Should.Throw<DomainException>(() => match.Abandon(Now, QuizBattleEndReason.Completed));
        match.Start(Now);
        Should.Throw<DomainException>(() => match.Start(Now)); // bắt đầu hai lần
        match.Finish(Now);
        Should.Throw<DomainException>(() => match.Abandon(Now, QuizBattleEndReason.Expired));
        Should.Throw<DomainException>(() => match.Finish(Now));
    }
}

public class QuizBattleResultEntityTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Participant_Create_RejectsBadSeatOrIds()
    {
        var id = Guid.CreateVersion7();
        QuizBattleParticipant.Create(id, id, 1, Now).Seat.ShouldBe(1);
        QuizBattleParticipant.Create(id, id, 2, Now).Seat.ShouldBe(2);
        Should.Throw<DomainException>(() => QuizBattleParticipant.Create(id, id, 3, Now));
        Should.Throw<DomainException>(() => QuizBattleParticipant.Create(Guid.Empty, id, 1, Now));
        Should.Throw<DomainException>(() => QuizBattleParticipant.Create(id, Guid.Empty, 1, Now));
    }

    [Fact]
    public void Participant_SetResult_StoresAndValidates()
    {
        var id = Guid.CreateVersion7();
        var p = QuizBattleParticipant.Create(id, id, 1, Now);

        p.SetResult(420, 3, 1, true);

        p.Score.ShouldBe(420);
        p.CorrectCount.ShouldBe(3);
        p.Rank.ShouldBe(1);
        p.IsWinner.ShouldBeTrue();
        Should.Throw<DomainException>(() => p.SetResult(-1, 0, 1, false));
        Should.Throw<DomainException>(() => p.SetResult(0, 0, 0, false));
    }

    [Fact]
    public void Answer_Create_ValidatesChoiceAndCorrectness()
    {
        var m = Guid.CreateVersion7();
        var u = Guid.CreateVersion7();
        var q = Guid.CreateVersion7();

        var ok = QuizBattleAnswer.Create(m, u, 0, q, 2, true, 130, 4000, Now);
        var timeout = QuizBattleAnswer.Create(m, u, 1, q, null, false, 0, null, Now);

        ok.Points.ShouldBe(130);
        timeout.Choice.ShouldBeNull();
        Should.Throw<DomainException>(() =>
            QuizBattleAnswer.Create(m, u, 0, q, 4, false, 0, 1, Now)
        );
        Should.Throw<DomainException>(() =>
            QuizBattleAnswer.Create(m, u, 0, q, null, true, 100, null, Now)
        );
        Should.Throw<DomainException>(() =>
            QuizBattleAnswer.Create(m, u, -1, q, 0, false, 0, 1, Now)
        );
    }
}

public class QuizBattleSupportTests
{
    [Fact]
    public void Selector_ReturnsDistinctItemsWithoutRepeats()
    {
        var pool = Enumerable.Range(0, 30).ToList();

        for (var seed = 0; seed < 50; seed++)
        {
            var picked = QuizBattleQuestionSelector.Pick(pool, 5, new Random(seed));

            picked.Count.ShouldBe(5);
            picked.Distinct().Count().ShouldBe(5);
            picked.ShouldAllBe(x => pool.Contains(x));
        }
    }

    [Fact]
    public void Selector_SmallPool_ReturnsWhatExists_AndDoesNotMutatePool()
    {
        List<int> pool = [1, 2, 3];

        var picked = QuizBattleQuestionSelector.Pick(pool, 5, new Random(1));

        picked.OrderBy(x => x).ShouldBe([1, 2, 3]);
        pool.ShouldBe([1, 2, 3]);
        QuizBattleQuestionSelector.Pick(pool, 0, new Random(1)).ShouldBeEmpty();
        QuizBattleQuestionSelector.Pick(new List<int>(), 5, new Random(1)).ShouldBeEmpty();
    }

    [Fact]
    public void Selector_EveryItemCanBePicked()
    {
        var pool = Enumerable.Range(0, 10).ToList();
        var seen = new HashSet<int>();
        var random = new Random(7);

        for (var i = 0; i < 200; i++)
        {
            foreach (var x in QuizBattleQuestionSelector.Pick(pool, 3, random))
            {
                seen.Add(x);
            }
        }

        seen.Count.ShouldBe(10);
    }

    [Fact]
    public void NewCode_IsAlwaysValidAndVaries()
    {
        var codes = Enumerable.Range(0, 200).Select(_ => QuizBattleCodes.NewCode()).ToList();

        codes.ShouldAllBe(c => QuizBattleMatch.IsValidCode(c));
        codes.Distinct().Count().ShouldBeGreaterThan(190);
    }

    [Theory]
    [InlineData(" abc234 ", "ABC234")]
    [InlineData("ABC234", "ABC234")]
    [InlineData("abc23", null)]
    [InlineData("ABCI23", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Normalize_Code(string? input, string? expected) =>
        QuizBattleCodes.Normalize(input).ShouldBe(expected);
}

public class QuizBattleGamificationRulesTests
{
    [Theory]
    [InlineData(XpKind.QuizBattlePlayed, 10)]
    [InlineData(XpKind.QuizBattleWon, 25)]
    public void Points_FollowFixedTable(XpKind kind, int expected) =>
        GamificationRules.Points(kind, false, null).ShouldBe(expected);

    [Fact]
    public void FirstBattleWinBadge_EarnedAtOneWin_AndIsStudentOnly()
    {
        GamificationRules
            .IsEarned(BadgeCatalog.FirstBattleWin, new XpStats(0, 0, 0, null, BattlesWon: 1))
            .ShouldBeTrue();
        GamificationRules
            .IsEarned(BadgeCatalog.FirstBattleWin, new XpStats(5, 5, 5, 10m))
            .ShouldBeFalse();
        BadgeCatalog.Find(BadgeCatalog.FirstBattleWin)!.Audience.ShouldBe(BadgeAudience.Student);
    }

    [Fact]
    public void Level_CountsBattleXpLikeAnyOther() =>
        GamificationRules.Level(GamificationRules.QuizBattlePlayedPoints * 10).Level.ShouldBe(2);
}
