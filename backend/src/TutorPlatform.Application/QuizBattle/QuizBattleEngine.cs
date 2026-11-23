using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.QuizBattle;

/// <summary>
/// Máy chạy trận Quiz Battle (singleton). Trạng thái SỐNG của phòng (ai đã sẵn sàng, câu hiện tại, hạn, đáp án đã nộp,
/// kết nối, hẹn giờ) nằm trong bộ nhớ của MỘT instance — như bảng trắng/presence: nhiều instance cần sticky session hoặc
/// backplane và chuyển trạng thái phòng sang nơi dùng chung. CSDL chỉ giữ vòng đời trận và KẾT QUẢ CUỐI, ghi một lần
/// trong một giao dịch (<see cref="IQuizBattleMatchStore.CompleteAsync"/>).
/// <para>
/// Server điều khiển mọi thứ theo đồng hồ server (<see cref="TimeProvider"/>): phát câu hỏi (không kèm đáp án đúng), nhận
/// đáp án đầu tiên của mỗi người trước hạn, chấm điểm, đóng câu khi cả hai đã trả lời hoặc hết giờ, phát kết quả, nghỉ rồi
/// sang câu tiếp. Mọi thao tác trên một phòng tuần tự qua <c>Room.Gate</c>; sự kiện gửi trong khoá để đúng thứ tự.
/// Ngắt kết nối giữa trận quá <see cref="QuizBattleSettings.DisconnectGrace"/> ⇒ xử thua (<c>Abandoned</c>, không XP).
/// </para>
/// </summary>
public sealed partial class QuizBattleEngine(
    IQuizBattleMatchStore store,
    IQuizBattleBroadcaster broadcaster,
    QuizBattleSettings settings,
    QuizBattleRateLimiter limiter,
    TimeProvider time,
    ILogger<QuizBattleEngine> logger
)
{
    private const int CompleteAttempts = 3;

    private readonly ConcurrentDictionary<Guid, Room> _rooms = new();
    private readonly ConcurrentDictionary<string, Guid> _connections = new(StringComparer.Ordinal);

    /// <summary>Số phòng đang giữ trong bộ nhớ (dùng cho test/giám sát).</summary>
    public int RoomCount => _rooms.Count;

    /// <summary>
    /// Vào phòng bằng kết nối này (sau khi kiểm chính mình là người chơi của trận qua CSDL). Trả ảnh chụp trạng thái; trận
    /// đã kết thúc ⇒ trả kết quả đã lưu. Gọi lại với cùng trận là idempotent (vào lại sau khi mất mạng vẫn chơi tiếp).
    /// </summary>
    public async Task<Result<MatchStateDto>> JoinAsync(
        Guid userId,
        string connectionId,
        Guid matchId,
        CancellationToken cancellationToken
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(connectionId);
        if (!limiter.TryAcquire(userId))
        {
            return QuizBattleErrors.RateLimited;
        }

        if (_connections.TryGetValue(connectionId, out var current) && current != matchId)
        {
            return QuizBattleErrors.AlreadyInMatch;
        }

        var snapshot = await store.LoadAsync(matchId, userId, cancellationToken);
        if (snapshot is null)
        {
            return QuizBattleErrors.MatchNotFound;
        }

        if (snapshot.Status is QuizBattleStatus.Finished or QuizBattleStatus.Abandoned)
        {
            return FinishedState(snapshot, snapshot.Result);
        }

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var room = _rooms.GetOrAdd(matchId, id => new Room(id));
            await room.Gate.WaitAsync(cancellationToken);
            try
            {
                if (room.Closed)
                {
                    continue;
                }

                if (snapshot.Status == QuizBattleStatus.InProgress && !room.Started)
                {
                    // CSDL nói đang chơi mà bộ nhớ không có phòng: server đã khởi động lại giữa trận ⇒ đóng trận.
                    return await AbandonOrphanAsync(room, snapshot, cancellationToken);
                }

                Sync(room, snapshot);
                var player = room.Players[userId];
                var first = player.Connections.Count == 0;
                player.Connections.Add(connectionId);
                _connections[connectionId] = matchId;
                player.Grace.Cancel();
                if (first)
                {
                    await SendAsync(
                        room,
                        RealtimeEventNames.PlayerPresenceChanged,
                        new PlayerPresenceDto(matchId, userId, true)
                    );
                }

                await broadcaster.AddToMatchAsync(connectionId, matchId, cancellationToken);
                return BuildState(room, snapshot, userId);
            }
            finally
            {
                room.Gate.Release();
            }
        }

        return QuizBattleErrors.MatchUnavailable;
    }

    /// <summary>Đánh dấu sẵn sàng; khi đủ hai người và cả hai sẵn sàng thì bắt đầu trận.</summary>
    public async Task<Result> ReadyAsync(
        Guid userId,
        string connectionId,
        CancellationToken cancellationToken
    )
    {
        if (!limiter.TryAcquire(userId))
        {
            return QuizBattleErrors.RateLimited;
        }

        return await WithRoomAsync(
            connectionId,
            userId,
            async (room, player) =>
            {
                if (room.Started)
                {
                    return QuizBattleErrors.AlreadyStarted;
                }

                if (room.Players.Count < 2)
                {
                    // Người thứ hai có thể vừa vào qua REST: nạp lại danh sách người chơi.
                    var fresh = await store.LoadAsync(room.MatchId, userId, cancellationToken);
                    if (fresh is not null)
                    {
                        Sync(room, fresh);
                    }
                }

                if (!player.Ready)
                {
                    player.Ready = true;
                    await SendAsync(
                        room,
                        RealtimeEventNames.PlayerReady,
                        new PlayerReadyDto(room.MatchId, userId)
                    );
                }

                if (room.Players.Count == 2 && room.Players.Values.All(p => p.Ready))
                {
                    return await BeginAsync(room, cancellationToken);
                }

                return Result.Success();
            }
        );
    }

    /// <summary>
    /// Nộp đáp án cho câu <paramref name="questionIndex"/>. Chỉ lần đầu của mỗi người cho mỗi câu; hạn kiểm theo đồng hồ
    /// server (sau hạn ⇒ <c>quiz_battle.question_closed</c>). Không trả đúng/sai — kết quả chỉ lộ ở <c>QuestionResult</c>.
    /// </summary>
    public async Task<Result<AnswerAckDto>> SubmitAnswerAsync(
        Guid userId,
        string connectionId,
        int questionIndex,
        int choice
    )
    {
        if (choice is < 0 or >= QuizBattleScoring.OptionCount)
        {
            return QuizBattleErrors.InvalidChoice;
        }

        if (!limiter.TryAcquire(userId))
        {
            return QuizBattleErrors.RateLimited;
        }

        var result = await WithRoomAsync(
            connectionId,
            userId,
            async (room, player) =>
            {
                if (!room.Started)
                {
                    return QuizBattleErrors.NotInProgress;
                }

                var now = time.GetUtcNow();
                if (!room.QuestionOpen || room.Current != questionIndex)
                {
                    return QuizBattleErrors.QuestionClosed;
                }

                if (now > room.Deadline)
                {
                    // Quá hạn mà hẹn giờ chưa kịp đóng câu: đóng ngay, không nhận đáp án.
                    await CloseQuestionAsync(room, questionIndex);
                    return QuizBattleErrors.QuestionClosed;
                }

                if (player.Answers.ContainsKey(questionIndex))
                {
                    return QuizBattleErrors.AlreadyAnswered;
                }

                var question = room.Questions[questionIndex];
                var correct = choice == question.CorrectIndex;
                var points = QuizBattleScoring.Points(
                    correct,
                    room.Deadline - now,
                    settings.QuestionDuration
                );
                player.Answers[questionIndex] = new AnswerRecord(
                    question.Id,
                    choice,
                    correct,
                    points,
                    (int)Math.Max(0, (now - room.QuestionStartedAt).TotalMilliseconds)
                );
                await SendAsync(
                    room,
                    RealtimeEventNames.OpponentAnswered,
                    new OpponentAnsweredDto(room.MatchId, questionIndex, userId)
                );
                if (room.Players.Values.All(p => p.Answers.ContainsKey(questionIndex)))
                {
                    await CloseQuestionAsync(room, questionIndex);
                }

                return Result.Success();
            }
        );
        return result.IsSuccess ? new AnswerAckDto(questionIndex, time.GetUtcNow()) : result.Error;
    }

    /// <summary>Kết nối ngắt/rời phòng. Người chơi hết kết nối giữa trận ⇒ bắt đầu đếm thời hạn nối lại.</summary>
    /// <returns>Id trận mà kết nối vừa rời (để hub gỡ kết nối khỏi group), <c>null</c> nếu kết nối chưa vào trận nào.</returns>
    public async Task<Guid?> DisconnectAsync(string connectionId)
    {
        if (
            string.IsNullOrEmpty(connectionId)
            || !_connections.TryRemove(connectionId, out var matchId)
        )
        {
            return null;
        }

        if (_rooms.TryGetValue(matchId, out var room))
        {
            await DetachAsync(room, connectionId);
        }

        return matchId;
    }

    private async Task DetachAsync(Room room, string connectionId)
    {
        await room.Gate.WaitAsync();
        try
        {
            if (room.Closed)
            {
                return;
            }

            var player = room.Players.Values.FirstOrDefault(p =>
                p.Connections.Remove(connectionId)
            );
            if (player is null || player.Connections.Count > 0)
            {
                return;
            }

            if (!room.Started)
            {
                player.Ready = false;
            }

            // Hẹn giờ xử thua TRƯỚC khi báo mất kết nối: đối thủ thấy sự kiện là chắc chắn đồng hồ đã chạy.
            if (room.Started)
            {
                Arm(player.Grace, settings.DisconnectGrace, room, () => ForfeitAsync(room, player));
            }

            await SendAsync(
                room,
                RealtimeEventNames.PlayerPresenceChanged,
                new PlayerPresenceDto(room.MatchId, player.UserId, false)
            );
            if (!room.Started && room.Players.Values.All(p => p.Connections.Count == 0))
            {
                // Phòng chờ không còn ai: bỏ khỏi bộ nhớ (trạng thái chờ dựng lại được từ CSDL khi có người vào).
                CloseRoom(room);
            }
        }
        catch (Exception ex)
        {
            LogDisconnectFailed(ex, room.MatchId);
        }
        finally
        {
            room.Gate.Release();
        }
    }

    // ---------- Điều khiển trận (luôn gọi trong khoá phòng) ----------

    private async Task<Result> BeginAsync(Room room, CancellationToken cancellationToken)
    {
        var started = await store.StartAsync(room.MatchId, cancellationToken);
        if (started.IsFailure)
        {
            foreach (var p in room.Players.Values)
            {
                p.Ready = false;
            }

            return started.Error;
        }

        var now = time.GetUtcNow();
        room.Questions = [.. started.Value];
        room.Started = true;
        room.Current = -1;
        await SendAsync(
            room,
            RealtimeEventNames.MatchStarted,
            new MatchStartedDto(room.MatchId, now, room.Questions.Count, now + settings.Countdown)
        );
        foreach (var p in room.Players.Values.Where(p => p.Connections.Count == 0))
        {
            Arm(p.Grace, settings.DisconnectGrace, room, () => ForfeitAsync(room, p));
        }

        if (settings.Countdown <= TimeSpan.Zero)
        {
            await StartQuestionAsync(room, 0);
        }
        else
        {
            Arm(room.Step, settings.Countdown, room, () => StartQuestionAsync(room, 0));
        }

        return Result.Success();
    }

    private async Task StartQuestionAsync(Room room, int index)
    {
        var question = room.Questions[index];
        var now = time.GetUtcNow();
        room.Current = index;
        room.QuestionOpen = true;
        room.QuestionStartedAt = now;
        room.Deadline = now + settings.QuestionDuration;
        Arm(room.Step, settings.QuestionDuration, room, () => CloseQuestionAsync(room, index));
        await SendAsync(
            room,
            RealtimeEventNames.QuestionStarted,
            QuestionPayload(room, index, question)
        );
    }

    private async Task CloseQuestionAsync(Room room, int index)
    {
        if (!room.QuestionOpen || room.Current != index)
        {
            return;
        }

        room.QuestionOpen = false;
        room.Step.Cancel();
        var question = room.Questions[index];
        foreach (var p in room.Players.Values.Where(p => !p.Answers.ContainsKey(index)))
        {
            p.Answers[index] = new AnswerRecord(question.Id, null, false, 0, null);
        }

        var hasNext = index + 1 < room.Questions.Count;
        if (hasNext && settings.ResultPause > TimeSpan.Zero)
        {
            // Hẹn câu kế TRƯỚC khi phát kết quả: client thấy kết quả là chắc chắn hẹn giờ đã có (và test tiến giờ không lệch).
            Arm(room.Step, settings.ResultPause, room, () => StartQuestionAsync(room, index + 1));
        }

        await SendAsync(
            room,
            RealtimeEventNames.QuestionResult,
            new QuestionResultDto(
                room.MatchId,
                index,
                question.CorrectIndex,
                question.Explanation,
                [
                    .. room.Players.Values.Select(p =>
                    {
                        var a = p.Answers[index];
                        return new PlayerQuestionResultDto(
                            p.UserId,
                            a.Choice,
                            a.Correct,
                            a.Points,
                            p.Score
                        );
                    }),
                ]
            )
        );

        if (!hasNext)
        {
            await FinishAsync(room, QuizBattleEndReason.Completed, null);
        }
        else if (settings.ResultPause <= TimeSpan.Zero)
        {
            await StartQuestionAsync(room, index + 1);
        }
    }

    private Task ForfeitAsync(Room room, PlayerState loser)
    {
        if (!room.Started || loser.Connections.Count > 0)
        {
            return Task.CompletedTask;
        }

        var winner = room.Players.Values.FirstOrDefault(p => p.UserId != loser.UserId);
        return FinishAsync(room, QuizBattleEndReason.OpponentDisconnected, winner?.UserId);
    }

    /// <summary>Ghi kết quả (thử lại tối đa 3 lần), đóng phòng rồi phát <c>MatchFinished</c> — chỉ sau khi đã commit.</summary>
    private async Task FinishAsync(Room room, QuizBattleEndReason reason, Guid? forcedWinner)
    {
        room.QuestionOpen = false;
        room.Step.Cancel();
        var players = room.Players.Values.ToList();
        Guid? winner = forcedWinner;
        if (reason == QuizBattleEndReason.Completed && players.Count == 2)
        {
            winner = QuizBattleScoring.WinnerIndex(players[0].Score, players[1].Score) is { } w
                ? players[w].UserId
                : null;
        }

        var outcome = new QuizBattleOutcome(
            room.MatchId,
            reason,
            winner,
            [.. players.Select(p => new OutcomePlayer(p.UserId, p.Score, p.CorrectCount))],
            [
                .. players.SelectMany(p =>
                    p.Answers.OrderBy(a => a.Key)
                        .Select(a => new OutcomeAnswer(
                            p.UserId,
                            a.Key,
                            a.Value.QuestionId,
                            a.Value.Choice,
                            a.Value.Correct,
                            a.Value.Points,
                            a.Value.ElapsedMs
                        ))
                ),
            ]
        );

        Result<MatchFinishedDto> saved = Result<MatchFinishedDto>.Failure(
            QuizBattleErrors.MatchUnavailable
        );
        for (var attempt = 1; attempt <= CompleteAttempts; attempt++)
        {
            try
            {
                saved = await store.CompleteAsync(outcome, CancellationToken.None);
                if (saved.IsSuccess)
                {
                    break;
                }
            }
            catch (Exception ex)
            {
                LogCompleteFailed(ex, room.MatchId, attempt);
            }

            if (attempt < CompleteAttempts)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt));
            }
        }

        var payload = saved.IsSuccess
            ? saved.Value
            : new MatchFinishedDto(
                room.MatchId,
                QuizBattleStatus.Abandoned,
                QuizBattleEndReason.ServerError,
                null,
                false,
                [
                    .. players.Select(p => new PlayerFinalDto(
                        p.UserId,
                        p.DisplayName,
                        p.Score,
                        p.CorrectCount,
                        QuizBattleScoring.Rank(p.Score, players.Select(x => x.Score)),
                        false
                    )),
                ]
            );
        CloseRoom(room);
        await broadcaster.SendAsync(
            room.MatchId,
            RealtimeEventNames.MatchFinished,
            payload,
            CancellationToken.None
        );
    }

    /// <summary>
    /// Đóng các phòng của những trận vừa bị dọn là hết hạn trong CSDL (<c>Abandoned</c>/<c>Expired</c>, không XP): huỷ hẹn
    /// giờ, gỡ phòng và kết nối khỏi bộ nhớ rồi báo client còn kết nối bằng <c>MatchFinished</c>. Phòng không có trong bộ
    /// nhớ (không ai đang kết nối) thì bỏ qua.
    /// </summary>
    public async Task CloseExpiredAsync(IReadOnlyCollection<Guid> matchIds)
    {
        ArgumentNullException.ThrowIfNull(matchIds);
        foreach (var matchId in matchIds)
        {
            if (!_rooms.TryGetValue(matchId, out var room))
            {
                continue;
            }

            await room.Gate.WaitAsync();
            try
            {
                if (room.Closed)
                {
                    continue;
                }

                var players = room.Players.Values.ToList();
                var payload = new MatchFinishedDto(
                    room.MatchId,
                    QuizBattleStatus.Abandoned,
                    QuizBattleEndReason.Expired,
                    null,
                    false,
                    [
                        .. players.Select(p => new PlayerFinalDto(
                            p.UserId,
                            p.DisplayName,
                            p.Score,
                            p.CorrectCount,
                            QuizBattleScoring.Rank(p.Score, players.Select(x => x.Score)),
                            false
                        )),
                    ]
                );
                room.QuestionOpen = false;
                CloseRoom(room);
                await broadcaster.SendAsync(
                    room.MatchId,
                    RealtimeEventNames.MatchFinished,
                    payload,
                    CancellationToken.None
                );
            }
            finally
            {
                room.Gate.Release();
            }
        }
    }

    private async Task<Result<MatchStateDto>> AbandonOrphanAsync(
        Room room,
        QuizBattleMatchSnapshot snapshot,
        CancellationToken cancellationToken
    )
    {
        var outcome = new QuizBattleOutcome(
            room.MatchId,
            QuizBattleEndReason.ServerError,
            null,
            [.. snapshot.Players.Select(p => new OutcomePlayer(p.UserId, 0, 0))],
            []
        );
        var saved = await store.CompleteAsync(outcome, cancellationToken);
        CloseRoom(room);
        return saved.IsSuccess ? FinishedState(snapshot, saved.Value) : saved.Error;
    }

    // ---------- Tiện ích ----------

    private async Task<Result> WithRoomAsync(
        string connectionId,
        Guid userId,
        Func<Room, PlayerState, Task<Result>> action
    )
    {
        if (
            string.IsNullOrEmpty(connectionId)
            || !_connections.TryGetValue(connectionId, out var matchId)
            || !_rooms.TryGetValue(matchId, out var room)
        )
        {
            return QuizBattleErrors.NotJoined;
        }

        await room.Gate.WaitAsync();
        try
        {
            if (
                room.Closed
                || !room.Players.TryGetValue(userId, out var player)
                || !player.Connections.Contains(connectionId)
            )
            {
                return QuizBattleErrors.NotJoined;
            }

            return await action(room, player);
        }
        finally
        {
            room.Gate.Release();
        }
    }

    private Task SendAsync(Room room, string eventName, object payload) =>
        broadcaster.SendAsync(room.MatchId, eventName, payload, CancellationToken.None);

    private void CloseRoom(Room room)
    {
        room.Closed = true;
        room.Step.Cancel();
        foreach (var p in room.Players.Values)
        {
            p.Grace.Cancel();
            foreach (var c in p.Connections)
            {
                _connections.TryRemove(new KeyValuePair<string, Guid>(c, room.MatchId));
            }
        }

        _rooms.TryRemove(new KeyValuePair<Guid, Room>(room.MatchId, room));
    }

    private static void Sync(Room room, QuizBattleMatchSnapshot snapshot)
    {
        room.Code = snapshot.Code;
        room.SubjectKey = snapshot.SubjectKey;
        room.QuestionCount = snapshot.QuestionCount;
        foreach (var p in snapshot.Players.Where(p => !room.Players.ContainsKey(p.UserId)))
        {
            room.Players[p.UserId] = new PlayerState(p.UserId, p.DisplayName);
        }
    }

    private QuestionStartedDto QuestionPayload(Room room, int index, QuizBattlePlayQuestion q) =>
        new(
            room.MatchId,
            index,
            room.Questions.Count,
            q.Text,
            q.Options,
            room.QuestionStartedAt,
            room.Deadline,
            (int)settings.QuestionDuration.TotalSeconds
        );

    private MatchStateDto BuildState(Room room, QuizBattleMatchSnapshot snapshot, Guid userId) =>
        new(
            room.MatchId,
            room.Code,
            room.SubjectKey,
            room.Started ? room.Questions.Count : snapshot.QuestionCount,
            room.Started ? QuizBattleStatus.InProgress : QuizBattleStatus.Waiting,
            [
                .. room.Players.Values.Select(p => new BattlePlayerStateDto(
                    p.UserId,
                    p.DisplayName,
                    p.Connections.Count > 0,
                    p.Ready,
                    p.Score
                )),
            ],
            room.Started && room.QuestionOpen
                ? QuestionPayload(room, room.Current, room.Questions[room.Current])
                : null,
            room.Started
                && room.QuestionOpen
                && room.Players[userId].Answers.ContainsKey(room.Current),
            time.GetUtcNow(),
            null
        );

    private MatchStateDto FinishedState(
        QuizBattleMatchSnapshot snapshot,
        MatchFinishedDto? result
    ) =>
        new(
            snapshot.MatchId,
            snapshot.Code,
            snapshot.SubjectKey,
            snapshot.QuestionCount,
            result?.Status ?? snapshot.Status,
            [
                .. snapshot.Players.Select(p => new BattlePlayerStateDto(
                    p.UserId,
                    p.DisplayName,
                    false,
                    false,
                    result?.Players.FirstOrDefault(x => x.UserId == p.UserId)?.Score ?? p.Score
                )),
            ],
            null,
            false,
            time.GetUtcNow(),
            result
        );

    /// <summary>Hẹn <paramref name="action"/> sau <paramref name="due"/>; chạy trong khoá phòng, bỏ qua nếu đã bị huỷ/thay.</summary>
    private void Arm(Ticker ticker, TimeSpan due, Room room, Func<Task> action)
    {
        ticker.Cancel();
        var token = ticker.Token;
        ticker.Timer = time.CreateTimer(
            _ => _ = Task.Run(() => RunTimerAsync(room, ticker, token, action)),
            null,
            due,
            Timeout.InfiniteTimeSpan
        );
    }

    private async Task RunTimerAsync(Room room, Ticker ticker, int token, Func<Task> action)
    {
        try
        {
            await room.Gate.WaitAsync();
            try
            {
                if (!room.Closed && ticker.Token == token)
                {
                    await action();
                }
            }
            finally
            {
                room.Gate.Release();
            }
        }
        catch (Exception ex)
        {
            LogTimerFailed(ex, room.MatchId);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Quiz Battle: lỗi khi xử lý ngắt kết nối của trận {MatchId}."
    )]
    private partial void LogDisconnectFailed(Exception exception, Guid matchId);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Quiz Battle: lưu kết quả trận {MatchId} lỗi (lần {Attempt})."
    )]
    private partial void LogCompleteFailed(Exception exception, Guid matchId, int attempt);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Quiz Battle: lỗi hẹn giờ của trận {MatchId}."
    )]
    private partial void LogTimerFailed(Exception exception, Guid matchId);

    // ---------- Trạng thái phòng ----------

    private sealed record AnswerRecord(
        Guid QuestionId,
        int? Choice,
        bool Correct,
        int Points,
        int? ElapsedMs
    );

    private sealed class Ticker
    {
        public ITimer? Timer { get; set; }

        public int Token { get; private set; }

        public void Cancel()
        {
            Token++;
            Timer?.Dispose();
            Timer = null;
        }
    }

    private sealed class PlayerState(Guid userId, string displayName)
    {
        public Guid UserId { get; } = userId;

        public string DisplayName { get; } = displayName;

        public HashSet<string> Connections { get; } = new(StringComparer.Ordinal);

        public bool Ready { get; set; }

        public Dictionary<int, AnswerRecord> Answers { get; } = [];

        public Ticker Grace { get; } = new();

        public int Score => Answers.Values.Sum(a => a.Points);

        public int CorrectCount => Answers.Values.Count(a => a.Correct);
    }

    private sealed class Room(Guid matchId)
    {
        public Guid MatchId { get; } = matchId;

        public SemaphoreSlim Gate { get; } = new(1, 1);

        /// <summary>Người chơi theo thứ tự vào phòng (chủ phòng trước).</summary>
        public Dictionary<Guid, PlayerState> Players { get; } = [];

        public string Code { get; set; } = string.Empty;

        public string? SubjectKey { get; set; }

        public int QuestionCount { get; set; }

        public bool Started { get; set; }

        public bool Closed { get; set; }

        public List<QuizBattlePlayQuestion> Questions { get; set; } = [];

        public int Current { get; set; } = -1;

        public bool QuestionOpen { get; set; }

        public DateTimeOffset QuestionStartedAt { get; set; }

        public DateTimeOffset Deadline { get; set; }

        public Ticker Step { get; } = new();
    }
}
