using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.QuizBattle;

/// <summary>
/// Đáp án một người cho một câu của trận (lưu khi trận kết thúc, để đối soát/chống gian lận): chọn gì, đúng hay sai,
/// được bao nhiêu điểm, mất bao lâu. <see cref="Choice"/> là <c>null</c> khi hết giờ mà không trả lời.
/// </summary>
public sealed class QuizBattleAnswer : AuditableEntity
{
    private QuizBattleAnswer() { }

    public Guid MatchId { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>Thứ tự câu trong trận, từ 0.</summary>
    public int QuestionIndex { get; private set; }

    public Guid QuestionId { get; private set; }

    public int? Choice { get; private set; }

    public bool IsCorrect { get; private set; }

    public int Points { get; private set; }

    /// <summary>Số mili-giây từ lúc câu hỏi phát tới lúc server nhận đáp án; <c>null</c> khi không trả lời.</summary>
    public int? ElapsedMs { get; private set; }

    public static QuizBattleAnswer Create(
        Guid matchId,
        Guid userId,
        int questionIndex,
        Guid questionId,
        int? choice,
        bool isCorrect,
        int points,
        int? elapsedMs,
        DateTimeOffset now
    )
    {
        if (
            matchId == Guid.Empty
            || userId == Guid.Empty
            || questionId == Guid.Empty
            || questionIndex < 0
            || (choice is { } c && (c < 0 || c >= QuizBattleScoring.OptionCount))
            || points < 0
            || (isCorrect && choice is null)
        )
        {
            throw new DomainException(
                "quiz_battle.invalid_result",
                DomainMessages.QuizBattleInvalidResult
            );
        }

        return new QuizBattleAnswer
        {
            MatchId = matchId,
            UserId = userId,
            QuestionIndex = questionIndex,
            QuestionId = questionId,
            Choice = choice,
            IsCorrect = isCorrect,
            Points = points,
            ElapsedMs = elapsedMs,
            CreatedAt = now.ToUniversalTime(),
        };
    }
}
