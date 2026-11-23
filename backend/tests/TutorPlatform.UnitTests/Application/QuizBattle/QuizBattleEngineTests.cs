using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.QuizBattle;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.UnitTests.Application.QuizBattle;

/// <summary>Cửa CSDL giả: ghi lại mọi lệnh engine gửi xuống để test khẳng định.</summary>
internal sealed class FakeMatchStore : IQuizBattleMatchStore
{
    private readonly object _gate = new();

    public Guid MatchId { get; } = Guid.CreateVersion7();

    public Guid Alice { get; } = Guid.CreateVersion7();

    public Guid Bob { get; } = Guid.CreateVersion7();

    public Guid Stranger { get; } = Guid.CreateVersion7();

    public QuizBattleStatus Status { get; set; } = QuizBattleStatus.Waiting;

    public bool HasBob { get; set; } = true;

    public int StartCalls { get; private set; }

    public Error? StartError { get; set; }

    public int CompleteFailuresLeft { get; set; }

    public List<QuizBattleOutcome> Completed { get; } = [];

    public List<QuizBattlePlayQuestion> Questions { get; } =
    [
        .. Enumerable
            .Range(0, 5)
            .Select(i => new QuizBattlePlayQuestion(
                Guid.CreateVersion7(),
                $"Câu {i}?",
                ["A", "B", "C", "D"],
                i % 4,
                $"Giải thích {i}"
            )),
    ];

    private List<SnapshotPlayer> Players =>
        HasBob ? [new(Alice, "Alice", 0), new(Bob, "Bob", 0)] : [new(Alice, "Alice", 0)];

    public Task<QuizBattleMatchSnapshot?> LoadAsync(
        Guid matchId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var players = Players;
        if (matchId != MatchId || players.All(p => p.UserId != userId))
        {
            return Task.FromResult<QuizBattleMatchSnapshot?>(null);
        }

        MatchFinishedDto? result = Status is QuizBattleStatus.Finished or QuizBattleStatus.Abandoned
            ? new MatchFinishedDto(
                MatchId,
                Status,
                QuizBattleEndReason.Completed,
                Alice,
                false,
                [
                    .. players.Select(p => new PlayerFinalDto(
                        p.UserId,
                        p.DisplayName,
                        0,
                        0,
                        1,
                        false
                    )),
                ]
            )
            : null;
        return Task.FromResult<QuizBattleMatchSnapshot?>(
            new QuizBattleMatchSnapshot(MatchId, "ABC234", "toan", 5, Status, players, result)
        );
    }

    public Task<Result<IReadOnlyList<QuizBattlePlayQuestion>>> StartAsync(
        Guid matchId,
        CancellationToken cancellationToken
    )
    {
        StartCalls++;
        if (StartError is not null)
        {
            return Task.FromResult(
                Result<IReadOnlyList<QuizBattlePlayQuestion>>.Failure(StartError)
            );
        }

        Status = QuizBattleStatus.InProgress;
        return Task.FromResult(
            Result<IReadOnlyList<QuizBattlePlayQuestion>>.Success(Questions.ToList())
        );
    }

    public Task<Result<MatchFinishedDto>> CompleteAsync(
        QuizBattleOutcome outcome,
        CancellationToken cancellationToken
    )
    {
        lock (_gate)
        {
            if (CompleteFailuresLeft > 0)
            {
                CompleteFailuresLeft--;
                throw new InvalidOperationException("CSDL tạm thời lỗi (giả lập).");
            }

            Completed.Add(outcome);
        }

        var completed = outcome.Reason == QuizBattleEndReason.Completed;
        var players = Players
            .Select(p =>
            {
                var o = outcome.Players.FirstOrDefault(x => x.UserId == p.UserId);
                return new PlayerFinalDto(
                    p.UserId,
                    p.DisplayName,
                    o?.Score ?? 0,
                    o?.CorrectCount ?? 0,
                    1,
                    outcome.WinnerUserId == p.UserId
                );
            })
            .ToList();
        Status = completed ? QuizBattleStatus.Finished : QuizBattleStatus.Abandoned;
        return Task.FromResult(
            Result<MatchFinishedDto>.Success(
                new MatchFinishedDto(
                    MatchId,
                    Status,
                    outcome.Reason,
                    outcome.WinnerUserId,
                    completed && outcome.WinnerUserId is null,
                    players
                )
            )
        );
    }
}

