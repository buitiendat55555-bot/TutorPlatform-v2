using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.Classroom;

// Kiểm tra nhanh trong lớp (Đợt 4): gia sư bấm "Kiểm tra nhanh", AI soạn 3 câu từ ~10 phút lời giảng gần nhất (hoặc tài liệu
// buổi học), cả lớp trả lời theo cùng một lịch, bảng xếp hạng cập nhật realtime. Lịch xác định hoàn toàn từ StartsAt (giống
// đồng hồ giải lao): client tự tính câu đang mở từ serverNow nên server không cần hẹn giờ. Trạng thái chỉ trong bộ nhớ.

/// <summary>Luật cố định của kiểm tra nhanh trong lớp.</summary>
public static class LiveQuizRules
{
    public const int QuestionCount = 3;

    /// <summary>Đếm ngược "Chuẩn bị" trước câu đầu.</summary>
    public static readonly TimeSpan Countdown = TimeSpan.FromSeconds(5);

    /// <summary>Thời gian trả lời mỗi câu (điểm tốc độ tính theo thời gian còn lại, luật của Quiz Battle).</summary>
    public static readonly TimeSpan QuestionTime = TimeSpan.FromSeconds(20);

    /// <summary>Thời gian xem đáp án + bảng xếp hạng sau mỗi câu.</summary>
    public static readonly TimeSpan RevealTime = TimeSpan.FromSeconds(6);

    /// <summary>Lấy lời giảng trong khoảng này trở lại làm nguồn.</summary>
    public static readonly TimeSpan LectureWindow = TimeSpan.FromMinutes(10);

    /// <summary>~10 phút nói vẫn vừa ngân sách ngữ cảnh model cục bộ (cắt phần cũ nhất nếu dài hơn).</summary>
    public const int MaxLectureChars = 3000;

    /// <summary>Kết quả còn xem được (bảng xếp hạng cuối) trong khoảng này sau khi kết thúc.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromMinutes(30);

    public static TimeSpan Slot => QuestionTime + RevealTime;

    public static DateTimeOffset OpensAt(DateTimeOffset startsAt, int index) =>
        startsAt + (Slot * index);

    public static DateTimeOffset ClosesAt(DateTimeOffset startsAt, int index) =>
        OpensAt(startsAt, index) + QuestionTime;

    public static DateTimeOffset EndsAt(DateTimeOffset startsAt, int count) =>
        startsAt + (Slot * count);
}

/// <summary>Nguồn câu hỏi: lời giảng vừa ghi, hay tài liệu/bảng trắng của buổi.</summary>
public static class LiveQuizSources
{
    public const string Lecture = "lecture";
    public const string Materials = "materials";
}

/// <summary>
/// Một câu: <see cref="CorrectIndex"/>/<see cref="Explanation"/> chỉ có khi câu đã đóng (hoặc người xem là gia sư) — học viên không
/// đọc được đáp án lúc câu còn mở.
/// </summary>
public sealed record LiveQuizQuestionDto(
    int Index,
    string Question,
    IReadOnlyList<string> Options,
    DateTimeOffset OpensAt,
    DateTimeOffset ClosesAt,
    int? CorrectIndex,
    string? Explanation
);

public sealed record LiveQuizLeaderDto(
    Guid UserId,
    string Name,
    int Score,
    int CorrectCount,
    int Rank
);

public sealed record LiveQuizMyAnswerDto(int QuestionIndex, int Choice, bool Correct, int Points);

/// <summary>
/// Trạng thái kiểm tra nhanh (sự kiện <c>LiveQuizStarted</c>, REST bắt đầu, hub <c>GetLiveQuiz</c>). <see cref="EndsAt"/> sớm hơn
/// lịch nếu gia sư dừng. <see cref="AnsweredCounts"/>: số học viên đã trả lời từng câu.
/// </summary>
public sealed record LiveQuizDto(
    Guid QuizId,
    Guid SessionId,
    string Source,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset ServerNow,
    bool Stopped,
    IReadOnlyList<LiveQuizQuestionDto> Questions,
    IReadOnlyList<LiveQuizLeaderDto> Leaderboard,
    IReadOnlyList<int> AnsweredCounts,
    IReadOnlyList<LiveQuizMyAnswerDto> MyAnswers
);

/// <summary>Kết quả trả lời cho chính người trả lời (đáp án đúng chỉ lộ khi câu đóng, qua <c>GetLiveQuiz</c>).</summary>
public sealed record LiveQuizAnswerResultDto(
    Guid QuizId,
    int QuestionIndex,
    int Choice,
    bool Correct,
    int Points,
    int TotalScore
);

/// <summary>Sự kiện <c>LiveQuizScoresChanged</c> (mọi kết nối trong phòng) sau mỗi câu trả lời.</summary>
public sealed record LiveQuizScoresDto(
    Guid QuizId,
    Guid SessionId,
    IReadOnlyList<LiveQuizLeaderDto> Leaderboard,
    IReadOnlyList<int> AnsweredCounts
);

