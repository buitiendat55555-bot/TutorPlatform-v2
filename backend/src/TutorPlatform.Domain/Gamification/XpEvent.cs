using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Gamification;

/// <summary>
/// Một lần cộng XP cho người dùng. Bất biến. Idempotent nhờ unique <c>(user_id, kind, ref_id)</c> khi <see cref="RefId"/>
/// khác <c>null</c>: cùng sự kiện nguồn chỉ được cộng một lần cho mỗi người.
/// </summary>
public sealed class XpEvent : Entity
{
    private XpEvent() { }

    private XpEvent(
        Guid userId,
        XpKind kind,
        int points,
        Guid? refId,
        decimal? score,
        DateTimeOffset createdAt
    )
    {
        UserId = userId;
        Kind = kind;
        Points = points;
        RefId = refId;
        Score = score;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }

    public XpKind Kind { get; private set; }

    public int Points { get; private set; }

    /// <summary>Id sự kiện nguồn (buổi học, đánh giá, bài tập) hoặc <c>null</c>.</summary>
    public Guid? RefId { get; private set; }

    /// <summary>Điểm bài tập (thang 10) của học viên cho <see cref="XpKind.AssignmentGraded"/>; còn lại <c>null</c>.</summary>
    public decimal? Score { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static XpEvent Create(
        Guid userId,
        XpKind kind,
        int points,
        Guid? refId,
        decimal? score,
        DateTimeOffset now
    )
    {
        DomainGuard.NotEmpty(userId, "xp.invalid_user", DomainMessages.XpInvalidUser);
        if (!Enum.IsDefined(kind) || points <= 0)
        {
            throw new DomainException("xp.invalid_event", DomainMessages.XpInvalidEvent);
        }

        return new XpEvent(userId, kind, points, refId, score, now.ToUniversalTime());
    }
}
