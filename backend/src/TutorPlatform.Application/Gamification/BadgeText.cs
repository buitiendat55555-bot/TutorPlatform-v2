using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Gamification;

namespace TutorPlatform.Application.Gamification;

/// <summary>Tên và mô tả tiếng Việt của huy hiệu (từ resx) theo mã trong <see cref="BadgeCatalog"/>.</summary>
public static class BadgeText
{
    public static string Name(string code) =>
        code switch
        {
            BadgeCatalog.FirstSession => Messages.BadgeFirstSessionName,
            BadgeCatalog.FiveSessions => Messages.BadgeFiveSessionsName,
            BadgeCatalog.FirstReview => Messages.BadgeFirstReviewName,
            BadgeCatalog.FirstSubmission => Messages.BadgeFirstSubmissionName,
            BadgeCatalog.HighScorer => Messages.BadgeHighScorerName,
            BadgeCatalog.FirstBattleWin => Messages.BadgeFirstBattleWinName,
            BadgeCatalog.TutorFirstSession => Messages.BadgeTutorFirstSessionName,
            BadgeCatalog.TutorTenSessions => Messages.BadgeTutorTenSessionsName,
            _ => code,
        };

    public static string Description(string code) =>
        code switch
        {
            BadgeCatalog.FirstSession => Messages.BadgeFirstSessionDescription,
            BadgeCatalog.FiveSessions => Messages.BadgeFiveSessionsDescription,
            BadgeCatalog.FirstReview => Messages.BadgeFirstReviewDescription,
            BadgeCatalog.FirstSubmission => Messages.BadgeFirstSubmissionDescription,
            BadgeCatalog.HighScorer => Messages.BadgeHighScorerDescription,
            BadgeCatalog.FirstBattleWin => Messages.BadgeFirstBattleWinDescription,
            BadgeCatalog.TutorFirstSession => Messages.BadgeTutorFirstSessionDescription,
            BadgeCatalog.TutorTenSessions => Messages.BadgeTutorTenSessionsDescription,
            _ => string.Empty,
        };
}