/// <summary>Sự kiện <c>LiveQuizEnded</c>: gia sư dừng sớm.</summary>
public sealed record LiveQuizEndedDto(Guid QuizId, Guid SessionId, DateTimeOffset EndedAt);

public enum LiveQuizAnswerStatus
{
    Accepted = 0,
    NoQuiz = 1,
    NotOpen = 2,
    AlreadyAnswered = 3,
    InvalidChoice = 4,
}

public sealed record LiveQuizAnswerOutcome(
    LiveQuizAnswerStatus Status,
    LiveQuizAnswerResultDto? Result = null,
    LiveQuizScoresDto? Scores = null
);

/// <summary>Một lần kiểm tra nhanh đang chạy/vừa xong. Mọi truy cập qua khoá của chính nó.</summary>
public sealed class LiveQuizRun
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, Dictionary<int, LiveQuizMyAnswerDto>> _answers = [];

    /// <summary>Khách vào lớp bằng mã QR (Đợt 16): id khách → tên hiển thị (đã gắn "(khách)").</summary>
    private readonly Dictionary<Guid, string> _guests = [];

    public LiveQuizRun(
        Guid quizId,
        Guid sessionId,
        string source,
        DateTimeOffset startsAt,
        IReadOnlyList<QuizQuestionDto> questions,
        IReadOnlyDictionary<Guid, string> students
    )
    {
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(students);
        QuizId = quizId;
        SessionId = sessionId;
        Source = source;
        StartsAt = startsAt;
        Questions = questions;
        Students = students;
        EndsAt = LiveQuizRules.EndsAt(startsAt, questions.Count);
    }

    public Guid QuizId { get; }
    public Guid SessionId { get; }
    public string Source { get; }
    public DateTimeOffset StartsAt { get; }
    public IReadOnlyList<QuizQuestionDto> Questions { get; }

    /// <summary>Học viên của buổi lúc bắt đầu (id → tên), tất cả có mặt trên bảng xếp hạng (0 điểm nếu chưa trả lời).</summary>
    public IReadOnlyDictionary<Guid, string> Students { get; }

    public DateTimeOffset EndsAt { get; private set; }
    public bool Stopped { get; private set; }

    /// <summary>Thêm khách vào bảng xếp hạng (vào trước hoặc trong lúc kiểm tra); đã có ⇒ giữ nguyên.</summary>
    public void AddGuest(Guid guestId, string displayName)
    {
        lock (_gate)
        {
            if (!Students.ContainsKey(guestId))
            {
                _guests.TryAdd(guestId, displayName);
            }
        }
    }

    public bool IsRunning(DateTimeOffset now)
    {
        lock (_gate)
        {
            return now < EndsAt;
        }
    }

    public bool Stop(DateTimeOffset now)
    {
        lock (_gate)
        {
            if (now >= EndsAt)
            {
                return false;
            }

            EndsAt = now;
            Stopped = true;
            return true;
        }
    }

    public LiveQuizAnswerOutcome Answer(
        Guid userId,
        int questionIndex,
        int choice,
        DateTimeOffset now
    )
    {
        lock (_gate)
        {
            if (!Students.ContainsKey(userId) && !_guests.ContainsKey(userId))
            {
                return new(LiveQuizAnswerStatus.NoQuiz);
            }

            if (questionIndex < 0 || questionIndex >= Questions.Count)
            {
                return new(LiveQuizAnswerStatus.NotOpen);
            }

            var question = Questions[questionIndex];
            if (choice < 0 || choice >= question.Options.Count)
            {
                return new(LiveQuizAnswerStatus.InvalidChoice);
            }

            var opens = LiveQuizRules.OpensAt(StartsAt, questionIndex);
            var closes = LiveQuizRules.ClosesAt(StartsAt, questionIndex);
            if (now < opens || now >= closes || now >= EndsAt)
            {
                return new(LiveQuizAnswerStatus.NotOpen);
            }

            if (!_answers.TryGetValue(userId, out var mine))
            {
                mine = [];
                _answers[userId] = mine;
            }

            if (mine.ContainsKey(questionIndex))
            {
                return new(LiveQuizAnswerStatus.AlreadyAnswered);
            }

            var correct = choice == question.CorrectIndex;
            var points = QuizBattleScoring.Points(
                correct,
                closes - now,
                LiveQuizRules.QuestionTime
            );
            mine[questionIndex] = new LiveQuizMyAnswerDto(questionIndex, choice, correct, points);
            var total = mine.Values.Sum(a => a.Points);
            return new(
                LiveQuizAnswerStatus.Accepted,
                new LiveQuizAnswerResultDto(QuizId, questionIndex, choice, correct, points, total),
                ScoresLocked()
            );
        }
    }

    public LiveQuizScoresDto Scores()
    {
        lock (_gate)
        {
            return ScoresLocked();
        }
    }

    /// <summary>Ảnh chụp cho <paramref name="viewerId"/>: gia sư thấy đáp án mọi câu; học viên chỉ thấy đáp án câu đã đóng.</summary>
    public LiveQuizDto Snapshot(Guid viewerId, bool viewerIsTutor, DateTimeOffset now)
    {
        lock (_gate)
        {
            var questions = Questions
                .Select(
                    (q, i) =>
                    {
                        var closes = LiveQuizRules.ClosesAt(StartsAt, i);
                        var reveal = viewerIsTutor || now >= closes || now >= EndsAt;
                        return new LiveQuizQuestionDto(
                            i,
                            q.Question,
                            q.Options,
                            LiveQuizRules.OpensAt(StartsAt, i),
                            closes,
                            reveal ? q.CorrectIndex : null,
                            reveal ? q.Explanation : null
                        );
                    }
                )
                .ToList();
            var scores = ScoresLocked();
            IReadOnlyList<LiveQuizMyAnswerDto> mine = _answers.TryGetValue(viewerId, out var own)
                ? [.. own.Values.OrderBy(a => a.QuestionIndex)]
                : [];
            return new LiveQuizDto(
                QuizId,
                SessionId,
                Source,
                StartsAt,
                EndsAt,
                now,
                Stopped,
                questions,
                scores.Leaderboard,
                scores.AnsweredCounts,
                mine
            );
        }
    }

    private LiveQuizScoresDto ScoresLocked()
    {
        var totals = Students
            .Concat(_guests)
            .Select(s =>
            {
                var answers = _answers.TryGetValue(s.Key, out var a) ? a.Values : null;
                return (
                    UserId: s.Key,
                    Name: s.Value,
                    Score: answers?.Sum(x => x.Points) ?? 0,
                    Correct: answers?.Count(x => x.Correct) ?? 0
                );
            })
            .ToList();
        var all = totals.Select(t => t.Score).ToList();
        var leaderboard = totals
            .Select(t => new LiveQuizLeaderDto(
                t.UserId,
                t.Name,
                t.Score,
                t.Correct,
                QuizBattleScoring.Rank(t.Score, all)
            ))
            .OrderBy(l => l.Rank)
            .ThenBy(l => l.Name, StringComparer.Ordinal)
            .ToList();
        var counts = Enumerable
            .Range(0, Questions.Count)
            .Select(i => _answers.Values.Count(a => a.ContainsKey(i)))
            .ToList();
        return new LiveQuizScoresDto(QuizId, SessionId, leaderboard, counts);
    }
}