internal sealed class FakeBroadcaster : IQuizBattleBroadcaster
{
    private readonly object _gate = new();
    private readonly List<(string Name, object Payload)> _events = [];

    public List<string> Group { get; } = [];

    public IReadOnlyList<(string Name, object Payload)> Events
    {
        get
        {
            lock (_gate)
            {
                return [.. _events];
            }
        }
    }

    public IEnumerable<T> Of<T>(string name) =>
        Events.Where(e => e.Name == name).Select(e => (T)e.Payload);

    public int Count(string name) => Events.Count(e => e.Name == name);

    public Task AddToMatchAsync(
        string connectionId,
        Guid matchId,
        CancellationToken cancellationToken
    )
    {
        lock (_gate)
        {
            Group.Add(connectionId);
        }

        return Task.CompletedTask;
    }

    public Task SendAsync(
        Guid matchId,
        string eventName,
        object payload,
        CancellationToken cancellationToken
    )
    {
        lock (_gate)
        {
            _events.Add((eventName, payload));
        }

        return Task.CompletedTask;
    }
}

/// <summary>Engine với đồng hồ giả: tiến giờ để kích hoạt hạn câu hỏi, nghỉ giữa câu, chờ nối lại.</summary>
public class QuizBattleEngineTests
{
    private const string A = "conn-alice";
    private const string B = "conn-bob";

    private readonly FakeMatchStore _store = new();
    private readonly FakeBroadcaster _hub = new();
    private readonly FakeTimeProvider _time = new(
        new DateTimeOffset(2026, 11, 23, 10, 0, 0, TimeSpan.Zero)
    );
    private readonly QuizBattleSettings _settings = new();
    private readonly QuizBattleEngine _engine;

    public QuizBattleEngineTests()
    {
        _engine = new QuizBattleEngine(
            _store,
            _hub,
            _settings,
            new QuizBattleRateLimiter(_settings, _time),
            _time,
            NullLogger<QuizBattleEngine>.Instance
        );
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<MatchStateDto> JoinAsync(Guid user, string connection)
    {
        var joined = await _engine.JoinAsync(user, connection, _store.MatchId, Ct);
        joined.IsSuccess.ShouldBeTrue(joined.Error?.Code);
        return joined.Value;
    }

    private async Task StartedMatchAsync()
    {
        await JoinAsync(_store.Alice, A);
        await JoinAsync(_store.Bob, B);
        (await _engine.ReadyAsync(_store.Alice, A, Ct)).IsSuccess.ShouldBeTrue();
        (await _engine.ReadyAsync(_store.Bob, B, Ct)).IsSuccess.ShouldBeTrue();
        _hub.Count(RealtimeEventNames.MatchStarted).ShouldBe(1);
    }

    /// <summary>Qua đếm ngược và chờ câu <paramref name="index"/> được phát.</summary>
    private async Task AwaitQuestionAsync(int index, TimeSpan advance)
    {
        _time.Advance(advance);
        await EventuallyAsync(
            () =>
                _hub.Of<QuestionStartedDto>(RealtimeEventNames.QuestionStarted)
                    .Any(q => q.Index == index),
            $"Chưa có QuestionStarted {index}."
        );
    }

    private async Task AwaitResultAsync(int index) =>
        await EventuallyAsync(
            () =>
                _hub.Of<QuestionResultDto>(RealtimeEventNames.QuestionResult)
                    .Any(r => r.Index == index),
            $"Chưa có QuestionResult {index}."
        );

    private static async Task EventuallyAsync(Func<bool> condition, string because)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException(because);
            }

