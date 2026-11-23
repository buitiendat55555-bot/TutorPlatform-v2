namespace TutorPlatform.Domain.Gamification;

/// <summary>Đối tượng của huy hiệu: học viên hoặc gia sư.</summary>
public enum BadgeAudience
{
    Student = 0,
    Tutor = 1,
}

/// <summary>Định nghĩa một huy hiệu (tên/mô tả hiển thị lấy từ resx ở lớp Application theo <see cref="Code"/>).</summary>
public sealed record BadgeDefinition(string Code, BadgeAudience Audience);

/// <summary>Danh mục huy hiệu cố định. Điều kiện đạt tính từ <see cref="XpEvent"/> thật (<see cref="GamificationRules.IsEarned"/>).</summary>
public static class BadgeCatalog
{
    public const string FirstSession = "first_session";
    public const string FiveSessions = "five_sessions";
    public const string FirstReview = "first_review";
    public const string FirstSubmission = "first_submission";
    public const string HighScorer = "high_scorer";
    public const string FirstBattleWin = "first_battle_win";
    public const string TutorFirstSession = "tutor_first_session";
    public const string TutorTenSessions = "tutor_ten_sessions";

    /// <summary>Điểm bài tập tối thiểu (thang 10) để nhận <see cref="HighScorer"/>.</summary>
    public const decimal HighScoreThreshold = 9m;

    public static IReadOnlyList<BadgeDefinition> All { get; } =
    [
        new(FirstSession, BadgeAudience.Student),
        new(FiveSessions, BadgeAudience.Student),
        new(FirstReview, BadgeAudience.Student),
        new(FirstSubmission, BadgeAudience.Student),
        new(HighScorer, BadgeAudience.Student),
        new(FirstBattleWin, BadgeAudience.Student),
        new(TutorFirstSession, BadgeAudience.Tutor),
        new(TutorTenSessions, BadgeAudience.Tutor),
    ];

    public static bool IsKnown(string? code) => All.Any(b => b.Code == code);

    public static BadgeDefinition? Find(string? code) => All.FirstOrDefault(b => b.Code == code);
}
