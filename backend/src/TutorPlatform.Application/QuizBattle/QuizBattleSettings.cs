using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.QuizBattle;

/// <summary>
/// Cấu hình Quiz Battle (singleton, mục <c>QuizBattle:*</c>; Infrastructure dựng từ cấu hình): thời gian mỗi câu, nghỉ
/// giữa các câu, đếm ngược trước câu đầu, thời hạn chờ nối lại khi mất kết nối, số câu mỗi trận, trần số trận đang mở của
/// một người, thời hạn phòng chờ/trận bị bỏ rơi trước khi bị dọn, giới hạn thao tác hub.
/// </summary>
public sealed class QuizBattleSettings
{
    public const int DefaultQuestionSeconds = 20;
    public const int DefaultResultPauseSeconds = 4;
    public const int DefaultCountdownSeconds = 3;
    public const int DefaultDisconnectGraceSeconds = 30;
    public const int DefaultMaxOpenMatchesPerUser = 3;
    public const int DefaultStaleMinutes = 15;
    public const int DefaultActionsPerWindow = 20;
    public const int DefaultActionWindowSeconds = 10;
    public const int DefaultMaxXpMatchesPerDay = 5;
    public const int DefaultMaxXpMatchesPerPairPerDay = 2;

    public QuizBattleSettings(
        int questionSeconds = DefaultQuestionSeconds,
        int resultPauseSeconds = DefaultResultPauseSeconds,
        int countdownSeconds = DefaultCountdownSeconds,
        int disconnectGraceSeconds = DefaultDisconnectGraceSeconds,
        int questionCount = QuizBattleScoring.DefaultQuestionCount,
        int maxOpenMatchesPerUser = DefaultMaxOpenMatchesPerUser,
        int staleMinutes = DefaultStaleMinutes,
        int actionsPerWindow = DefaultActionsPerWindow,
        int actionWindowSeconds = DefaultActionWindowSeconds,
        int maxXpMatchesPerDay = DefaultMaxXpMatchesPerDay,
        int maxXpMatchesPerPairPerDay = DefaultMaxXpMatchesPerPairPerDay
    )
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(questionSeconds, 5);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(questionSeconds, 120);
        ArgumentOutOfRangeException.ThrowIfNegative(resultPauseSeconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(resultPauseSeconds, 30);
        ArgumentOutOfRangeException.ThrowIfNegative(countdownSeconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(countdownSeconds, 30);
        ArgumentOutOfRangeException.ThrowIfLessThan(disconnectGraceSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(disconnectGraceSeconds, 300);
        ArgumentOutOfRangeException.ThrowIfLessThan(questionCount, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(questionCount, 20);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxOpenMatchesPerUser, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(staleMinutes, 2);
        ArgumentOutOfRangeException.ThrowIfLessThan(actionsPerWindow, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(actionWindowSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(maxXpMatchesPerDay);
        ArgumentOutOfRangeException.ThrowIfNegative(maxXpMatchesPerPairPerDay);
        QuestionDuration = TimeSpan.FromSeconds(questionSeconds);
        ResultPause = TimeSpan.FromSeconds(resultPauseSeconds);
        Countdown = TimeSpan.FromSeconds(countdownSeconds);
        DisconnectGrace = TimeSpan.FromSeconds(disconnectGraceSeconds);
        QuestionCount = questionCount;
        MaxOpenMatchesPerUser = maxOpenMatchesPerUser;
        StaleAfter = TimeSpan.FromMinutes(staleMinutes);
        ActionsPerWindow = actionsPerWindow;
        ActionWindow = TimeSpan.FromSeconds(actionWindowSeconds);
        MaxXpMatchesPerDay = maxXpMatchesPerDay;
        MaxXpMatchesPerPairPerDay = maxXpMatchesPerPairPerDay;
    }

    public static QuizBattleSettings Default { get; } = new();

    /// <summary>Thời gian trả lời mỗi câu (mặc định 20 giây).</summary>
    public TimeSpan QuestionDuration { get; }

    /// <summary>Nghỉ giữa kết quả một câu và câu kế (mặc định 4 giây).</summary>
    public TimeSpan ResultPause { get; }

    /// <summary>Đếm ngược từ lúc cả hai sẵn sàng tới câu đầu (mặc định 3 giây).</summary>
    public TimeSpan Countdown { get; }

    /// <summary>Chờ nối lại khi mất kết nối giữa trận; quá hạn ⇒ xử thua (mặc định 30 giây).</summary>
    public TimeSpan DisconnectGrace { get; }

    /// <summary>Số câu mỗi trận (mặc định 5).</summary>
    public int QuestionCount { get; }

    /// <summary>Số trận đang mở (chờ/đang chơi) tối đa của một người (mặc định 3).</summary>
    public int MaxOpenMatchesPerUser { get; }

    /// <summary>Phòng chờ / trận đang chơi quá thời gian này mà chưa kết thúc bị coi là hết hạn (mặc định 15 phút).</summary>
    public TimeSpan StaleAfter { get; }

    /// <summary>Số thao tác hub tối đa mỗi người trong <see cref="ActionWindow"/>.</summary>
    public int ActionsPerWindow { get; }

    public TimeSpan ActionWindow { get; }

    /// <summary>
    /// Số trận được cộng XP tối đa mỗi người mỗi ngày (giờ Việt Nam; mặc định 5, <c>Gamification:QuizBattle:MaxXpMatchesPerDay</c>).
    /// Trận vẫn được lưu và vào bảng xếp hạng, chỉ không cộng XP/huy hiệu khi vượt trần (chống cày XP bằng đánh liên tục).
    /// </summary>
    public int MaxXpMatchesPerDay { get; }

    /// <summary>
    /// Số trận được cộng XP tối đa giữa CÙNG một cặp đối thủ mỗi ngày (mặc định 2,
    /// <c>Gamification:QuizBattle:MaxXpMatchesPerPairPerDay</c>): chặn hai tài khoản tự đánh nhau để cày XP.
    /// </summary>
    public int MaxXpMatchesPerPairPerDay { get; }
}
