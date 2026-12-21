using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Study;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Đợt 8 — kho việc soạn bài ôn chạy nền: không soạn trùng, giới hạn, thứ tự hàng đợi, quyền xem, hết hạn giữ.</summary>
public class SessionReviewJobsTests
{
    private readonly FakeTimeProvider _time = new(
        new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero)
    );

    private static SessionReviewPlan Plan(Guid user, Guid session) =>
        new(user, session, null, "Toán", new StudySources([]));

    [Fact]
    public void SameUserAndSession_WhileActive_ReturnsSameJob()
    {
        var jobs = new SessionReviewJobs(_time);
        var (user, session) = (Guid.NewGuid(), Guid.NewGuid());

        var first = jobs.Enqueue(Plan(user, session), "qwen2.5:7b-instruct").Value;
        var again = jobs.Enqueue(Plan(user, session), "qwen2.5:7b-instruct").Value;

        again.Id.ShouldBe(first.Id);
        jobs.FindActive(user, session)!.Id.ShouldBe(first.Id);
        first.Step.ShouldBe(SessionReviewStep.Queued);
        first.Model.ShouldBe("qwen2.5:7b-instruct");
        first.FastMode.ShouldBeFalse();
    }

    /// <summary>Đợt 10: chế độ demo nhanh ⇒ app ước lượng 10–40 s thay vì 1–3 phút.</summary>
    [Fact]
    public void FastMode_IsReported()
    {
        var jobs = new SessionReviewJobs(_time);

        var user = Guid.NewGuid();
        var job = jobs.Enqueue(
            Plan(user, Guid.NewGuid()),
            "qwen2.5:3b-instruct",
            fastMode: true
        ).Value;

        job.FastMode.ShouldBeTrue();
        jobs.Find(job.Id, user)!.FastMode.ShouldBeTrue();
    }

    [Fact]
    public void AfterDone_NewRequest_CreatesNewJob_LatestIsNewest()
    {
        var jobs = new SessionReviewJobs(_time);
        var (user, session) = (Guid.NewGuid(), Guid.NewGuid());
        var first = jobs.Enqueue(Plan(user, session), "m").Value;
        jobs.Begin(first.Id).ShouldNotBeNull();
        jobs.Complete(first.Id, null!);

        var second = jobs.Enqueue(Plan(user, session), "m").Value;

        second.Id.ShouldNotBe(first.Id);
        jobs.Latest(user, session)!.Id.ShouldBe(second.Id);
    }

    [Fact]
    public void PerUserLimit_409_Capacity_503()
    {
        var jobs = new SessionReviewJobs(_time);
        var user = Guid.NewGuid();
        for (var i = 0; i < SessionReviewJobs.PerUser; i++)
        {
            jobs.Enqueue(Plan(user, Guid.NewGuid()), "m").IsSuccess.ShouldBeTrue();
        }

        jobs.Enqueue(Plan(user, Guid.NewGuid()), "m").Error.ShouldBe(AiErrors.GenerationInProgress);

        for (var i = SessionReviewJobs.PerUser; i < SessionReviewJobs.Capacity; i++)
        {
            jobs.Enqueue(Plan(Guid.NewGuid(), Guid.NewGuid()), "m").IsSuccess.ShouldBeTrue();
        }

        jobs.Enqueue(Plan(Guid.NewGuid(), Guid.NewGuid()), "m").Error.ShouldBe(AiErrors.Busy);
    }

    [Fact]
    public void QueuePosition_CountsActiveJobsAhead_StepsAdvance()
    {
        var jobs = new SessionReviewJobs(_time);
        var users = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var a = jobs.Enqueue(Plan(users[0], Guid.NewGuid()), "m").Value;
        var b = jobs.Enqueue(Plan(users[1], Guid.NewGuid()), "m").Value;
        var c = jobs.Enqueue(Plan(users[2], Guid.NewGuid()), "m").Value;
        (a.QueuePosition, b.QueuePosition, c.QueuePosition).ShouldBe((0, 1, 2));

        jobs.Begin(a.Id).ShouldNotBeNull();
        jobs.Begin(a.Id).ShouldBeNull(); // không chạy hai lần
        jobs.Report(a.Id, SessionReviewStep.Quiz);
        jobs.Find(a.Id, users[0])!.Step.ShouldBe(SessionReviewStep.Quiz);

        jobs.Fail(a.Id, AiErrors.Timeout);
        jobs.Report(a.Id, SessionReviewStep.Flashcards); // đã kết thúc ⇒ bỏ qua
        var failed = jobs.Find(a.Id, users[0])!;
        failed.Step.ShouldBe(SessionReviewStep.Failed);
        failed.ErrorCode.ShouldBe(AiErrors.Timeout.Code);
        failed.ErrorMessage.ShouldNotBeNullOrWhiteSpace();
        jobs.Find(c.Id, users[2])!.QueuePosition.ShouldBe(1);
    }

    [Fact]
    public void OtherUser_CannotSee_FinishedJobsExpire()
    {
        var jobs = new SessionReviewJobs(_time);
        var (user, session) = (Guid.NewGuid(), Guid.NewGuid());
        var job = jobs.Enqueue(Plan(user, session), "m").Value;

        jobs.Find(job.Id, Guid.NewGuid()).ShouldBeNull();
        jobs.Latest(Guid.NewGuid(), session).ShouldBeNull();

        jobs.Begin(job.Id);
        jobs.Complete(job.Id, null!);
        _time.Advance(SessionReviewJobs.Retention + TimeSpan.FromMinutes(1));
        jobs.Latest(user, session).ShouldBeNull();
    }
}
