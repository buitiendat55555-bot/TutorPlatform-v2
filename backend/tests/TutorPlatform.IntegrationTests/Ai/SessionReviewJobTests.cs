using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ai;

/// <summary>
/// Đợt 8 — bài ôn chạy nền (<c>POST /api/ai/session-reviews/jobs</c>): trả 202 ngay, worker nền soạn thẻ rồi quiz, app hỏi
/// trạng thái (theo id hoặc "mới nhất của buổi"), xong/lỗi có thông báo cho học viên dù đã rời màn hình.
/// </summary>
public class SessionReviewJobTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Jobs = "/api/ai/session-reviews/jobs";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
        Factory.FakeAi.Reset();
    }

    public override ValueTask DisposeAsync()
    {
        Factory.FakeAi.Reset();
        GC.SuppressFinalize(this);
        return base.DisposeAsync();
    }

    private void MoveTo(DateTimeOffset target)
    {
        var now = Factory.Time.GetUtcNow();
        if (target > now)
        {
            Factory.Time.Advance(target - now);
        }
    }

    /// <summary>Buổi 1-1 đã hết giờ, có lời giảng.</summary>
    private async Task<(BookingSession Session, Guid Student)> EndedLessonWithLectureAsync()
    {
        var student = await _s.StudentAsync("Học viên Mai");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        MoveTo(session.StartsAt + TimeSpan.FromMinutes(2));
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = Factory.Time.GetUtcNow();
            db.LectureSegments.Add(
                LectureSegment.Create(
                    ClassroomRoomRef.Session(session.Id),
                    _s.Tutor.UserId,
                    now,
                    now.AddSeconds(20),
                    "Phương trình có nghiệm khi đen ta lớn hơn hoặc bằng không.",
                    now
                )
            );
            await db.SaveChangesAsync(Ct);
        }

        MoveTo(session.EndsAt.AddMinutes(1));
        return (session, student);
    }

    /// <summary>Hỏi trạng thái tới khi xong/lỗi (worker nền thật, AI giả).</summary>
    private async Task<JsonElement> WaitFinishedAsync(Guid jobId, string token)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);
        while (true)
        {
            var job = await _s.SendOkAsync(HttpMethod.Get, $"{Jobs}/{jobId}", token);
            if (job.GetProperty("step").GetString() is "Done" or "Failed")
            {
                return job;
            }

            DateTime.UtcNow.ShouldBeLessThan(deadline, "việc soạn bài ôn không xong trong 30 giây");
            await Task.Delay(50, Ct);
        }
    }

    private async Task<List<Notification>> NotificationsAsync(Guid user)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Notifications.Where(n => n.UserId == user).ToListAsync(Ct);
    }

    [Fact]
    public async Task Start_Returns202_WorkerFinishes_ReviewInStatus_NotificationSent_LatestResumes()
    {
        var (session, student) = await EndedLessonWithLectureAsync();
        var token = _s.StudentToken(student);

        var started = await _s.SendOkAsync(
            HttpMethod.Post,
            Jobs,
            token,
            new { sessionId = session.Id },
            HttpStatusCode.Accepted
        );
        var jobId = started.GetProperty("id").GetGuid();
        started.GetProperty("sessionId").GetGuid().ShouldBe(session.Id);
        started
            .GetProperty("step")
            .GetString()
            .ShouldBeOneOf("Queued", "Reading", "Flashcards", "Quiz", "Done");

        var done = await WaitFinishedAsync(jobId, token);
        done.GetProperty("step").GetString().ShouldBe("Done", done.ToString());
        var review = done.GetProperty("review");
        review
            .GetProperty("flashcards")
            .GetProperty("flashcards")
            .GetProperty("cards")
            .GetArrayLength()
            .ShouldBeGreaterThan(0);
        review.GetProperty("quiz").GetProperty("kind").GetString().ShouldBe("Quiz");
        done.GetProperty("errorCode").ValueKind.ShouldBe(JsonValueKind.Null);

        // Rời màn rồi quay lại: "mới nhất của buổi" trả đúng việc đó kèm kết quả.
        var latest = await _s.SendOkAsync(
            HttpMethod.Get,
            $"{Jobs}/latest?sessionId={session.Id}",
            token
        );
        latest.GetProperty("id").GetGuid().ShouldBe(jobId);
        latest.GetProperty("step").GetString().ShouldBe("Done");

        // Thông báo "bài ôn đã sẵn sàng" kèm id buổi để mở đúng màn.
        var ready = (await NotificationsAsync(student)).Single(n =>
            n.Type == NotificationType.SessionReviewReady
        );
        ready.Title.ShouldBe("Bài ôn đã sẵn sàng");
        ready.Data!.ShouldContain(session.Id.ToString());

        // Học viên khác: không thấy việc của người này (IDOR ⇒ 404).
        var outsider = _s.StudentToken(await _s.StudentAsync("Người ngoài"));
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Get, $"{Jobs}/{jobId}", outsider),
            HttpStatusCode.NotFound,
            "ai.review_job_not_found"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Get, $"{Jobs}/latest?sessionId={session.Id}", outsider),
            HttpStatusCode.NotFound,
            "ai.review_job_not_found"
        );
    }

    [Fact]
    public async Task AiFails_JobFailed_WithReason_AndFailureNotification()
    {
        var (session, student) = await EndedLessonWithLectureAsync();
        var token = _s.StudentToken(student);
        // Máy AI "sẵn sàng" lúc bấm nhưng hỏng khi soạn.
        Factory.FakeAi.ThrowOnStart = new HttpRequestException("ollama down");

        var started = await _s.SendOkAsync(
            HttpMethod.Post,
            Jobs,
            token,
            new { sessionId = session.Id },
            HttpStatusCode.Accepted
        );
        var failed = await WaitFinishedAsync(started.GetProperty("id").GetGuid(), token);

        failed.GetProperty("step").GetString().ShouldBe("Failed");
        failed.GetProperty("errorCode").GetString().ShouldStartWith("ai.");
        failed.GetProperty("errorMessage").GetString().ShouldNotBeNullOrWhiteSpace();
        failed.GetProperty("review").ValueKind.ShouldBe(JsonValueKind.Null);
        (await NotificationsAsync(student))
            .Single(n => n.Type == NotificationType.SessionReviewFailed)
            .Body.ShouldContain("Bạn có thể thử lại");
    }

    [Fact]
    public async Task UnexpectedCrash_JobFailed_AndFailureNotificationSavedFromFreshScope()
    {
        // Đợt 9: ngoại lệ bất ngờ (không phải lỗi mạng) lọt khỏi bộ sinh ⇒ worker báo lỗi trong scope DI mới.
        var (session, student) = await EndedLessonWithLectureAsync();
        var token = _s.StudentToken(student);
        Factory.FakeAi.ThrowOnStart = new InvalidOperationException("lỗi bất ngờ");

        var started = await _s.SendOkAsync(
            HttpMethod.Post,
            Jobs,
            token,
            new { sessionId = session.Id },
            HttpStatusCode.Accepted
        );
        var failed = await WaitFinishedAsync(started.GetProperty("id").GetGuid(), token);
        failed.GetProperty("step").GetString().ShouldBe("Failed");

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (
            !(await NotificationsAsync(student)).Any(n =>
                n.Type == NotificationType.SessionReviewFailed
            )
        )
        {
            DateTime.UtcNow.ShouldBeLessThan(deadline, "chưa có thông báo lỗi");
            await Task.Delay(50, Ct);
        }
    }

    [Fact]
    public async Task Rules_CheckedImmediately_NotEnded409_Outsider404_Tutor403_AiDown503()
    {
        var student = await _s.StudentAsync("Học viên Hoa");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        MoveTo(session.StartsAt + TimeSpan.FromMinutes(2));

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                Jobs,
                _s.StudentToken(student),
                new { sessionId = session.Id }
            ),
            HttpStatusCode.Conflict,
            "ai.review_not_ended"
        );

        MoveTo(session.EndsAt.AddMinutes(1));
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                Jobs,
                _s.StudentToken(student),
                new { sessionId = session.Id }
            ),
            HttpStatusCode.BadRequest,
            "ai.review_no_lecture"
        );

        var outsider = _s.StudentToken(await _s.StudentAsync("Người ngoài"));
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, Jobs, outsider, new { sessionId = session.Id }),
            HttpStatusCode.NotFound,
            "classroom.session_not_found"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                Jobs,
                _s.TutorToken(),
                new { sessionId = session.Id }
            ),
            HttpStatusCode.Forbidden
        );

        Factory.FakeAi.Reachable = false;
        Factory.Time.Advance(TimeSpan.FromMinutes(1)); // hết hạn bộ nhớ đệm tình trạng máy AI
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                Jobs,
                _s.StudentToken(student),
                new { sessionId = session.Id }
            ),
            HttpStatusCode.ServiceUnavailable
        );

        // Chưa từng tạo việc cho buổi này.
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Get,
                $"{Jobs}/latest?sessionId={session.Id}",
                _s.StudentToken(student)
            ),
            HttpStatusCode.NotFound,
            "ai.review_job_not_found"
        );
    }
}
