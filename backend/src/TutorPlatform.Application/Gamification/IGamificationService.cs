using TutorPlatform.Domain.Gamification;

namespace TutorPlatform.Application.Gamification;

/// <summary>Ngữ cảnh của một lần cộng XP.</summary>
/// <param name="IsTutor">Người nhận là gia sư (quyết định điểm của chấm bài và tập huy hiệu được xét).</param>
/// <param name="Score">Điểm bài tập thang 10 (chỉ <see cref="XpKind.AssignmentGraded"/> của học viên).</param>
/// <param name="Notify">Gửi thông báo khi nhận huy hiệu mới (seed demo tắt).</param>
public sealed record XpContext(bool IsTutor = false, decimal? Score = null, bool Notify = true);

/// <summary>
/// Cộng XP và xét huy hiệu. Idempotent: cùng <c>(userId, kind, refId)</c> chỉ cộng một lần, lần sau bị bỏ qua không lỗi
/// (kể cả hai request song song). Gọi TRONG giao dịch của use case gọi nó: bản ghi XP/huy hiệu ghi cùng giao dịch (rollback
/// là mất), còn thông báo huy hiệu chỉ được thêm vào DbContext nên use case phải <c>SaveChangesAsync</c> sau đó.
/// </summary>
public interface IGamificationService
{
    /// <summary>Trả <c>true</c> khi vừa cộng điểm mới, <c>false</c> khi sự kiện đã được cộng trước đó.</summary>
    Task<bool> AwardAsync(
        Guid userId,
        XpKind kind,
        Guid? refId,
        CancellationToken cancellationToken = default
    );

    Task<bool> AwardAsync(
        Guid userId,
        XpKind kind,
        Guid? refId,
        XpContext context,
        CancellationToken cancellationToken = default
    );
}

/// <summary>
/// Ghi XP/huy hiệu không ném lỗi khi trùng: <c>INSERT ... ON CONFLICT DO NOTHING</c> nên không làm hỏng giao dịch của use
/// case (vi phạm unique làm PostgreSQL huỷ cả giao dịch). Trả <c>true</c> khi chèn được.
/// </summary>
public interface IGamificationStore
{
    Task<bool> TryAddXpAsync(XpEvent xpEvent, CancellationToken cancellationToken = default);

    Task<bool> TryAddBadgeAsync(UserBadge badge, CancellationToken cancellationToken = default);
}