/// <summary>Kiểm tra nhanh theo phòng (singleton, trong bộ nhớ): mỗi phòng tối đa một lần đang chạy hoặc đang soạn.</summary>
public interface ILiveQuizStore
{
    /// <summary>Giữ chỗ "đang soạn" (chặn bấm hai lần); <c>false</c> nếu đang soạn hoặc đang có kiểm tra chạy.</summary>
    bool TryBeginGenerating(Guid sessionId, DateTimeOffset now);

    /// <summary>Bỏ giữ chỗ khi soạn lỗi.</summary>
    void CancelGenerating(Guid sessionId);

    /// <summary>Đặt lần kiểm tra mới cho phòng (thay lần cũ đã xong) và bỏ giữ chỗ.</summary>
    void Start(LiveQuizRun run);

    /// <summary>Gỡ lượt vừa bắt đầu (lưu CSDL lỗi ⇒ học viên chưa hề nhận sự kiện bắt đầu) — chỉ khi đúng lượt đó.</summary>
    void Abort(LiveQuizRun run);

    /// <summary>Lần gần nhất của phòng (đang chạy hoặc xong chưa quá <see cref="LiveQuizRules.Retention"/>).</summary>
    LiveQuizRun? Get(Guid sessionId, DateTimeOffset now);
}

/// <inheritdoc />
public sealed class LiveQuizStore : ILiveQuizStore
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, LiveQuizRun> _runs = [];
    private readonly HashSet<Guid> _generating = [];

    public bool TryBeginGenerating(Guid sessionId, DateTimeOffset now)
    {
        lock (_gate)
        {
            Prune(now);
            if (
                _generating.Contains(sessionId)
                || (_runs.TryGetValue(sessionId, out var run) && run.IsRunning(now))
            )
            {
                return false;
            }

            _generating.Add(sessionId);
            return true;
        }
    }

    public void CancelGenerating(Guid sessionId)
    {
        lock (_gate)
        {
            _generating.Remove(sessionId);
        }
    }

    public void Start(LiveQuizRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        lock (_gate)
        {
            _runs[run.SessionId] = run;
            _generating.Remove(run.SessionId);
        }
    }

    public void Abort(LiveQuizRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        lock (_gate)
        {
            if (_runs.TryGetValue(run.SessionId, out var current) && ReferenceEquals(current, run))
            {
                _runs.Remove(run.SessionId);
            }
        }
    }

    public LiveQuizRun? Get(Guid sessionId, DateTimeOffset now)
    {
        lock (_gate)
        {
            return
                _runs.TryGetValue(sessionId, out var run)
                && now < run.EndsAt + LiveQuizRules.Retention
                ? run
                : null;
        }
    }

    private void Prune(DateTimeOffset now)
    {
        foreach (
            var key in _runs
                .Where(p => now >= p.Value.EndsAt + LiveQuizRules.Retention)
                .Select(p => p.Key)
                .ToList()
        )
        {
            _runs.Remove(key);
        }
    }
}
