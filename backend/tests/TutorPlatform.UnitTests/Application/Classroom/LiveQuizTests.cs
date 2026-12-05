using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.UnitTests.Application.Classroom;

public class LiveQuizTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 4, 13, 0, 0, TimeSpan.Zero);
    private static readonly Guid An = Guid.NewGuid();
    private static readonly Guid Binh = Guid.NewGuid();
    private static readonly Guid Session = Guid.NewGuid();

    private static LiveQuizRun Run() =>
        new(
            Guid.NewGuid(),
            Session,
            LiveQuizSources.Lecture,
            T0,
            [
                .. Enumerable
                    .Range(0, 3)
                    .Select(i => new QuizQuestionDto(
                        $"Câu {i}",
                        ["A", "B", "C", "D"],
                        i,
                        "Vì vậy."
                    )),
            ],
            new Dictionary<Guid, string> { [An] = "An", [Binh] = "Bình" }
        );

    private static DateTimeOffset At(int question, double seconds) =>
        LiveQuizRules.OpensAt(T0, question) + TimeSpan.FromSeconds(seconds);

    [Fact]
    public void Schedule_IsDeterministic_FromStart()
    {
        LiveQuizRules
            .OpensAt(T0, 1)
            .ShouldBe(T0 + LiveQuizRules.QuestionTime + LiveQuizRules.RevealTime);
        LiveQuizRules.ClosesAt(T0, 0).ShouldBe(T0 + LiveQuizRules.QuestionTime);
        Run().EndsAt.ShouldBe(T0 + (LiveQuizRules.Slot * 3));
    }

    [Fact]
    public void Answer_Correct_ScoresWithSpeedBonus_WrongScoresZero_RanksAndCounts()
    {
        var run = Run();
        var a = run.Answer(An, 0, 0, At(0, 0));
        a.Status.ShouldBe(LiveQuizAnswerStatus.Accepted);
        a.Result!.Points.ShouldBe(150);
        var b = run.Answer(Binh, 0, 3, At(0, 10));
        b.Result!.Correct.ShouldBeFalse();
        b.Result.Points.ShouldBe(0);

        var scores = b.Scores!;
        scores.Leaderboard[0].Name.ShouldBe("An");
        scores.Leaderboard[0].Rank.ShouldBe(1);
        scores.Leaderboard[1].Rank.ShouldBe(2);
        scores.AnsweredCounts.ShouldBe([2, 0, 0]);
    }

    [Fact]
    public void Answer_Rejected_BeforeOpen_AfterClose_Twice_BadChoice_NonStudent()
    {
        var run = Run();
        run.Answer(An, 0, 0, T0 - TimeSpan.FromSeconds(1))
            .Status.ShouldBe(LiveQuizAnswerStatus.NotOpen);
        run.Answer(An, 1, 1, At(0, 5)).Status.ShouldBe(LiveQuizAnswerStatus.NotOpen);
        run.Answer(An, 0, 0, At(0, 20)).Status.ShouldBe(LiveQuizAnswerStatus.NotOpen);
        run.Answer(An, 0, 9, At(0, 1)).Status.ShouldBe(LiveQuizAnswerStatus.InvalidChoice);
        run.Answer(Guid.NewGuid(), 0, 0, At(0, 1)).Status.ShouldBe(LiveQuizAnswerStatus.NoQuiz);
        run.Answer(An, 0, 0, At(0, 1)).Status.ShouldBe(LiveQuizAnswerStatus.Accepted);
        run.Answer(An, 0, 1, At(0, 2)).Status.ShouldBe(LiveQuizAnswerStatus.AlreadyAnswered);
    }

    [Fact]
    public void Snapshot_HidesAnswerUntilClosed_ForStudents_TutorSeesAll()
    {
        var run = Run();
        var open = run.Snapshot(An, viewerIsTutor: false, At(0, 5));
        open.Questions[0].CorrectIndex.ShouldBeNull();
        open.Questions[0].Explanation.ShouldBeNull();
        run.Snapshot(Guid.NewGuid(), viewerIsTutor: true, At(0, 5))
            .Questions[2]
            .CorrectIndex.ShouldBe(2);

        var closed = run.Snapshot(An, viewerIsTutor: false, At(0, 21));
        closed.Questions[0].CorrectIndex.ShouldBe(0);
        closed.Questions[1].CorrectIndex.ShouldBeNull();
    }

    [Fact]
    public void Stop_EndsEarly_RevealsAll_AndBlocksAnswers()
    {
        var run = Run();
        run.Stop(At(0, 3)).ShouldBeTrue();
        run.Stopped.ShouldBeTrue();
        run.Answer(An, 0, 0, At(0, 4)).Status.ShouldBe(LiveQuizAnswerStatus.NotOpen);
        run.Snapshot(An, false, At(0, 4)).Questions.ShouldAllBe(q => q.CorrectIndex != null);
        run.Stop(At(0, 5)).ShouldBeFalse();
    }

    [Fact]
    public void Store_Abort_RemovesOnlyThatRun_SoTutorCanRetryAtOnce()
    {
        // Đợt 9: lưu CSDL lỗi sau khi Start ⇒ gỡ lượt ẩn, không để gia sư bị 409 tới khi quiz "hết giờ".
        var store = new LiveQuizStore();
        store.TryBeginGenerating(Session, T0).ShouldBeTrue();
        var run = Run();
        store.Start(run);

        store.Abort(Run()); // lượt khác cùng phòng: không động tới
        store.Get(Session, At(0, 1)).ShouldBeSameAs(run);

        store.Abort(run);
        store.Get(Session, At(0, 1)).ShouldBeNull();
        store.TryBeginGenerating(Session, At(0, 1)).ShouldBeTrue();
    }

    [Fact]
    public void Store_OneAtATime_GeneratingThenRunning_ThenFreeAfterEnd_PrunedAfterRetention()
    {
        var store = new LiveQuizStore();
        store.TryBeginGenerating(Session, T0).ShouldBeTrue();
        store.TryBeginGenerating(Session, T0).ShouldBeFalse();
        store.CancelGenerating(Session);
        store.TryBeginGenerating(Session, T0).ShouldBeTrue();

        var run = Run();
        store.Start(run);
        store.TryBeginGenerating(Session, At(1, 0)).ShouldBeFalse();
        store.Get(Session, At(1, 0)).ShouldBeSameAs(run);
        store.TryBeginGenerating(Session, run.EndsAt).ShouldBeTrue();
        store.Get(Session, run.EndsAt + LiveQuizRules.Retention).ShouldBeNull();
    }
}