            await Task.Delay(10, Ct);
        }
    }

    private Task<Result<AnswerAckDto>> AnswerAsync(
        Guid user,
        string connection,
        int index,
        int choice
    ) => _engine.SubmitAnswerAsync(user, connection, index, choice);

    [Fact]
    public async Task Join_Participant_GetsStateAndIsAddedToGroup()
    {
        var state = await JoinAsync(_store.Alice, A);

        state.MatchId.ShouldBe(_store.MatchId);
        state.Status.ShouldBe(QuizBattleStatus.Waiting);
        state.Code.ShouldBe("ABC234");
        state.Players.Select(p => p.DisplayName).ShouldBe(["Alice", "Bob"]);
        state.Players.Single(p => p.DisplayName == "Alice").Connected.ShouldBeTrue();
        state.Players.Single(p => p.DisplayName == "Bob").Connected.ShouldBeFalse();
        state.CurrentQuestion.ShouldBeNull();
        _hub.Group.ShouldBe([A]);
    }

    [Fact]
    public async Task Join_Stranger_IsRejectedAsNotFound_AndNotAddedToGroup()
    {
        var result = await _engine.JoinAsync(_store.Stranger, "conn-x", _store.MatchId, Ct);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("quiz_battle.match_not_found");
        _hub.Group.ShouldBeEmpty();
        _engine.RoomCount.ShouldBe(0);
        (await _engine.ReadyAsync(_store.Stranger, "conn-x", Ct)).Error!.Code.ShouldBe(
            "quiz_battle.not_joined"
        );
    }

    [Fact]
    public async Task Join_UnknownMatch_IsNotFound()
    {
        var result = await _engine.JoinAsync(_store.Alice, A, Guid.CreateVersion7(), Ct);

        result.Error!.Code.ShouldBe("quiz_battle.match_not_found");
    }

    [Fact]
    public async Task Join_SameConnectionAnotherMatch_IsRejected_SameMatchIsIdempotent()
    {
        await JoinAsync(_store.Alice, A);

        (await _engine.JoinAsync(_store.Alice, A, Guid.CreateVersion7(), Ct)).Error!.Code.ShouldBe(
            "quiz_battle.already_in_match"
        );
        (await _engine.JoinAsync(_store.Alice, A, _store.MatchId, Ct)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Join_FinishedMatch_ReturnsStoredResult_WithoutRoom()
    {
        _store.Status = QuizBattleStatus.Finished;

        var state = await JoinAsync(_store.Alice, A);

        state.Status.ShouldBe(QuizBattleStatus.Finished);
        state.Result.ShouldNotBeNull();
        _engine.RoomCount.ShouldBe(0);
        _hub.Group.ShouldBeEmpty();
    }

    [Fact]
    public async Task Join_InProgressInDbButNoRoom_ClosesAsServerError()
    {
        _store.Status = QuizBattleStatus.InProgress; // server vừa khởi động lại giữa trận

        var state = await JoinAsync(_store.Alice, A);

        state.Status.ShouldBe(QuizBattleStatus.Abandoned);
        _store.Completed.ShouldHaveSingleItem().Reason.ShouldBe(QuizBattleEndReason.ServerError);
        _engine.RoomCount.ShouldBe(0);
    }

    [Fact]
    public async Task Ready_NeedsBothPlayers_ThenStartsAndCountsDown()
    {
        await JoinAsync(_store.Alice, A);
        (await _engine.ReadyAsync(_store.Alice, A, Ct)).IsSuccess.ShouldBeTrue();

        _hub.Count(RealtimeEventNames.MatchStarted).ShouldBe(0);
        _hub.Of<PlayerReadyDto>(RealtimeEventNames.PlayerReady)
            .Single()
            .UserId.ShouldBe(_store.Alice);

        await JoinAsync(_store.Bob, B);
        (await _engine.ReadyAsync(_store.Bob, B, Ct)).IsSuccess.ShouldBeTrue();

        var started = _hub.Of<MatchStartedDto>(RealtimeEventNames.MatchStarted).Single();
        started.QuestionCount.ShouldBe(5);
        (started.FirstQuestionAt - started.StartedAt).ShouldBe(_settings.Countdown);
        _store.StartCalls.ShouldBe(1);
        _hub.Count(RealtimeEventNames.QuestionStarted).ShouldBe(0);

        await AwaitQuestionAsync(0, _settings.Countdown);
    }

    [Fact]
    public async Task Ready_SecondPlayerJoinedViaRestAfterRoomExisted_IsPickedUp()
    {
        _store.HasBob = false;
        await JoinAsync(_store.Alice, A);
        (await _engine.ReadyAsync(_store.Alice, A, Ct)).IsSuccess.ShouldBeTrue();
        _store.HasBob = true; // Bob vào bằng REST
        await JoinAsync(_store.Bob, B);

        (await _engine.ReadyAsync(_store.Bob, B, Ct)).IsSuccess.ShouldBeTrue();

        _hub.Count(RealtimeEventNames.MatchStarted).ShouldBe(1);
    }

    [Fact]
    public async Task Ready_StartFailure_ReturnsErrorAndResetsReady()
    {
        _store.StartError = QuizBattleErrors.NotEnoughQuestions;
        await JoinAsync(_store.Alice, A);
        await JoinAsync(_store.Bob, B);
        await _engine.ReadyAsync(_store.Alice, A, Ct);

        var result = await _engine.ReadyAsync(_store.Bob, B, Ct);

        result.Error!.Code.ShouldBe("quiz_battle.not_enough_questions");
        _hub.Count(RealtimeEventNames.MatchStarted).ShouldBe(0);
        var state = await JoinAsync(_store.Alice, "conn-alice-2");
        state.Players.ShouldAllBe(p => !p.Ready);
    }

    [Fact]
    public async Task Ready_AfterStart_IsRejected()
    {
        await StartedMatchAsync();

        (await _engine.ReadyAsync(_store.Alice, A, Ct)).Error!.Code.ShouldBe(
            "quiz_battle.already_started"
        );
    }

    [Fact]
    public async Task QuestionStarted_NeverContainsCorrectAnswer_AndCarriesServerDeadline()
    {
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);

        var q = _hub.Of<QuestionStartedDto>(RealtimeEventNames.QuestionStarted).Single();

        q.Text.ShouldBe("Câu 0?");
        q.Options.ShouldBe(["A", "B", "C", "D"]);
        q.Total.ShouldBe(5);
        q.DurationSeconds.ShouldBe(20);
        (q.Deadline - q.StartedAt).ShouldBe(TimeSpan.FromSeconds(20));
        q.Deadline.ShouldBe(_time.GetUtcNow() + TimeSpan.FromSeconds(20));
        typeof(QuestionStartedDto)
            .GetProperties()
            .Select(p => p.Name)
            .ShouldNotContain(n => n.Contains("Correct", StringComparison.OrdinalIgnoreCase));
        typeof(QuestionStartedDto)
            .GetProperties()
            .Select(p => p.Name)
            .ShouldNotContain(n => n.Contains("Explanation", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task FullMatch_ScoresSpeed_AndWinnerIsHigherScore_SavedOnceBeforeFinishedEvent()
    {
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);

        for (var i = 0; i < 5; i++)
        {
            var correct = i % 4;
            // Alice luôn đúng; câu chẵn trả lời sau 10 giây (125), câu lẻ trả lời ngay (150). Bob luôn chọn sai.
            if (i % 2 == 0)
            {
                _time.Advance(TimeSpan.FromSeconds(10));
            }

            (await AnswerAsync(_store.Alice, A, i, correct)).IsSuccess.ShouldBeTrue();
            (await AnswerAsync(_store.Bob, B, i, (correct + 1) % 4)).IsSuccess.ShouldBeTrue();
            await AwaitResultAsync(i);
            if (i < 4)
            {
                await AwaitQuestionAsync(i + 1, _settings.ResultPause);
            }
        }

        await EventuallyAsync(
            () => _hub.Count(RealtimeEventNames.MatchFinished) == 1,
            "Chưa kết thúc."
        );
        var result = _hub.Of<QuestionResultDto>(RealtimeEventNames.QuestionResult).Last();
        result.CorrectIndex.ShouldBe(4 % 4);
        result.Explanation.ShouldBe("Giải thích 4");
        var finished = _hub.Of<MatchFinishedDto>(RealtimeEventNames.MatchFinished).Single();
        finished.WinnerUserId.ShouldBe(_store.Alice);
        finished.IsDraw.ShouldBeFalse();
        finished.Reason.ShouldBe(QuizBattleEndReason.Completed);

        var outcome = _store.Completed.ShouldHaveSingleItem();
        outcome.Reason.ShouldBe(QuizBattleEndReason.Completed);
        outcome.WinnerUserId.ShouldBe(_store.Alice);
        outcome.Players.Single(p => p.UserId == _store.Alice).Score.ShouldBe(125 * 3 + 150 * 2);
        outcome.Players.Single(p => p.UserId == _store.Alice).CorrectCount.ShouldBe(5);
        outcome.Players.Single(p => p.UserId == _store.Bob).Score.ShouldBe(0);
        outcome.Answers.Count.ShouldBe(10);
        outcome
            .Answers.Where(a => a.UserId == _store.Bob)
            .ShouldAllBe(a => !a.IsCorrect && a.Points == 0);
        // Thứ tự sự kiện: kết quả câu cuối rồi mới tới MatchFinished.
        var names = _hub.Events.Select(e => e.Name).ToList();
        names
            .LastIndexOf(RealtimeEventNames.QuestionResult)
            .ShouldBeLessThan(names.IndexOf(RealtimeEventNames.MatchFinished));
        _engine.RoomCount.ShouldBe(0);
    }

    [Fact]
    public async Task EqualScores_AreADraw_NoWinner()
    {
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);
        for (var i = 0; i < 5; i++)
        {
            await AnswerAsync(_store.Alice, A, i, i % 4);
            await AnswerAsync(_store.Bob, B, i, i % 4);
            await AwaitResultAsync(i);
            if (i < 4)
            {
                await AwaitQuestionAsync(i + 1, _settings.ResultPause);
            }
        }

        await EventuallyAsync(
            () => _hub.Count(RealtimeEventNames.MatchFinished) == 1,
            "Chưa kết thúc."
        );

        var outcome = _store.Completed.ShouldHaveSingleItem();
        outcome.WinnerUserId.ShouldBeNull();
        _hub.Of<MatchFinishedDto>(RealtimeEventNames.MatchFinished).Single().IsDraw.ShouldBeTrue();
    }

    [Fact]
    public async Task Timeout_NoAnswers_ScoresZeroAndMovesOn()
    {
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);

        _time.Advance(_settings.QuestionDuration);
        await AwaitResultAsync(0);

        var result = _hub.Of<QuestionResultDto>(RealtimeEventNames.QuestionResult).Single();
        result.Players.ShouldAllBe(p =>
            p.Choice == null && !p.Correct && p.Points == 0 && p.Score == 0
        );
        await AwaitQuestionAsync(1, _settings.ResultPause);
    }

    [Fact]
    public async Task Answer_AfterDeadline_IsRejected_AndScoresZero()
    {
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);
        await AnswerAsync(_store.Bob, B, 0, 0); // chỉ Bob trả lời

        _time.Advance(_settings.QuestionDuration + TimeSpan.FromMilliseconds(1));
        var late = await AnswerAsync(_store.Alice, A, 0, 0);

        late.Error!.Code.ShouldBe("quiz_battle.question_closed");
        await AwaitResultAsync(0);
        var result = _hub.Of<QuestionResultDto>(RealtimeEventNames.QuestionResult).Single();
        result.Players.Single(p => p.UserId == _store.Alice).Choice.ShouldBeNull();
        result.Players.Single(p => p.UserId == _store.Alice).Points.ShouldBe(0);
        result.Players.Single(p => p.UserId == _store.Bob).Points.ShouldBe(150);
    }

    [Fact]
    public async Task Answer_SecondTime_IsRejected_FirstAnswerKept()
    {
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);

        (await AnswerAsync(_store.Alice, A, 0, 0)).IsSuccess.ShouldBeTrue();
        var again = await AnswerAsync(_store.Alice, A, 0, 1);

        again.Error!.Code.ShouldBe("quiz_battle.already_answered");
        _hub.Of<OpponentAnsweredDto>(RealtimeEventNames.OpponentAnswered)
            .Single()
            .UserId.ShouldBe(_store.Alice);
        _hub.Count(RealtimeEventNames.QuestionResult).ShouldBe(0); // còn chờ Bob
        await AnswerAsync(_store.Bob, B, 0, 3);
        await AwaitResultAsync(0);
        var r = _hub.Of<QuestionResultDto>(RealtimeEventNames.QuestionResult).Single();
        r.Players.Single(p => p.UserId == _store.Alice).Choice.ShouldBe(0);
        r.Players.Single(p => p.UserId == _store.Alice).Points.ShouldBe(150);
    }

    [Fact]
    public async Task Answer_WrongIndexInvalidChoiceOrBeforeStart_IsRejected()
    {
        await JoinAsync(_store.Alice, A);
        (await AnswerAsync(_store.Alice, A, 0, 0)).Error!.Code.ShouldBe(
            "quiz_battle.not_in_progress"
        );
        await JoinAsync(_store.Bob, B);
        await _engine.ReadyAsync(_store.Alice, A, Ct);
        await _engine.ReadyAsync(_store.Bob, B, Ct);
        (await AnswerAsync(_store.Alice, A, 0, 0)).Error!.Code.ShouldBe(
            "quiz_battle.question_closed"
        ); // đang đếm ngược
        await AwaitQuestionAsync(0, _settings.Countdown);

        (await AnswerAsync(_store.Alice, A, 1, 0)).Error!.Code.ShouldBe(
            "quiz_battle.question_closed"
        );
        (await AnswerAsync(_store.Alice, A, -1, 0)).Error!.Code.ShouldBe(
            "quiz_battle.question_closed"
        );
        var bad = await AnswerAsync(_store.Alice, A, 0, 4);
        bad.Error!.Code.ShouldBe("validation_failed");
        (await AnswerAsync(_store.Alice, A, 0, -1)).Error!.Code.ShouldBe("validation_failed");
        (await AnswerAsync(_store.Stranger, "conn-x", 0, 0)).Error!.Code.ShouldBe(
            "quiz_battle.not_joined"
        );
    }

    [Fact]
    public async Task Disconnect_BeyondGrace_ForfeitsToOpponent_NoCompletedXp()
    {
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);
        await AnswerAsync(_store.Alice, A, 0, 0);

        await _engine.DisconnectAsync(B);
        _hub.Of<PlayerPresenceDto>(RealtimeEventNames.PlayerPresenceChanged)
            .Last()
            .ShouldBe(new PlayerPresenceDto(_store.MatchId, _store.Bob, false));
        _time.Advance(_settings.DisconnectGrace - TimeSpan.FromSeconds(1));
        _hub.Count(RealtimeEventNames.MatchFinished).ShouldBe(0);
        _time.Advance(TimeSpan.FromSeconds(1));

        await EventuallyAsync(
            () => _hub.Count(RealtimeEventNames.MatchFinished) == 1,
            "Chưa xử thua."
        );
        var finished = _hub.Of<MatchFinishedDto>(RealtimeEventNames.MatchFinished).Single();
        finished.Reason.ShouldBe(QuizBattleEndReason.OpponentDisconnected);
        finished.WinnerUserId.ShouldBe(_store.Alice);
        var outcome = _store.Completed.ShouldHaveSingleItem();
        outcome.Reason.ShouldBe(QuizBattleEndReason.OpponentDisconnected);
        outcome.WinnerUserId.ShouldBe(_store.Alice);
        _engine.RoomCount.ShouldBe(0);
    }

    [Fact]
    public async Task Reconnect_WithinGrace_CancelsForfeit_AndResumesCurrentQuestion()
    {
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);
        await AnswerAsync(_store.Bob, B, 0, 0);
        await _engine.DisconnectAsync(B);
        _time.Advance(TimeSpan.FromSeconds(10));

        var state = await JoinAsync(_store.Bob, "conn-bob-2");

        state.Status.ShouldBe(QuizBattleStatus.InProgress);
        state.CurrentQuestion.ShouldNotBeNull().Index.ShouldBe(0);
        state.HasAnsweredCurrent.ShouldBeTrue();
        state.Players.Single(p => p.UserId == _store.Bob).Connected.ShouldBeTrue();
        _hub.Of<PlayerPresenceDto>(RealtimeEventNames.PlayerPresenceChanged)
            .Last()
            .ShouldBe(new PlayerPresenceDto(_store.MatchId, _store.Bob, true));

        _time.Advance(TimeSpan.FromSeconds(25)); // quá hạn chờ nối lại nếu không bị huỷ; câu 0 hết giờ
        await AwaitResultAsync(0);
        _hub.Count(RealtimeEventNames.MatchFinished).ShouldBe(0);
        _store.Completed.ShouldBeEmpty();
    }

    [Fact]
    public async Task Disconnect_OneOfTwoConnections_DoesNotStartGrace()
    {
        await StartedMatchAsync();
        await JoinAsync(_store.Bob, "conn-bob-2");

        await _engine.DisconnectAsync(B);
        _time.Advance(_settings.DisconnectGrace + TimeSpan.FromSeconds(5));
        await Task.Delay(100, Ct);

        _hub.Count(RealtimeEventNames.MatchFinished).ShouldBe(0);
        _hub.Of<PlayerPresenceDto>(RealtimeEventNames.PlayerPresenceChanged)
            .ShouldAllBe(p => p.Connected);
    }

    [Fact]
    public async Task Waiting_RoomWithNobodyConnected_IsDropped_NoForfeit()
    {
        await JoinAsync(_store.Alice, A);
        _engine.RoomCount.ShouldBe(1);

        await _engine.DisconnectAsync(A);

        _engine.RoomCount.ShouldBe(0);
        _store.Completed.ShouldBeEmpty();
        // Vào lại vẫn được (trạng thái chờ dựng lại từ CSDL).
        (await JoinAsync(_store.Alice, "conn-alice-2")).Status.ShouldBe(QuizBattleStatus.Waiting);
    }

    [Fact]
    public async Task Disconnect_UnknownConnection_IsIgnored()
    {
        await _engine.DisconnectAsync("khong-co");
        await _engine.DisconnectAsync("");
    }

    [Fact]
    public async Task CompleteFails_RetriesThenAnnouncesServerError()
    {
        _store.CompleteFailuresLeft = 3;
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);
        await _engine.DisconnectAsync(B);
        _time.Advance(_settings.DisconnectGrace);

        await EventuallyAsync(
            () => _hub.Count(RealtimeEventNames.MatchFinished) == 1,
            "Chưa báo kết thúc."
        );

        var finished = _hub.Of<MatchFinishedDto>(RealtimeEventNames.MatchFinished).Single();
        finished.Reason.ShouldBe(QuizBattleEndReason.ServerError);
        finished.Status.ShouldBe(QuizBattleStatus.Abandoned);
        finished.WinnerUserId.ShouldBeNull();
        _store.Completed.ShouldBeEmpty();
    }

    [Fact]
    public async Task CompleteFailsOnce_RetrySucceeds_AnnouncesNormally()
    {
        _store.CompleteFailuresLeft = 1;
        await StartedMatchAsync();
        await AwaitQuestionAsync(0, _settings.Countdown);
        await _engine.DisconnectAsync(B);
        _time.Advance(_settings.DisconnectGrace);

        await EventuallyAsync(
            () => _hub.Count(RealtimeEventNames.MatchFinished) == 1,
            "Chưa báo kết thúc."
        );

        _hub.Of<MatchFinishedDto>(RealtimeEventNames.MatchFinished)
            .Single()
            .Reason.ShouldBe(QuizBattleEndReason.OpponentDisconnected);
        _store.Completed.Count.ShouldBe(1);
    }

    [Fact]
    public async Task HubActions_AreRateLimitedPerUser()
    {
        await JoinAsync(_store.Alice, A); // 1 thao tác
        for (var i = 0; i < _settings.ActionsPerWindow - 1; i++)
        {
            (await _engine.ReadyAsync(_store.Alice, A, Ct)).IsSuccess.ShouldBeTrue();
        }

        (await _engine.ReadyAsync(_store.Alice, A, Ct)).Error!.Code.ShouldBe(
            "quiz_battle.rate_limited"
        );
        _time.Advance(_settings.ActionWindow);
        (await _engine.ReadyAsync(_store.Alice, A, Ct)).IsSuccess.ShouldBeTrue();
    }
}

