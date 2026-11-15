using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Domain.Gamification;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// Ghi XP/huy hiệu bằng <c>INSERT ... ON CONFLICT DO NOTHING</c> trên kết nối/giao dịch hiện tại của DbContext. Không dùng
/// <c>SaveChanges</c> + bắt vi phạm unique vì lỗi 23505 làm PostgreSQL huỷ cả giao dịch của use case gọi; cách này an
/// toàn khi hai request song song cùng cộng một sự kiện (bên đến sau chờ bên kia commit rồi bỏ qua). Giao dịch rollback
/// thì bản ghi cũng mất. Cột/tên bảng khớp <c>GamificationConfigurations</c>.
/// </summary>
public sealed class GamificationStore(AppDbContext db) : IGamificationStore
{
    public async Task<bool> TryAddXpAsync(
        XpEvent xpEvent,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(xpEvent);
        var kind = xpEvent.Kind.ToString();
        var rows = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO xp_events (id, user_id, kind, points, ref_id, score, created_at)
            VALUES ({xpEvent.Id}, {xpEvent.UserId}, {kind}, {xpEvent.Points}, {xpEvent.RefId}, {xpEvent.Score}, {xpEvent.CreatedAt})
            ON CONFLICT DO NOTHING
            """,
            cancellationToken
        );
        return rows == 1;
    }

    public async Task<bool> TryAddBadgeAsync(
        UserBadge badge,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(badge);
        var rows = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO user_badges (id, user_id, code, awarded_at)
            VALUES ({badge.Id}, {badge.UserId}, {badge.Code}, {badge.AwardedAt})
            ON CONFLICT DO NOTHING
            """,
            cancellationToken
        );
        return rows == 1;
    }
}
