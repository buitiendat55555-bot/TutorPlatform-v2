using Microsoft.Extensions.Configuration;
using TutorPlatform.Application.QuizBattle;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>Dựng <see cref="QuizBattleSettings"/> từ mục <c>QuizBattle:*</c> (giá trị sai ⇒ lỗi cấu hình khi khởi động).</summary>
internal static class QuizBattleSettingsFactory
{
    public const string Section = "QuizBattle";

    public static QuizBattleSettings Create(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var section = configuration.GetSection(Section);
        try
        {
            return new QuizBattleSettings(
                section.GetValue("QuestionSeconds", QuizBattleSettings.DefaultQuestionSeconds),
                section.GetValue(
                    "ResultPauseSeconds",
                    QuizBattleSettings.DefaultResultPauseSeconds
                ),
                section.GetValue("CountdownSeconds", QuizBattleSettings.DefaultCountdownSeconds),
                section.GetValue(
                    "DisconnectGraceSeconds",
                    QuizBattleSettings.DefaultDisconnectGraceSeconds
                ),
                section.GetValue(
                    "QuestionCount",
                    TutorPlatform.Domain.QuizBattle.QuizBattleScoring.DefaultQuestionCount
                ),
                section.GetValue(
                    "MaxOpenMatchesPerUser",
                    QuizBattleSettings.DefaultMaxOpenMatchesPerUser
                ),
                section.GetValue("StaleMinutes", QuizBattleSettings.DefaultStaleMinutes),
                section.GetValue("ActionsPerWindow", QuizBattleSettings.DefaultActionsPerWindow),
                section.GetValue(
                    "ActionWindowSeconds",
                    QuizBattleSettings.DefaultActionWindowSeconds
                )
            );
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(
                "Cấu hình QuizBattle:* không hợp lệ (QuestionSeconds 5–120, ResultPauseSeconds/CountdownSeconds 0–30, "
                    + "DisconnectGraceSeconds 1–300, QuestionCount 1–20, MaxOpenMatchesPerUser ≥ 1, StaleMinutes ≥ 2, "
                    + "ActionsPerWindow/ActionWindowSeconds ≥ 1): "
                    + ex.Message,
                ex
            );
        }
    }
}