public class QuizBattleRateLimiterTests
{
    [Fact]
    public void Window_LimitsPerUser_AndResets()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UnixEpoch + TimeSpan.FromDays(1));
        var settings = new QuizBattleSettings(actionsPerWindow: 3, actionWindowSeconds: 10);
        var limiter = new QuizBattleRateLimiter(settings, time);
        var user = Guid.CreateVersion7();
        var other = Guid.CreateVersion7();

        limiter.TryAcquire(user).ShouldBeTrue();
        limiter.TryAcquire(user).ShouldBeTrue();
        limiter.TryAcquire(user).ShouldBeTrue();
        limiter.TryAcquire(user).ShouldBeFalse();
        limiter.TryAcquire(other).ShouldBeTrue();
        time.Advance(TimeSpan.FromSeconds(10));
        limiter.TryAcquire(user).ShouldBeTrue();
    }
}

public class QuizBattleSettingsTests
{
    [Theory]
    [InlineData(4, 4, 3, 30, 5)]
    [InlineData(121, 4, 3, 30, 5)]
    [InlineData(20, -1, 3, 30, 5)]
    [InlineData(20, 4, 31, 30, 5)]
    [InlineData(20, 4, 3, 0, 5)]
    [InlineData(20, 4, 3, 30, 0)]
    [InlineData(20, 4, 3, 30, 21)]
    public void OutOfRange_Throws(int q, int pause, int countdown, int grace, int count) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new QuizBattleSettings(q, pause, countdown, grace, count)
        );

    [Fact]
    public void Defaults_MatchContract()
    {
        var s = QuizBattleSettings.Default;

        s.QuestionDuration.ShouldBe(TimeSpan.FromSeconds(20));
        s.DisconnectGrace.ShouldBe(TimeSpan.FromSeconds(30));
        s.QuestionCount.ShouldBe(5);
        s.MaxOpenMatchesPerUser.ShouldBe(3);
    }
}
