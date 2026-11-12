using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Ai;

/// <summary>Một lần làm quiz: đáp án người dùng chọn (JSON mảng chỉ số, -1 = bỏ trống) và điểm do server chấm.</summary>
public sealed class QuizAttempt : Entity
{
    private QuizAttempt() { }

    private QuizAttempt(
        Guid studyItemId,
        Guid userId,
        string answers,
        int score,
        int total,
        DateTimeOffset now
    )
    {
        StudyItemId = studyItemId;
        UserId = userId;
        Answers = answers;
        Score = score;
        Total = total;
        CreatedAt = now.ToUniversalTime();
    }

    public Guid StudyItemId { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>JSON mảng số nguyên (cột <c>jsonb</c>).</summary>
    public string Answers { get; private set; } = "[]";

    public int Score { get; private set; }

    public int Total { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static QuizAttempt Create(
        Guid studyItemId,
        Guid userId,
        string answers,
        int score,
        int total,
        DateTimeOffset now
    )
    {
        DomainGuard.NotEmpty(studyItemId, "ai.invalid_argument", DomainMessages.AiInvalidArgument);
        DomainGuard.NotEmpty(userId, "ai.invalid_argument", DomainMessages.AiInvalidArgument);
        if (total <= 0 || score < 0 || score > total || string.IsNullOrWhiteSpace(answers))
        {
            throw new DomainException("ai.invalid_argument", DomainMessages.AiInvalidArgument);
        }

        return new QuizAttempt(studyItemId, userId, answers, score, total, now);
    }
}
