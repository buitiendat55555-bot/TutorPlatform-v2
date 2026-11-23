using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.QuizBattle;

// DTO của Quiz Battle (REST + hub). Hợp đồng chi tiết: docs/realtime-contract.md mục 4. Tên trường camelCase, enum dạng chuỗi.

// ---------- REST ----------

public sealed record CreateMatchRequest(string? SubjectKey);

public sealed record JoinMatchRequest(string? Code);

public sealed record QuickMatchRequest(string? SubjectKey);

/// <summary>Đối thủ trong phòng (tên hiển thị, không có email).</summary>
public sealed record BattlePlayerRefDto(Guid UserId, string DisplayName);

/// <summary>
/// Kết quả tạo phòng / vào phòng / ghép nhanh. <c>opponent</c> là <c>null</c> khi phòng còn thiếu người (chưa ai vào).
/// <c>isHost</c> cho biết mình là người tạo phòng.
/// </summary>
public sealed record MatchTicketDto(
    Guid MatchId,
    string Code,
    string? SubjectKey,
    int QuestionCount,
    QuizBattleStatus Status,
    bool IsHost,
    BattlePlayerRefDto? Opponent,
    DateTimeOffset CreatedAt
);

/// <summary>Một dòng lịch sử trận của tôi.</summary>
public sealed record MyMatchDto(
    Guid MatchId,
    string Code,
    string? SubjectKey,
    QuizBattleStatus Status,
    QuizBattleEndReason? EndReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt,
    BattlePlayerRefDto? Opponent,
    int MyScore,
    int? OpponentScore,
    BattleOutcome? Outcome
);

/// <summary>Kết cục của tôi trong một trận đã kết thúc.</summary>
public enum BattleOutcome
{
    Win = 0,
    Loss = 1,
    Draw = 2,
}

public sealed record LeaderboardEntryDto(
    int Rank,
    string DisplayName,
    int Wins,
    int Matches,
    long TotalScore,
    bool IsMe
);

public sealed record QuizBattleSubjectDto(string Key, string Name, int QuestionCount);

// ---------- Admin ----------

public sealed record QuizBattleQuestionRequest(
    string? SubjectKey,
    string? GradeLevelKey,
    string? Text,
    IReadOnlyList<string>? Options,
    int? CorrectIndex,
    string? Explanation,
    bool? IsActive
);

public sealed record AdminQuizBattleQuestionDto(
    Guid Id,
    string SubjectKey,
    string? GradeLevelKey,
    string Text,
    IReadOnlyList<string> Options,
    int CorrectIndex,
    string Explanation,
    bool IsActive,
    DateTimeOffset CreatedAt
);

// ---------- Hub: trạng thái và sự kiện ----------

/// <summary>Người chơi trong trạng thái phòng.</summary>
public sealed record BattlePlayerStateDto(
    Guid UserId,
    string DisplayName,
    bool Connected,
    bool Ready,
    int Score
);

/// <summary>Câu hỏi gửi cho người chơi: KHÔNG có đáp án đúng.</summary>
public sealed record QuestionStartedDto(
    Guid MatchId,
    int Index,
    int Total,
    string Text,
    IReadOnlyList<string> Options,
    DateTimeOffset StartedAt,
    DateTimeOffset Deadline,
    int DurationSeconds
);

/// <summary>Kết quả JoinMatch: ảnh chụp trạng thái phòng (để vào lại giữa trận vẫn chơi tiếp được).</summary>
public sealed record MatchStateDto(
    Guid MatchId,
    string Code,
    string? SubjectKey,
    int QuestionCount,
    QuizBattleStatus Status,
    IReadOnlyList<BattlePlayerStateDto> Players,
    QuestionStartedDto? CurrentQuestion,
    bool HasAnsweredCurrent,
    DateTimeOffset ServerTime,
    MatchFinishedDto? Result
);

public sealed record AnswerAckDto(int QuestionIndex, DateTimeOffset ReceivedAt);

public sealed record OpponentJoinedDto(Guid MatchId, Guid UserId, string DisplayName);

public sealed record PlayerPresenceDto(Guid MatchId, Guid UserId, bool Connected);

public sealed record PlayerReadyDto(Guid MatchId, Guid UserId);

public sealed record MatchStartedDto(
    Guid MatchId,
    DateTimeOffset StartedAt,
    int QuestionCount,
    DateTimeOffset FirstQuestionAt
);

public sealed record OpponentAnsweredDto(Guid MatchId, int QuestionIndex, Guid UserId);

public sealed record PlayerQuestionResultDto(
    Guid UserId,
    int? Choice,
    bool Correct,
    int Points,
    int Score
);

public sealed record QuestionResultDto(
    Guid MatchId,
    int Index,
    int CorrectIndex,
    string Explanation,
    IReadOnlyList<PlayerQuestionResultDto> Players
);

public sealed record PlayerFinalDto(
    Guid UserId,
    string DisplayName,
    int Score,
    int CorrectCount,
    int Rank,
    bool IsWinner
);

/// <summary>Kết thúc trận. <c>winnerUserId</c> là <c>null</c> khi hoà (<c>isDraw</c>) hoặc lỗi server.</summary>
public sealed record MatchFinishedDto(
    Guid MatchId,
    QuizBattleStatus Status,
    QuizBattleEndReason Reason,
    Guid? WinnerUserId,
    bool IsDraw,
    IReadOnlyList<PlayerFinalDto> Players
);
