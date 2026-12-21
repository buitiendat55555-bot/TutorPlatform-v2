namespace TutorPlatform.Domain.Gamification;

/// <summary>Số liệu thật (đếm từ <see cref="XpEvent"/>) dùng xét huy hiệu của một người dùng.</summary>
public sealed record XpStats(
    int SessionsCompleted,
    int ReviewsGiven,
    int AssignmentsSubmitted,
    decimal? BestScore,
    int BattlesWon = 0
);

/// <summary>Cấp độ tính từ tổng XP.</summary>
/// <param name="Level">1, 2, 3...</param>
/// <param name="XpIntoLevel">XP đã tích luỹ trong cấp hiện tại.</param>
/// <param name="XpForNextLevel">Độ rộng của cấp hiện tại: cần đủ chừng này XP trong cấp để lên cấp kế.</param>
public sealed record LevelInfo(int Level, long XpIntoLevel, long XpForNextLevel);

/// <summary>Quy tắc cố định của gamification: bảng điểm, cấp độ, điều kiện huy hiệu.</summary>
public static class GamificationRules
{
    public const int SessionCompletedPoints = 50;
    public const int ReviewGivenPoints = 10;
    public const int AssignmentSubmittedPoints = 20;
    public const int AssignmentGradedStudentPoints = 15;
    public const int AssignmentGradedStudentGoodPoints = 30;
    public const int AssignmentGradedTutorPoints = 10;
    public const int QuizBattlePlayedPoints = 10;
    public const int QuizBattleWonPoints = 25;

    /// <summary>Điểm bài tập (thang 10) từ mức này trở lên được thưởng <see cref="AssignmentGradedStudentGoodPoints"/>.</summary>
    public const decimal GoodScoreThreshold = 8m;

    /// <summary>Khối XP của mỗi cấp: cấp = floor(sqrt(tổng XP / 100)) + 1.</summary>
    public const int LevelUnit = 100;

    public static int Points(XpKind kind, bool isTutor, decimal? score) =>
        kind switch
        {
            XpKind.SessionCompleted => SessionCompletedPoints,
            XpKind.ReviewGiven => ReviewGivenPoints,
            XpKind.AssignmentSubmitted => AssignmentSubmittedPoints,
            XpKind.AssignmentGraded when isTutor => AssignmentGradedTutorPoints,
            XpKind.AssignmentGraded => score >= GoodScoreThreshold
                ? AssignmentGradedStudentGoodPoints
                : AssignmentGradedStudentPoints,
            XpKind.QuizBattlePlayed => QuizBattlePlayedPoints,
            XpKind.QuizBattleWon => QuizBattleWonPoints,
            XpKind.FocusCompleted => Focus.FocusRules.CompletedPoints,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

    public static LevelInfo Level(long totalXp)
    {
        var xp = Math.Max(0, totalXp);
        var level = (long)Math.Floor(Math.Sqrt(xp / LevelUnit)) + 1;
        // Chống sai số dấu phẩy động ở biên.
        while (level > 1 && (level - 1) * (level - 1) * LevelUnit > xp)
        {
            level--;
        }

        while (level * level * LevelUnit <= xp)
        {
            level++;
        }

        var start = (level - 1) * (level - 1) * LevelUnit;
        var end = level * level * LevelUnit;
        return new LevelInfo((int)level, xp - start, end - start);
    }

    public static bool IsEarned(string code, XpStats stats)
    {
        ArgumentNullException.ThrowIfNull(stats);
        return code switch
        {
            BadgeCatalog.FirstSession => stats.SessionsCompleted >= 1,
            BadgeCatalog.FiveSessions => stats.SessionsCompleted >= 5,
            BadgeCatalog.FirstReview => stats.ReviewsGiven >= 1,
            BadgeCatalog.FirstSubmission => stats.AssignmentsSubmitted >= 1,
            BadgeCatalog.HighScorer => stats.BestScore >= BadgeCatalog.HighScoreThreshold,
            BadgeCatalog.FirstBattleWin => stats.BattlesWon >= 1,
            BadgeCatalog.TutorFirstSession => stats.SessionsCompleted >= 1,
            BadgeCatalog.TutorTenSessions => stats.SessionsCompleted >= 10,
            _ => false,
        };
    }
}
