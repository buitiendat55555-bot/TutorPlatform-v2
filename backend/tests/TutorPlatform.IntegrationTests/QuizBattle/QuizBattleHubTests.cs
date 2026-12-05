using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.QuizBattle;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.QuizBattle;
using TutorPlatform.Domain.Users;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.QuizBattle;

/// <summary>
/// <c>/hubs/quiz-battle</c> qua hai <c>HubConnection</c> thật trên TestServer, đồng hồ giả: đi trọn một trận (đúng/sai,
/// thưởng tốc độ, hết giờ), nộp trễ/nộp hai lần, mất kết nối + nối lại + xử thua, người ngoài/Tutor/Admin bị chặn,
/// kết quả chỉ ghi và phát SAU khi commit (XP, huy hiệu, bảng xếp hạng).
/// </summary>
public class QuizBattleHubTests(ApiFactory factory) : QuizBattleTestBase(factory)
{
    private static readonly TimeSpan Countdown = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan Question = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(30);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await Factory.SeedReferenceDataAsync();
    }

    /// <summary>
    /// Dọn phòng còn sót của test này (client đã đóng ⇒ hẹn giờ chờ nối lại chạy bằng đồng hồ giả): tiến giờ tới khi engine
    /// không còn phòng, để không rò hẹn giờ/phòng sang test sau (engine là singleton của host dùng chung).
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        var engine = Factory.Services.GetRequiredService<QuizBattleEngine>();
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (engine.RoomCount > 0 && DateTime.UtcNow < deadline)
        {
            Factory.Time.Advance(Grace + TimeSpan.FromSeconds(1));
            await Task.Delay(50);
        }

        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    private sealed class Duel : IAsyncDisposable
    {
        public required Student Alice { get; init; }

        public required Student Bob { get; init; }

        public required Guid MatchId { get; init; }

        public required HubClient A { get; init; }

        public required HubClient B { get; init; }

        /// <summary>Câu 0 đã được phát cho cả hai (sự kiện đã tiêu thụ ở <c>StartedAsync</c>).</summary>
        public JsonElement FirstQuestion { get; set; }

        public async ValueTask DisposeAsync()
        {
            await A.DisposeAsync();
            await B.DisposeAsync();
        }
    }

    private Task<HubClient> ConnectAsync(Student student) =>
        HubClient.ConnectAsync(Factory, QuizBattleHub.Path, student.Token);

    private static Task<JsonElement> JoinMatchAsync(HubClient client, Guid matchId) =>
        client.Connection.InvokeAsync<JsonElement>("JoinMatch", matchId, Ct);

    private static Task<JsonElement> SubmitAsync(HubClient client, int index, int choice) =>
        client.Connection.InvokeAsync<JsonElement>("SubmitAnswer", index, choice, Ct);

    /// <summary>Alice tạo phòng, Bob vào bằng mã (Alice nhận OpponentJoined), cả hai vào phòng hub.</summary>
    private async Task<Duel> PairAsync(string? subject = "toan")
    {
        var alice = await StudentAsync("Alice");
        var bob = await StudentAsync("Bob");
        var ticket = await CreateMatchAsync(alice, subject);
        var a = await ConnectAsync(alice);
        var b = await ConnectAsync(bob);
        var duel = new Duel
        {
            Alice = alice,
            Bob = bob,
            MatchId = IdOf(ticket),
            A = a,
            B = b,
        };

        await JoinMatchAsync(a, duel.MatchId);
        await JoinAsync(bob, CodeOf(ticket));
        var joined = await a.WaitForAsync(RealtimeEventNames.OpponentJoined);
        joined.GetProperty("userId").GetGuid().ShouldBe(bob.Id);
        joined.GetProperty("displayName").GetString().ShouldBe("Bob");
        await JoinMatchAsync(b, duel.MatchId);
        return duel;
    }

    /// <summary>Cả hai sẵn sàng, qua đếm ngược, câu 0 được phát cho cả hai.</summary>
    private async Task<Duel> StartedAsync(string? subject = "toan")
    {
        var duel = await PairAsync(subject);
        await duel.A.Connection.InvokeAsync("Ready", Ct);
        await duel.B.Connection.InvokeAsync("Ready", Ct);
        await duel.A.WaitForAsync(RealtimeEventNames.MatchStarted);
        await duel.B.WaitForAsync(RealtimeEventNames.MatchStarted);
        duel.FirstQuestion = await NextQuestionAsync(duel, 0, Countdown);
        return duel;
    }

    private static async Task<(JsonElement A, JsonElement B)> QuestionOfAsync(Duel duel, int index)
    {
        bool Is(JsonElement e) => e.GetProperty("index").GetInt32() == index;
        return (
            await duel.A.WaitForAsync(RealtimeEventNames.QuestionStarted, Is),
            await duel.B.WaitForAsync(RealtimeEventNames.QuestionStarted, Is)
        );
    }

    private async Task<JsonElement> NextQuestionAsync(Duel duel, int index, TimeSpan advance)
    {
        Factory.Time.Advance(advance);
        var (a, b) = await QuestionOfAsync(duel, index);
        a.GetProperty("text").GetString().ShouldBe(b.GetProperty("text").GetString());
        return a;
    }

    private async Task<int> CorrectIndexAsync(JsonElement question)
    {
        var text = question.GetProperty("text").GetString();
        return await WithDbAsync(db =>
            db.QuizBattleQuestions.Where(q => q.Text == text)
                .Select(q => q.CorrectIndex)
                .SingleAsync(Ct)
        );
    }

    private static async Task<JsonElement> ResultAsync(Duel duel, int index)
    {
        bool Is(JsonElement e) => e.GetProperty("index").GetInt32() == index;
        var a = await duel.A.WaitForAsync(RealtimeEventNames.QuestionResult, Is);
        var b = await duel.B.WaitForAsync(RealtimeEventNames.QuestionResult, Is);
        a.GetRawText().ShouldBe(b.GetRawText());
        return a;
    }

    private static JsonElement PlayerOf(JsonElement result, Guid user) =>
        result
            .GetProperty("players")
            .EnumerateArray()
            .Single(p => p.GetProperty("userId").GetGuid() == user);

    private static async Task ShouldFailAsync(Func<Task> call, string code)
    {
        var ex = await Should.ThrowAsync<HubException>(call);
        ex.Message.ShouldContain(code);
    }

    // ---------- Phân quyền kết nối ----------

    [Theory]
    [InlineData(Roles.Tutor)]
    [InlineData(Roles.Admin)]
    public async Task Connect_TutorAndAdmin_AreForbidden(string role)
    {
        var token = Factory.TokenFor(Guid.CreateVersion7(), role);

        var ex = await Should.ThrowAsync<HttpRequestException>(() =>
            HubClient.ConnectAsync(Factory, QuizBattleHub.Path, token)
        );

        ex.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Connect_Student_Succeeds_AndPresenceIsTrackedOnItsOwnHub()
    {
        var student = await StudentAsync();

        await using var client = await ConnectAsync(student);

        await HubClient.EventuallyAsync(
            () =>
                Factory
                    .Services.GetRequiredService<IPresenceTracker>()
                    .IsConnected(RealtimeHub.QuizBattle, student.Id),
            "Presence chưa ghi nhận kết nối Quiz Battle."
        );
    }

    [Fact]
    public async Task Outsider_CannotJoinMatch_AndReceivesNothing()
    {
        await using var duel = await PairAsync();
        var carol = await StudentAsync("Carol");
        await using var c = await ConnectAsync(carol);

        await ShouldFailAsync(() => JoinMatchAsync(c, duel.MatchId), "quiz_battle.match_not_found");
        await ShouldFailAsync(
            () => c.Connection.InvokeAsync("Ready", Ct),
            "quiz_battle.not_joined"
        );
        await ShouldFailAsync(() => SubmitAsync(c, 0, 0), "quiz_battle.not_joined");
        await ShouldFailAsync(
            () => JoinMatchAsync(c, Guid.CreateVersion7()),
            "quiz_battle.match_not_found"
        );
        // Trận chạy mà người ngoài (kết nối nhưng không ở trong group) không nhận gì.
        await duel.A.Connection.InvokeAsync("Ready", Ct);
        await duel.B.Connection.InvokeAsync("Ready", Ct);
        await duel.A.WaitForAsync(RealtimeEventNames.MatchStarted);
        await NextQuestionAsync(duel, 0, Countdown);
        await c.ShouldNotReceiveAsync(RealtimeEventNames.MatchStarted);
        await c.ShouldNotReceiveAsync(RealtimeEventNames.QuestionStarted);
        await c.ShouldNotReceiveAsync(RealtimeEventNames.PlayerReady);
    }

    [Fact]
    public async Task Ready_WithoutJoining_IsRejected()
    {
        var student = await StudentAsync();
        await using var client = await ConnectAsync(student);

        await ShouldFailAsync(
            () => client.Connection.InvokeAsync("Ready", Ct),
            "quiz_battle.not_joined"
        );
    }

    // ---------- Một trận trọn vẹn ----------

    [Fact]
    public async Task FullMatch_PlaysToTheEnd_SavesResultXpBadgesLeaderboard_OnlyAfterCommit()
    {
        await using var duel = await StartedAsync();
        var alice = duel.Alice.Id;
        var bob = duel.Bob.Id;
        var expectedAlice = 0;
        var expectedBob = 0;

        for (var i = 0; i < 5; i++)
        {
            JsonElement question;
            if (i == 0)
            {
                question = duel.FirstQuestion;
            }
            else
            {
                question = await NextQuestionAsync(duel, i, Pause);
            }

            question.GetProperty("total").GetInt32().ShouldBe(5);
            question.GetProperty("durationSeconds").GetInt32().ShouldBe(20);
            question.GetProperty("options").GetArrayLength().ShouldBe(4);
            question
                .EnumerateObject()
                .Select(p => p.Name)
                .ShouldNotContain(n =>
                    n.Contains("correct", StringComparison.OrdinalIgnoreCase)
                    || n.Contains("explanation", StringComparison.OrdinalIgnoreCase)
                );
            var deadline = question.GetProperty("deadline").GetDateTimeOffset();
            (deadline - question.GetProperty("startedAt").GetDateTimeOffset()).ShouldBe(Question);
            var correct = await CorrectIndexAsync(question);
            var wrong = (correct + 1) % 4;

            // Alice luôn đúng; câu 0 sau 10 giây (125), các câu khác tức thì (150).
            if (i == 0)
            {
                Factory.Time.Advance(TimeSpan.FromSeconds(10));
                expectedAlice += 125;
            }
            else
            {
                expectedAlice += 150;
            }

            var ack = await SubmitAsync(duel.A, i, correct);
            ack.GetProperty("questionIndex").GetInt32().ShouldBe(i);
            ack.EnumerateObject().Select(p => p.Name).ShouldNotContain("correct");
            await duel.B.WaitForAsync(
                RealtimeEventNames.OpponentAnswered,
                e =>
                    e.GetProperty("questionIndex").GetInt32() == i
                    && e.GetProperty("userId").GetGuid() == alice
            );

            if (i == 3)
            {
                // Bob bỏ qua câu này: câu chỉ đóng khi hết giờ.
                Factory.Time.Advance(Question);
            }
            else
            {
                var bobChoice = i is 2 or 4 ? correct : wrong;
                await SubmitAsync(duel.B, i, bobChoice);
                if (i is 2 or 4)
                {
                    expectedBob += 150;
                }
            }

            var result = await ResultAsync(duel, i);
            result.GetProperty("correctIndex").GetInt32().ShouldBe(correct);
            result.GetProperty("explanation").GetString().ShouldNotBeNullOrWhiteSpace();
            PlayerOf(result, alice).GetProperty("correct").GetBoolean().ShouldBeTrue();
            PlayerOf(result, alice).GetProperty("score").GetInt32().ShouldBe(expectedAlice);
            PlayerOf(result, bob).GetProperty("score").GetInt32().ShouldBe(expectedBob);
            if (i == 3)
            {
                PlayerOf(result, bob).GetProperty("choice").ValueKind.ShouldBe(JsonValueKind.Null);
                PlayerOf(result, bob).GetProperty("points").GetInt32().ShouldBe(0);
            }
        }

        var finishedA = await duel.A.WaitForAsync(RealtimeEventNames.MatchFinished);
        var finishedB = await duel.B.WaitForAsync(RealtimeEventNames.MatchFinished);
        finishedA.GetRawText().ShouldBe(finishedB.GetRawText());
        finishedA.GetProperty("status").GetString().ShouldBe("Finished");
        finishedA.GetProperty("reason").GetString().ShouldBe("Completed");
        finishedA.GetProperty("winnerUserId").GetGuid().ShouldBe(alice);
        finishedA.GetProperty("isDraw").GetBoolean().ShouldBeFalse();
        var players = finishedA.GetProperty("players").EnumerateArray().ToList();
        players
            .Single(p => p.GetProperty("userId").GetGuid() == alice)
            .GetProperty("score")
            .GetInt32()
            .ShouldBe(expectedAlice);
        players
            .Single(p => p.GetProperty("userId").GetGuid() == alice)
            .GetProperty("rank")
            .GetInt32()
            .ShouldBe(1);
        players
            .Single(p => p.GetProperty("userId").GetGuid() == bob)
            .GetProperty("rank")
            .GetInt32()
            .ShouldBe(2);
        players
            .Single(p => p.GetProperty("userId").GetGuid() == alice)
            .GetProperty("displayName")
            .GetString()
            .ShouldBe("Alice");

        // Đã được lưu TRƯỚC khi sự kiện kết thúc tới client.
        var match = await MatchAsync(duel.MatchId);
        match.Status.ShouldBe(QuizBattleStatus.Finished);
        match.EndReason.ShouldBe(QuizBattleEndReason.Completed);
        match.StartedAt.ShouldNotBeNull();
        match.FinishedAt.ShouldNotBeNull();
        var rows = await WithDbAsync(db =>
            db.QuizBattleParticipants.Where(p => p.MatchId == duel.MatchId).ToListAsync(Ct)
        );
        rows.Single(p => p.UserId == alice).Score.ShouldBe(expectedAlice);
        rows.Single(p => p.UserId == alice).IsWinner.ShouldBeTrue();
        rows.Single(p => p.UserId == alice).CorrectCount.ShouldBe(5);
        rows.Single(p => p.UserId == bob).Score.ShouldBe(expectedBob);
        rows.Single(p => p.UserId == bob).IsWinner.ShouldBeFalse();
        rows.Single(p => p.UserId == bob).CorrectCount.ShouldBe(2);
        var answers = await WithDbAsync(db =>
            db.QuizBattleAnswers.Where(a => a.MatchId == duel.MatchId).ToListAsync(Ct)
        );
        answers.Count.ShouldBe(10);
        answers.Where(a => a.UserId == alice).ShouldAllBe(a => a.IsCorrect);
        answers.Single(a => a.UserId == bob && a.QuestionIndex == 3).Choice.ShouldBeNull();
        answers.Select(a => a.QuestionId).Distinct().Count().ShouldBe(5);

        // XP + huy hiệu: người chơi hết trận +10, người thắng +25; huy hiệu thắng trận đầu.
        var xp = await WithDbAsync(db =>
            db.XpEvents.Where(e => e.RefId == duel.MatchId).ToListAsync(Ct)
        );
        xp.Count.ShouldBe(3);
        xp.Single(e => e.UserId == alice && e.Kind == XpKind.QuizBattlePlayed).Points.ShouldBe(10);
        xp.Single(e => e.UserId == alice && e.Kind == XpKind.QuizBattleWon).Points.ShouldBe(25);
        xp.Single(e => e.UserId == bob && e.Kind == XpKind.QuizBattlePlayed).Points.ShouldBe(10);
        xp.ShouldNotContain(e => e.UserId == bob && e.Kind == XpKind.QuizBattleWon);
        var me = await OkAsync(HttpMethod.Get, "/api/gamification/me", duel.Alice.Token);
        me.GetProperty("totalXp").GetInt64().ShouldBe(35);
        var badge = me.GetProperty("badges")
            .EnumerateArray()
            .Single(b => b.GetProperty("code").GetString() == "first_battle_win");
        badge.GetProperty("earned").GetBoolean().ShouldBeTrue();
        badge.GetProperty("name").GetString().ShouldBe("Chiến thắng đầu tiên");
        var bobMe = await OkAsync(HttpMethod.Get, "/api/gamification/me", duel.Bob.Token);
        bobMe.GetProperty("totalXp").GetInt64().ShouldBe(10);
        bobMe
            .GetProperty("badges")
            .EnumerateArray()
            .Single(b => b.GetProperty("code").GetString() == "first_battle_win")
            .GetProperty("earned")
            .GetBoolean()
            .ShouldBeFalse();

        // Bảng xếp hạng + lịch sử phản ánh trận này.
        var board = await OkAsync(HttpMethod.Get, $"{Rest}/leaderboard", duel.Bob.Token);
        var top = board.GetProperty("items")[0];
        top.GetProperty("displayName").GetString().ShouldBe("Alice");
        top.GetProperty("wins").GetInt32().ShouldBe(1);
        var mineBob = await OkAsync(HttpMethod.Get, $"{Rest}/matches/mine", duel.Bob.Token);
        mineBob.GetProperty("items")[0].GetProperty("outcome").GetString().ShouldBe("Loss");

        // Vào lại phòng đã kết thúc: trả kết quả đã lưu, không dựng phòng mới.
        await using var late = await ConnectAsync(duel.Bob);
        var state = await JoinMatchAsync(late, duel.MatchId);
        state.GetProperty("status").GetString().ShouldBe("Finished");
        state.GetProperty("result").GetProperty("winnerUserId").GetGuid().ShouldBe(alice);
    }

    [Fact]
    public async Task Draw_NoWinner_NoWonXp_BothGetPlayedXp()
    {
        await using var duel = await StartedAsync();
        for (var i = 0; i < 5; i++)
        {
            var question = i == 0 ? duel.FirstQuestion : await NextQuestionAsync(duel, i, Pause);
            var correct = await CorrectIndexAsync(question);
            await SubmitAsync(duel.A, i, correct);
            await SubmitAsync(duel.B, i, correct);
            await ResultAsync(duel, i);
        }

        var finished = await duel.A.WaitForAsync(RealtimeEventNames.MatchFinished);

        finished.GetProperty("isDraw").GetBoolean().ShouldBeTrue();
        finished.GetProperty("winnerUserId").ValueKind.ShouldBe(JsonValueKind.Null);
        var xp = await WithDbAsync(db =>
            db.XpEvents.Where(e => e.RefId == duel.MatchId).ToListAsync(Ct)
        );
        xp.Count.ShouldBe(2);
        xp.ShouldAllBe(e => e.Kind == XpKind.QuizBattlePlayed);
        (await WithDbAsync(db => db.UserBadges.CountAsync(Ct))).ShouldBe(0);
    }

    // ---------- Hết giờ, nộp trễ, nộp hai lần ----------

    [Fact]
    public async Task Timeout_NobodyAnswers_ZeroPoints_ThenLateAndDoubleAnswersAreRejected()
    {
        await using var duel = await StartedAsync();
        var q0 = duel.FirstQuestion;
        var correct = await CorrectIndexAsync(q0);

        await ShouldFailAsync(() => SubmitAsync(duel.A, 0, 9), "validation_failed");
        await ShouldFailAsync(() => SubmitAsync(duel.A, 0, -1), "validation_failed");
        await ShouldFailAsync(() => SubmitAsync(duel.A, 1, correct), "quiz_battle.question_closed");
        (await SubmitAsync(duel.A, 0, correct)).GetProperty("questionIndex").GetInt32().ShouldBe(0);
        await ShouldFailAsync(
            () => SubmitAsync(duel.A, 0, (correct + 1) % 4),
            "quiz_battle.already_answered"
        );

        Factory.Time.Advance(Question + TimeSpan.FromMilliseconds(1));
        var result = await ResultAsync(duel, 0);

        // Alice trả lời trước hạn nên giữ 150 (đáp án đầu tiên); Bob không trả lời nên 0.
        PlayerOf(result, duel.Alice.Id).GetProperty("points").GetInt32().ShouldBe(150);
        PlayerOf(result, duel.Alice.Id).GetProperty("choice").GetInt32().ShouldBe(correct);
        PlayerOf(result, duel.Bob.Id).GetProperty("choice").ValueKind.ShouldBe(JsonValueKind.Null);
        PlayerOf(result, duel.Bob.Id).GetProperty("points").GetInt32().ShouldBe(0);
        // Quá hạn: Bob nộp trễ bị từ chối dù mới chậm vài mili-giây.
        await ShouldFailAsync(() => SubmitAsync(duel.B, 0, correct), "quiz_battle.question_closed");
        await NextQuestionAsync(duel, 1, Pause);
        await ShouldFailAsync(() => SubmitAsync(duel.B, 0, correct), "quiz_battle.question_closed");
    }

    // ---------- Mất kết nối ----------

    [Fact]
    public async Task Disconnect_BeyondGrace_ForfeitsToOpponent_NoXp_NotOnLeaderboard()
    {
        await using var duel = await StartedAsync();
        var q0 = duel.FirstQuestion;
        await SubmitAsync(duel.A, 0, await CorrectIndexAsync(q0));

        await duel.B.Connection.StopAsync(Ct);
        var presence = await duel.A.WaitForAsync(
            RealtimeEventNames.PlayerPresenceChanged,
            e =>
                e.GetProperty("userId").GetGuid() == duel.Bob.Id
                && !e.GetProperty("connected").GetBoolean()
        );
        presence.GetProperty("connected").GetBoolean().ShouldBeFalse();
        Factory.Time.Advance(Grace - TimeSpan.FromSeconds(1));
        await duel.A.ShouldNotReceiveAsync(
            RealtimeEventNames.MatchFinished,
            TimeSpan.FromMilliseconds(300)
        );
        Factory.Time.Advance(TimeSpan.FromSeconds(1));

        var finished = await duel.A.WaitForAsync(RealtimeEventNames.MatchFinished);
        finished.GetProperty("reason").GetString().ShouldBe("OpponentDisconnected");
        finished.GetProperty("status").GetString().ShouldBe("Abandoned");
        finished.GetProperty("winnerUserId").GetGuid().ShouldBe(duel.Alice.Id);
        var match = await MatchAsync(duel.MatchId);
        match.Status.ShouldBe(QuizBattleStatus.Abandoned);
        match.EndReason.ShouldBe(QuizBattleEndReason.OpponentDisconnected);
        var rows = await WithDbAsync(db =>
            db.QuizBattleParticipants.Where(p => p.MatchId == duel.MatchId).ToListAsync(Ct)
        );
        rows.Single(p => p.UserId == duel.Alice.Id).IsWinner.ShouldBeTrue();
        rows.Single(p => p.UserId == duel.Bob.Id).IsWinner.ShouldBeFalse();
        (
            await WithDbAsync(db => db.XpEvents.CountAsync(e => e.RefId == duel.MatchId, Ct))
        ).ShouldBe(0);
        var board = await OkAsync(HttpMethod.Get, $"{Rest}/leaderboard", duel.Alice.Token);
        board.GetProperty("totalCount").GetInt32().ShouldBe(0);
        var mine = await OkAsync(HttpMethod.Get, $"{Rest}/matches/mine", duel.Bob.Token);
        mine.GetProperty("items")[0].GetProperty("outcome").GetString().ShouldBe("Loss");
        mine.GetProperty("items")[0]
            .GetProperty("endReason")
            .GetString()
            .ShouldBe("OpponentDisconnected");
    }

    [Fact]
    public async Task Reconnect_WithinGrace_ResumesCurrentQuestion_AndCancelsForfeit()
    {
        await using var duel = await StartedAsync();
        var q0 = duel.FirstQuestion;
        var correct = await CorrectIndexAsync(q0);
        await SubmitAsync(duel.B, 0, correct);
        await duel.B.Connection.StopAsync(Ct);
        await duel.A.WaitForAsync(
            RealtimeEventNames.PlayerPresenceChanged,
            e => e.GetProperty("connected").GetBoolean() == false
        );
        Factory.Time.Advance(TimeSpan.FromSeconds(10));

        await using var again = await ConnectAsync(duel.Bob);
        var state = await JoinMatchAsync(again, duel.MatchId);

        state.GetProperty("status").GetString().ShouldBe("InProgress");
        state.GetProperty("currentQuestion").GetProperty("index").GetInt32().ShouldBe(0);
        state
            .GetProperty("currentQuestion")
            .GetProperty("text")
            .GetString()
            .ShouldBe(q0.GetProperty("text").GetString());
        state.GetProperty("hasAnsweredCurrent").GetBoolean().ShouldBeTrue();
        state.GetProperty("serverTime").ValueKind.ShouldBe(JsonValueKind.String);
        await duel.A.WaitForAsync(
            RealtimeEventNames.PlayerPresenceChanged,
            e =>
                e.GetProperty("userId").GetGuid() == duel.Bob.Id
                && e.GetProperty("connected").GetBoolean()
        );

        // Qua hạn chờ nối lại ban đầu: không bị xử thua vì đã nối lại; trận vẫn tiếp tục.
        await SubmitAsync(duel.A, 0, correct);
        await again.WaitForAsync(RealtimeEventNames.QuestionResult);
        Factory.Time.Advance(Grace);
        await duel.A.ShouldNotReceiveAsync(
            RealtimeEventNames.MatchFinished,
            TimeSpan.FromMilliseconds(300)
        );
        (await MatchAsync(duel.MatchId)).Status.ShouldBe(QuizBattleStatus.InProgress);
    }

    [Fact]
    public async Task WaitingRoom_HostDisconnecting_IsNotForfeited()
    {
        var alice = await StudentAsync();
        var ticket = await CreateMatchAsync(alice);
        await using (var a = await ConnectAsync(alice))
        {
            await JoinMatchAsync(a, IdOf(ticket));
        }

        await HubClient.EventuallyAsync(
            () =>
                !Factory
                    .Services.GetRequiredService<IPresenceTracker>()
                    .IsConnected(RealtimeHub.QuizBattle, alice.Id),
            "Kết nối chưa được gỡ."
        );
        Factory.Time.Advance(Grace * 2);

        (await MatchAsync(IdOf(ticket))).Status.ShouldBe(QuizBattleStatus.Waiting);
        await using var back = await ConnectAsync(alice);
        (await JoinMatchAsync(back, IdOf(ticket)))
            .GetProperty("status")
            .GetString()
            .ShouldBe("Waiting");
    }

    [Fact]
    public async Task StaleWaitingRoom_IsClosedInEngine_AndConnectedClientIsToldItExpired()
    {
        var engine = Factory.Services.GetRequiredService<QuizBattleEngine>();
        var alice = await StudentAsync();
        var ticket = await CreateMatchAsync(alice);
        // Token 1 giờ: token thường (15 phút) hết hạn khi tiến 16 phút ⇒ hub đóng kết nối, chạy đua với MatchFinished (CI chập chờn).
        await using var a = await HubClient.ConnectAsync(
            Factory,
            QuizBattleHub.Path,
            HubClient.StudentTokenValidFor(Factory, alice.Id, TimeSpan.FromHours(1))
        );
        await JoinMatchAsync(a, IdOf(ticket));
        var before = engine.RoomCount;
        before.ShouldBeGreaterThan(0);

        // Phòng chờ bị bỏ quên quá 15 phút; một yêu cầu bất kỳ dọn phòng hết hạn (dọn lười).
        Factory.Time.Advance(TimeSpan.FromMinutes(16));
        var other = await StudentAsync();
        await CreateMatchAsync(other);

        var finished = await a.WaitForAsync(RealtimeEventNames.MatchFinished);
        finished.GetProperty("status").GetString().ShouldBe("Abandoned");
        finished.GetProperty("reason").GetString().ShouldBe("Expired");
        engine.RoomCount.ShouldBe(before - 1);
        (await MatchAsync(IdOf(ticket))).Status.ShouldBe(QuizBattleStatus.Abandoned);
    }

    // ---------- Giới hạn ----------

    [Fact]
    public async Task HubActions_AreRateLimited()
    {
        var alice = await StudentAsync();
        var ticket = await CreateMatchAsync(alice);
        await using var a = await ConnectAsync(alice);
        var settings = Factory.Services.GetRequiredService<QuizBattleSettings>();

        for (var i = 0; i < settings.ActionsPerWindow; i++)
        {
            await JoinMatchAsync(a, IdOf(ticket));
        }

        await ShouldFailAsync(() => JoinMatchAsync(a, IdOf(ticket)), "quiz_battle.rate_limited");
    }

    [Fact]
    public async Task OneConnection_CannotBeInTwoMatches()
    {
        var alice = await StudentAsync();
        var first = await CreateMatchAsync(alice);
        var second = await CreateMatchAsync(alice);
        await using var a = await ConnectAsync(alice);
        await JoinMatchAsync(a, IdOf(first));

        await ShouldFailAsync(
            () => JoinMatchAsync(a, IdOf(second)),
            "quiz_battle.already_in_match"
        );
        await a.Connection.InvokeAsync("LeaveMatch", Ct);
    }

    [Fact]
    public async Task LeaveMatch_StopsEventsForThatConnection_AndAllowsAnotherMatch()
    {
        await using var duel = await PairAsync();
        await duel.B.Connection.InvokeAsync("LeaveMatch", Ct);
        await duel.A.WaitForAsync(
            RealtimeEventNames.PlayerPresenceChanged,
            e =>
                e.GetProperty("userId").GetGuid() == duel.Bob.Id
                && !e.GetProperty("connected").GetBoolean()
        );

        await duel.A.Connection.InvokeAsync("Ready", Ct);
        await duel.A.WaitForAsync(RealtimeEventNames.PlayerReady);

        await duel.B.ShouldNotReceiveAsync(RealtimeEventNames.PlayerReady);
        await ShouldFailAsync(
            () => duel.B.Connection.InvokeAsync("Ready", Ct),
            "quiz_battle.not_joined"
        );
        var other = await CreateMatchAsync(duel.Bob);
        (await JoinMatchAsync(duel.B, IdOf(other)))
            .GetProperty("matchId")
            .GetGuid()
            .ShouldBe(IdOf(other));
    }

    [Fact]
    public async Task MatchStarted_PushedToBoth_WithCountdown_ThenQuestionOnlyAfterIt()
    {
        await using var duel = await PairAsync();
        await duel.A.Connection.InvokeAsync("Ready", Ct);
        await duel.A.WaitForAsync(RealtimeEventNames.PlayerReady);
        await duel.B.WaitForAsync(RealtimeEventNames.PlayerReady);
        await duel.B.ShouldNotReceiveAsync(
            RealtimeEventNames.MatchStarted,
            TimeSpan.FromMilliseconds(300)
        );

        await duel.B.Connection.InvokeAsync("Ready", Ct);
        var started = await duel.B.WaitForAsync(RealtimeEventNames.MatchStarted);

        started.GetProperty("questionCount").GetInt32().ShouldBe(5);
        (
            started.GetProperty("firstQuestionAt").GetDateTimeOffset()
            - started.GetProperty("startedAt").GetDateTimeOffset()
        ).ShouldBe(Countdown);
        (await MatchAsync(duel.MatchId)).Status.ShouldBe(QuizBattleStatus.InProgress);
        await duel.A.ShouldNotReceiveAsync(
            RealtimeEventNames.QuestionStarted,
            TimeSpan.FromMilliseconds(300)
        );
        await NextQuestionAsync(duel, 0, Countdown);
    }
}
