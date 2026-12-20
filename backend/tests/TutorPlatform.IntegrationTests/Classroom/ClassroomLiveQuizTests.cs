using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Fake;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Classroom;

/// <summary>
/// Kiểm tra nhanh trong lớp (Đợt 4, AI giả): gia sư bắt đầu qua REST, AI soạn từ lời giảng 10 phút gần nhất (hoặc tài liệu),
/// cả phòng nhận <c>LiveQuizStarted</c> không kèm đáp án, học viên trả lời qua hub, bảng xếp hạng phát realtime, đáp án lộ khi
/// câu đóng, gia sư dừng sớm được.
/// </summary>
public class ClassroomLiveQuizTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Lựa chọn có nội dung: lựa chọn trơn "A".."D" bị QuizQuality (Đợt 20) chặn như đầu ra lỗi của model.
    private static readonly string[] Options = ["x = 1", "x = 2", "x = 3", "x = 4"];
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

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

    private static string QuizJson(int correct = 1) =>
        JsonSerializer.Serialize(
            new
            {
                questions = Enumerable
                    .Range(1, 3)
                    .Select(i => new
                    {
                        question = $"Câu {i}: nghiệm của phương trình bậc hai?",
                        options = Options,
                        correctIndex = correct,
                        explanation = "Dùng công thức nghiệm.",
                    }),
            },
            Web
        );

    private async Task<(BookingSession Session, Guid Student)> LessonAsync()
    {
        var student = await _s.StudentAsync("Học viên Quiz");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        var target = session.StartsAt + TimeSpan.FromMinutes(12);
        var now = Factory.Time.GetUtcNow();
        if (target > now)
        {
            Factory.Time.Advance(target - now);
        }

        return (session, student);
    }

    private async Task AddLectureAsync(Guid sessionId, Guid speaker, TimeSpan ago, string text)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = Factory.Time.GetUtcNow();
        db.Add(
            LectureSegment.Create(
                ClassroomRoomRef.Session(sessionId),
                speaker,
                now - ago - TimeSpan.FromSeconds(15),
                now - ago,
                text,
                now
            )
        );
        await db.SaveChangesAsync(Ct);
    }

    private async Task<HttpResponseMessage> StartAsync(Guid session, string token)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/classroom/sessions/{session}/live-quiz"
        );
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var client = Factory.CreateClient();
        return await client.SendAsync(request, Ct);
    }

    private Task<HubClient> HubAsync(string token) =>
        HubClient.ConnectAsync(Factory, ClassroomHub.Path, token);

    /// <summary>
    /// Đợt 19 — chế độ demo nhanh: <c>AI:LiveQuiz:FastDemo</c> (chỉ Ollama) đặt <see cref="AiSettings.LiveQuizModel"/>;
    /// câu hỏi được soạn bằng model đó (3B) thay cho model chat.
    /// </summary>
    [Fact]
    public async Task Start_FastDemoModel_UsedForQuiz()
    {
        var (session, _) = await LessonAsync();
        await AddLectureAsync(
            session.Id,
            _s.Tutor.UserId,
            TimeSpan.FromMinutes(2),
            "Biệt thức delta bằng b bình phương trừ bốn a c."
        );
        using var host = Factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(services =>
            {
                services.RemoveAll<AiSettings>();
                services.AddSingleton(sp =>
                    sp.GetRequiredService<IOptions<AiOptions>>().Value.ToSettings() with
                    {
                        LiveQuizModel = "qwen2.5:3b-instruct",
                    }
                );
            })
        );
        var fake = host.Services.GetRequiredService<FakeAiBehavior>();
        fake.Reply = QuizJson();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/classroom/sessions/{session.Id}/live-quiz"
        );
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _s.TutorToken());
        using var client = host.CreateClient();

        using var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync(Ct)
        );
        fake.LastOptions.ShouldNotBeNull().ModelId.ShouldBe("qwen2.5:3b-instruct");
    }

    [Fact]
    public async Task TutorStarts_FromRecentLecture_StudentAnswers_LeaderboardBroadcast_AnswerRevealedAfterClose()
    {
        var (session, student) = await LessonAsync();
        var id = session.Id;
        var tutorToken = _s.TutorToken();
        var studentToken = _s.StudentToken(student);
        var tutorId = _s.Tutor.UserId;
        // Đoạn trong 10 phút gần nhất được dùng; đoạn cũ hơn bị bỏ.
        await AddLectureAsync(
            id,
            tutorId,
            TimeSpan.FromMinutes(2),
            "Biệt thức delta bằng b bình phương trừ bốn a c."
        );
        await AddLectureAsync(
            id,
            tutorId,
            TimeSpan.FromMinutes(30),
            "Nội dung cũ về hình học không gian."
        );
        await using var tutor = await HubAsync(tutorToken);
        await using var learner = await HubAsync(studentToken);
        await tutor.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);
        await learner.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);

        // Học viên không bắt đầu được.
        await PaymentScenario.ShouldBeProblemAsync(
            await StartAsync(id, studentToken),
            HttpStatusCode.Forbidden,
            "classroom.live_quiz_tutor_only"
        );

        Factory.FakeAi.Reply = QuizJson(correct: 2);
        JsonElement started;
        using (var ok = await StartAsync(id, tutorToken))
        {
            ok.StatusCode.ShouldBe(HttpStatusCode.OK, await ok.Content.ReadAsStringAsync(Ct));
            started = await TutorApi.ReadAsync(ok);
        }

        // Gia sư thấy đáp án; nguồn là lời giảng gần đây.
        started.GetProperty("source").GetString().ShouldBe("lecture");
        started.GetProperty("questions").GetArrayLength().ShouldBe(3);
        started.GetProperty("questions")[0].GetProperty("correctIndex").GetInt32().ShouldBe(2);
        var prompt = string.Join("\n", Factory.FakeAi.LastMessages!.Select(m => m.Text));
        prompt.ShouldContain("Biệt thức Δ bằng b² trừ bốn a c"); // chuẩn hoá thuật ngữ (Đợt 8)
        prompt.ShouldNotContain("hình học không gian");
        // Mặc định (AI:LiveQuiz:FastDemo tắt): không đổi model, client dùng AI:ChatModel.
        Factory.FakeAi.LastOptions.ShouldNotBeNull().ModelId.ShouldBeNull();

        // Học viên nhận sự kiện KHÔNG kèm đáp án.
        var pushed = await learner.WaitForAsync(RealtimeEventNames.LiveQuizStarted);
        var quizId = pushed.GetProperty("quizId").GetGuid();
        quizId.ShouldBe(started.GetProperty("quizId").GetGuid());
        var q0 = pushed.GetProperty("questions")[0];
        q0.GetProperty("correctIndex").ValueKind.ShouldBe(JsonValueKind.Null);
        q0.GetProperty("explanation").ValueKind.ShouldBe(JsonValueKind.Null);
        pushed.GetProperty("leaderboard").GetArrayLength().ShouldBe(1);

        // Bấm lần nữa khi đang chạy ⇒ 409.
        await PaymentScenario.ShouldBeProblemAsync(
            await StartAsync(id, tutorToken),
            HttpStatusCode.Conflict,
            "classroom.live_quiz_active"
        );

        // Trong đếm ngược: câu chưa mở.
        (
            await Should.ThrowAsync<HubException>(() =>
                learner.Connection.InvokeAsync<JsonElement>("AnswerLiveQuiz", id, quizId, 0, 2, Ct)
            )
        ).Message.ShouldContain("classroom.live_quiz_not_open");

        Factory.Time.Advance(LiveQuizRules.Countdown + TimeSpan.FromSeconds(5));
        var result = await learner.Connection.InvokeAsync<JsonElement>(
            "AnswerLiveQuiz",
            id,
            quizId,
            0,
            2,
            Ct
        );
        result.GetProperty("correct").GetBoolean().ShouldBeTrue();
        // 20 giây, còn 15 giây ⇒ 100 + floor(50 * 15/20) = 137.
        result.GetProperty("points").GetInt32().ShouldBe(137);
        var scores = await tutor.WaitForAsync(RealtimeEventNames.LiveQuizScoresChanged);
        var leader = scores.GetProperty("leaderboard")[0];
        leader.GetProperty("userId").GetGuid().ShouldBe(student);
        leader.GetProperty("name").GetString().ShouldBe("Học viên Quiz");
        leader.GetProperty("score").GetInt32().ShouldBe(137);
        leader.GetProperty("rank").GetInt32().ShouldBe(1);
        scores.GetProperty("answeredCounts")[0].GetInt32().ShouldBe(1);

        // Trả lời lại ⇒ 409; gia sư không trả lời.
        (
            await Should.ThrowAsync<HubException>(() =>
                learner.Connection.InvokeAsync<JsonElement>("AnswerLiveQuiz", id, quizId, 0, 1, Ct)
            )
        ).Message.ShouldContain("classroom.live_quiz_already_answered");
        (
            await Should.ThrowAsync<HubException>(() =>
                tutor.Connection.InvokeAsync<JsonElement>("AnswerLiveQuiz", id, quizId, 0, 2, Ct)
            )
        ).Message.ShouldContain("classroom.live_quiz_students_only");

        // Câu 0 còn mở: học viên chưa thấy đáp án; sau khi đóng thì thấy, kèm câu mình đã trả lời.
        var during = await learner.Connection.InvokeAsync<JsonElement>("GetLiveQuiz", id, Ct);
        during
            .GetProperty("questions")[0]
            .GetProperty("correctIndex")
            .ValueKind.ShouldBe(JsonValueKind.Null);
        Factory.Time.Advance(LiveQuizRules.QuestionTime);
        var after = await learner.Connection.InvokeAsync<JsonElement>("GetLiveQuiz", id, Ct);
        after.GetProperty("questions")[0].GetProperty("correctIndex").GetInt32().ShouldBe(2);
        after
            .GetProperty("questions")[1]
            .GetProperty("correctIndex")
            .ValueKind.ShouldBe(JsonValueKind.Null);
        after.GetProperty("myAnswers")[0].GetProperty("points").GetInt32().ShouldBe(137);

        // Quiz được lưu thành học liệu của gia sư (gắn booking, không chia sẻ).
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var item = await db.StudyItems.SingleAsync(i => i.OwnerId == tutorId, Ct);
        item.Kind.ShouldBe(StudyItemKind.Quiz);
        item.BookingId.ShouldBe(session.BookingId);
        item.SharedWithBooking.ShouldBeFalse();
    }

    [Fact]
    public async Task NoLecture_UsesSessionMaterials_NoMaterials_Returns400()
    {
        var (session, _) = await LessonAsync();
        var tutorToken = _s.TutorToken();
        Factory.FakeAi.Reply = QuizJson();

        await PaymentScenario.ShouldBeProblemAsync(
            await StartAsync(session.Id, tutorToken),
            HttpStatusCode.BadRequest,
            "classroom.live_quiz_no_source"
        );

        // Lời giảng cũ hơn 10 phút vẫn là nguồn "tài liệu buổi học" (lời giảng cả buổi), không phải "lời giảng gần đây".
        await AddLectureAsync(
            session.Id,
            _s.Tutor.UserId,
            TimeSpan.FromMinutes(11),
            "Hệ thức Vi-ét: tổng hai nghiệm bằng trừ b chia a."
        );
        using var ok = await StartAsync(session.Id, tutorToken);
        ok.StatusCode.ShouldBe(HttpStatusCode.OK, await ok.Content.ReadAsStringAsync(Ct));
        (await TutorApi.ReadAsync(ok)).GetProperty("source").GetString().ShouldBe("materials");
    }

    [Fact]
    public async Task TutorStopsEarly_EveryoneNotified_AnswersRejected_OutsiderGets404()
    {
        var (session, student) = await LessonAsync();
        var id = session.Id;
        var tutorToken = _s.TutorToken();
        await AddLectureAsync(
            id,
            _s.Tutor.UserId,
            TimeSpan.FromMinutes(1),
            "Phân tích đa thức thành nhân tử."
        );
        await using var tutor = await HubAsync(tutorToken);
        await using var learner = await HubAsync(_s.StudentToken(student));
        await tutor.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);
        await learner.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);

        var outsider = await _s.StudentAsync("Người ngoài");
        await PaymentScenario.ShouldBeProblemAsync(
            await StartAsync(id, _s.StudentToken(outsider)),
            HttpStatusCode.NotFound,
            "classroom.session_not_found"
        );

        Factory.FakeAi.Reply = QuizJson();
        using (var ok = await StartAsync(id, tutorToken))
        {
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var quizId = (await learner.WaitForAsync(RealtimeEventNames.LiveQuizStarted))
            .GetProperty("quizId")
            .GetGuid();
        (
            await Should.ThrowAsync<HubException>(() =>
                learner.Connection.InvokeAsync<JsonElement>("StopLiveQuiz", id, Ct)
            )
        ).Message.ShouldContain("classroom.live_quiz_tutor_only");

        await tutor.Connection.InvokeAsync<JsonElement>("StopLiveQuiz", id, Ct);
        (await learner.WaitForAsync(RealtimeEventNames.LiveQuizEnded))
            .GetProperty("quizId")
            .GetGuid()
            .ShouldBe(quizId);
        Factory.Time.Advance(LiveQuizRules.Countdown + TimeSpan.FromSeconds(1));
        (
            await Should.ThrowAsync<HubException>(() =>
                learner.Connection.InvokeAsync<JsonElement>("AnswerLiveQuiz", id, quizId, 0, 1, Ct)
            )
        ).Message.ShouldContain("classroom.live_quiz_not_open");

        // Dừng rồi thì bắt đầu lần mới được ngay.
        using var again = await StartAsync(id, tutorToken);
        again.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
