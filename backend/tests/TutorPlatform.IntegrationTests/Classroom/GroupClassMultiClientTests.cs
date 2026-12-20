using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Classroom;

/// <summary>
/// Đợt 5 — thay một phần cho buổi thử trên nhiều điện thoại thật: lớp nhóm 3–5 người (1 gia sư + 2–4 học viên) với một
/// client SignalR thật cho mỗi người. Kiểm: ai vào sau thấy đủ người trước, người trước nhận <c>PeerJoined</c>; tín hiệu WebRTC
/// mesh đủ mọi cặp và chỉ tới đúng người; cảm xúc tới cả phòng; rời phòng/mất kết nối ⇒ <c>PeerLeft</c>, vào lại được; kiểm tra
/// nhanh với 4 học viên trả lời đồng thời, bảng xếp hạng đúng thứ tự, học viên mất kết nối giữa bài vào lại vẫn giữ câu đã trả
/// lời, gia sư dừng ⇒ mọi máy nhận <c>LiveQuizEnded</c>. Không kiểm được ở đây: âm thanh/hình ảnh WebRTC thật và mạng Wi-Fi.
/// </summary>
public class GroupClassMultiClientTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Api = "/api/group-classes";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    // Lựa chọn có nội dung: lựa chọn trơn "A".."D" bị QuizQuality (Đợt 20) chặn như đầu ra lỗi của model.
    private static readonly string[] Options = ["x = 1", "x = 2", "x = 3", "x = 4"];

    private static readonly int[] Choices = [1, 0, 1, 3];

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

    /// <summary>Lớp 4 chỗ với <paramref name="students"/> học viên đã đặt chỗ; đồng hồ ở 5 phút trước giờ học.</summary>
    private async Task<(Guid Id, List<Guid> Students)> ClassAsync(int students)
    {
        var start = _s.Start();
        var created = await _s.SendOkAsync(
            HttpMethod.Post,
            Api,
            _s.TutorToken(),
            new
            {
                title = "Ôn tập phương trình bậc hai",
                description = "Lớp nhóm nhỏ",
                subjectId = _s.MathId,
                startsAt = start,
                durationMinutes = 60,
                capacity = 4,
                pricePerStudent = 100_000m,
            },
            HttpStatusCode.Created
        );
        var id = created.GetProperty("id").GetGuid();
        var ids = new List<Guid>();
        for (var i = 0; i < students; i++)
        {
            var student = await _s.StudentAsync($"Học viên {i + 1}");
            await PaymentScenario.ShouldSucceedAsync(
                await _s.SendAsync(HttpMethod.Post, $"{Api}/{id}/enroll", _s.StudentToken(student))
            );
            ids.Add(student);
        }

        var target = start.AddMinutes(-5);
        var now = Factory.Time.GetUtcNow();
        if (target > now)
        {
            Factory.Time.Advance(target - now);
        }

        return (id, ids);
    }

    private Task<HubClient> HubAsync(string token) =>
        HubClient.ConnectAsync(Factory, ClassroomHub.Path, token);

    private static Task<JsonElement> JoinAsync(HubClient hub, Guid room) =>
        hub.Connection.InvokeAsync<JsonElement>("JoinSession", room, Ct);

    private static Func<JsonElement, bool> From(Guid user) =>
        e => e.GetProperty("fromUserId").GetGuid() == user;

    private static Func<JsonElement, bool> Peer(Guid user) =>
        e => e.GetProperty("userId").GetGuid() == user;

    [Theory]
    [InlineData(2)] // 3 người
    [InlineData(3)] // 4 người
    [InlineData(4)] // 5 người: lớp đầy
    public async Task Room_ThreeToFivePeople_JoinOrder_FullMesh_Reactions_LeaveRejoin_Disconnect(
        int studentCount
    )
    {
        var (id, students) = await ClassAsync(studentCount);
        var users = new List<Guid> { _s.Tutor.UserId };
        users.AddRange(students);
        var hubs = new List<HubClient> { await HubAsync(_s.TutorToken()) };
        foreach (var student in students)
        {
            hubs.Add(await HubAsync(_s.StudentToken(student)));
        }

        try
        {
            // Vào lần lượt: người thứ i thấy i+1 người (gồm mình); mọi người đã vào trước nhận PeerJoined của người mới.
            for (var i = 0; i < hubs.Count; i++)
            {
                var joined = await JoinAsync(hubs[i], id);
                joined
                    .GetProperty("participants")
                    .EnumerateArray()
                    .Select(p => p.GetProperty("userId").GetGuid())
                    .ShouldBe(users.Take(i + 1), ignoreOrder: true);
                for (var j = 0; j < i; j++)
                {
                    await hubs[j].WaitForAsync(RealtimeEventNames.PeerJoined, Peer(users[i]));
                }
            }

            // Mesh đủ mọi cặp: người vào sau gửi offer tới từng người vào trước (đúng quy ước của app). Mỗi người nhận
            // đúng số offer từ đúng người gửi, không ai nhận offer không phải của mình.
            for (var i = 1; i < hubs.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    await hubs[i]
                        .Connection.InvokeAsync(
                            "SendSignal",
                            id,
                            new
                            {
                                type = "offer",
                                payload = new { sdp = $"{i}->{j}" },
                                toUserId = users[j],
                            },
                            Ct
                        );
                }
            }

            for (var j = 0; j < hubs.Count; j++)
            {
                for (var i = j + 1; i < hubs.Count; i++)
                {
                    var offer = await hubs[j]
                        .WaitForAsync(RealtimeEventNames.SignalReceived, From(users[i]));
                    offer
                        .GetProperty("payload")
                        .GetProperty("sdp")
                        .GetString()
                        .ShouldBe($"{i}->{j}");
                }
            }

            foreach (var hub in hubs)
            {
                await hub.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
            }

            // Học viên cuối giơ tay: mọi người khác nhận, chính mình không nhận lại.
            var last = hubs[^1];
            await last.Connection.InvokeAsync("SendReaction", id, "raise_hand", Ct);
            foreach (var hub in hubs.SkipLast(1))
            {
                await hub.WaitForAsync(RealtimeEventNames.ReactionReceived, From(users[^1]));
            }

            await last.ShouldNotReceiveAsync(RealtimeEventNames.ReactionReceived);

            // Học viên 1 rời phòng ⇒ mọi người còn lại nhận PeerLeft; vào lại ⇒ PeerJoined và thấy đủ người.
            await hubs[1].Connection.InvokeAsync("LeaveSession", id, Ct);
            foreach (var (hub, k) in hubs.Select((h, k) => (h, k)).Where(x => x.k != 1))
            {
                await hub.WaitForAsync(RealtimeEventNames.PeerLeft, Peer(users[1]));
            }

            var rejoined = await JoinAsync(hubs[1], id);
            rejoined.GetProperty("participants").GetArrayLength().ShouldBe(users.Count);
            foreach (var (hub, _) in hubs.Select((h, k) => (h, k)).Where(x => x.k != 1))
            {
                await hub.WaitForAsync(RealtimeEventNames.PeerJoined, Peer(users[1]));
            }

            // Mất kết nối đột ngột (tắt app, rớt Wi-Fi) ⇒ người còn lại nhận PeerLeft.
            var dropped = hubs[^1];
            hubs.RemoveAt(hubs.Count - 1);
            await dropped.DisposeAsync();
            foreach (var hub in hubs)
            {
                await hub.WaitForAsync(RealtimeEventNames.PeerLeft, Peer(users[^1]));
            }
        }
        finally
        {
            foreach (var hub in hubs)
            {
                await hub.DisposeAsync();
            }
        }
    }

    private static string QuizJson(int correct) =>
        JsonSerializer.Serialize(
            new
            {
                questions = Enumerable
                    .Range(1, LiveQuizRules.QuestionCount)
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

    private async Task<HttpResponseMessage> StartQuizAsync(Guid room)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/classroom/sessions/{room}/live-quiz"
        );
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _s.TutorToken());
        using var client = Factory.CreateClient();
        return await client.SendAsync(request, Ct);
    }

    [Fact]
    public async Task LiveQuiz_FourStudents_ConcurrentAnswers_Leaderboard_ReconnectMidQuiz_Stop()
    {
        var (id, students) = await ClassAsync(4);
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = Factory.Time.GetUtcNow();
            db.Add(
                LectureSegment.Create(
                    ClassroomRoomRef.Group(id),
                    _s.Tutor.UserId,
                    now - TimeSpan.FromMinutes(2),
                    now - TimeSpan.FromMinutes(1),
                    "Biệt thức delta bằng b bình phương trừ bốn a c; delta dương thì có hai nghiệm.",
                    now
                )
            );
            await db.SaveChangesAsync(Ct);
        }

        await using var tutor = await HubAsync(_s.TutorToken());
        var learners = new List<HubClient>();
        foreach (var student in students)
        {
            learners.Add(await HubAsync(_s.StudentToken(student)));
        }

        try
        {
            await JoinAsync(tutor, id);
            foreach (var learner in learners)
            {
                await JoinAsync(learner, id);
            }

            Factory.FakeAi.Reply = QuizJson(correct: 1);
            using (var ok = await StartQuizAsync(id))
            {
                ok.StatusCode.ShouldBe(HttpStatusCode.OK, await ok.Content.ReadAsStringAsync(Ct));
            }

            // Mọi học viên nhận đề, không kèm đáp án; bảng xếp hạng có đủ 4 học viên.
            Guid quizId = default;
            foreach (var learner in learners)
            {
                var started = await learner.WaitForAsync(RealtimeEventNames.LiveQuizStarted);
                quizId = started.GetProperty("quizId").GetGuid();
                started
                    .GetProperty("questions")[0]
                    .GetProperty("correctIndex")
                    .ValueKind.ShouldBe(JsonValueKind.Null);
                started.GetProperty("leaderboard").GetArrayLength().ShouldBe(4);
            }

            await tutor.WaitForAsync(RealtimeEventNames.LiveQuizStarted);
            Factory.Time.Advance(LiveQuizRules.Countdown + TimeSpan.FromSeconds(1));

            // 4 học viên chạm đáp án cùng lúc: học viên 1 và 3 đúng (B), 2 và 4 sai.
            var results = await Task.WhenAll(
                learners.Select(
                    (l, k) =>
                        l.Connection.InvokeAsync<JsonElement>(
                            "AnswerLiveQuiz",
                            id,
                            quizId,
                            0,
                            Choices[k],
                            Ct
                        )
                )
            );
            results
                .Select(r => r.GetProperty("correct").GetBoolean())
                .ShouldBe([true, false, true, false]);
            results[1].GetProperty("points").GetInt32().ShouldBe(0);
            results[0].GetProperty("points").GetInt32().ShouldBeGreaterThan(100);

            // Gia sư cuối cùng thấy 4/4 đã trả lời; hai người đúng đứng đầu.
            var scores = await tutor.WaitForAsync(
                RealtimeEventNames.LiveQuizScoresChanged,
                e => e.GetProperty("answeredCounts")[0].GetInt32() == 4
            );
            var board = scores.GetProperty("leaderboard").EnumerateArray().ToList();
            board.Count.ShouldBe(4);
            board
                .Take(2)
                .Select(b => b.GetProperty("userId").GetGuid())
                .ShouldBe([students[0], students[2]], ignoreOrder: true);
            board.Take(2).ShouldAllBe(b => b.GetProperty("rank").GetInt32() == 1);
            board.Skip(2).ShouldAllBe(b => b.GetProperty("score").GetInt32() == 0);

            // Học viên 2 rớt mạng giữa bài rồi vào lại: vẫn thấy đúng câu đang chạy và câu mình đã trả lời.
            await learners[1].DisposeAsync();
            learners[1] = await HubAsync(_s.StudentToken(students[1]));
            await JoinAsync(learners[1], id);
            var resumed = await learners[1]
                .Connection.InvokeAsync<JsonElement>("GetLiveQuiz", id, Ct);
            resumed.GetProperty("quizId").GetGuid().ShouldBe(quizId);
            resumed.GetProperty("stopped").GetBoolean().ShouldBeFalse();
            resumed.GetProperty("myAnswers").GetArrayLength().ShouldBe(1);
            resumed.GetProperty("myAnswers")[0].GetProperty("choice").GetInt32().ShouldBe(0);

            // Câu 2 mở: người vừa vào lại trả lời được.
            Factory.Time.Advance(LiveQuizRules.Slot);
            var second = await learners[1]
                .Connection.InvokeAsync<JsonElement>("AnswerLiveQuiz", id, quizId, 1, 1, Ct);
            second.GetProperty("correct").GetBoolean().ShouldBeTrue();

            // Gia sư dừng ⇒ cả 4 máy học viên nhận LiveQuizEnded.
            await tutor.Connection.InvokeAsync<JsonElement>("StopLiveQuiz", id, Ct);
            foreach (var learner in learners)
            {
                (await learner.WaitForAsync(RealtimeEventNames.LiveQuizEnded))
                    .GetProperty("quizId")
                    .GetGuid()
                    .ShouldBe(quizId);
            }
        }
        finally
        {
            foreach (var learner in learners)
            {
                await learner.DisposeAsync();
            }
        }
    }
}
