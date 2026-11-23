using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.QuizBattle;

/// <summary>Câu hỏi đã chọn cho một trận (bản chụp trong bộ nhớ của phòng; đáp án đúng chỉ ở server).</summary>
public sealed record QuizBattlePlayQuestion(
    Guid Id,
    string Text,
    IReadOnlyList<string> Options,
    int CorrectIndex,
    string Explanation
);

public sealed record SnapshotPlayer(Guid UserId, string DisplayName, int Score);

/// <summary>Trận đọc từ CSDL cho người chơi <c>userId</c> (chỉ người chơi của trận mới đọc được).</summary>
public sealed record QuizBattleMatchSnapshot(
    Guid MatchId,
    string Code,
    string? SubjectKey,
    int QuestionCount,
    QuizBattleStatus Status,
    IReadOnlyList<SnapshotPlayer> Players,
    MatchFinishedDto? Result
);

public sealed record OutcomePlayer(Guid UserId, int Score, int CorrectCount);

public sealed record OutcomeAnswer(
    Guid UserId,
    int QuestionIndex,
    Guid QuestionId,
    int? Choice,
    bool IsCorrect,
    int Points,
    int? ElapsedMs
);

/// <summary>Kết quả cuối của phòng, ghi vào CSDL một lần trong một giao dịch.</summary>
public sealed record QuizBattleOutcome(
    Guid MatchId,
    QuizBattleEndReason Reason,
    Guid? WinnerUserId,
    IReadOnlyList<OutcomePlayer> Players,
    IReadOnlyList<OutcomeAnswer> Answers
);

/// <summary>
/// Cổng của <see cref="QuizBattleEngine"/> (singleton) tới CSDL: mỗi lệnh chạy trong scope DI riêng nên engine không giữ
/// DbContext. Cài đặt: <c>ScopedQuizBattleMatchStore</c> (gửi command qua mediator).
/// </summary>
public interface IQuizBattleMatchStore
{
    /// <summary><c>null</c> khi không có trận hoặc <paramref name="userId"/> không phải người chơi của trận.</summary>
    Task<QuizBattleMatchSnapshot?> LoadAsync(
        Guid matchId,
        Guid userId,
        CancellationToken cancellationToken
    );

    /// <summary>Chọn câu hỏi, chuyển trận sang <c>InProgress</c>; lỗi khi trận không còn <c>Waiting</c>/chưa đủ hai người/thiếu câu hỏi.</summary>
    Task<Result<IReadOnlyList<QuizBattlePlayQuestion>>> StartAsync(
        Guid matchId,
        CancellationToken cancellationToken
    );

    /// <summary>Ghi kết quả (idempotent: trận đã kết thúc thì trả lại kết quả đã lưu), cộng XP khi chơi hết các câu.</summary>
    Task<Result<MatchFinishedDto>> CompleteAsync(
        QuizBattleOutcome outcome,
        CancellationToken cancellationToken
    );
}

/// <summary>
/// Đẩy sự kiện của phòng tới client (cài ở lớp Api bằng <c>IHubContext</c>). <see cref="AddToMatchAsync"/> được engine gọi
/// SAU khi đã kiểm quyền, trong khoá phòng — nên ảnh chụp trạng thái trả cho người vào và mọi sự kiện sau đó không hở nhau.
/// </summary>
public interface IQuizBattleBroadcaster
{
    Task AddToMatchAsync(string connectionId, Guid matchId, CancellationToken cancellationToken);

    Task SendAsync(
        Guid matchId,
        string eventName,
        object payload,
        CancellationToken cancellationToken
    );
}
