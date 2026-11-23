using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Gamification;

public sealed record BadgeDto(
    string Code,
    string Name,
    string Description,
    bool Earned,
    DateTimeOffset? AwardedAt
);

public sealed record RecentXpDto(XpKind Kind, int Points, DateTimeOffset CreatedAt);

/// <summary>Tiến độ gamification của chính người dùng đang đăng nhập.</summary>
public sealed record GamificationSummaryDto(
    long TotalXp,
    int Level,
    long XpIntoLevel,
    long XpForNextLevel,
    IReadOnlyList<BadgeDto> Badges,
    IReadOnlyList<RecentXpDto> Recent
);

/// <summary>
/// <c>GET /api/gamification/me</c>: chỉ dữ liệu của chính người gọi. Danh sách huy hiệu gồm cả chưa đạt, theo vai trò
/// (gia sư thấy huy hiệu gia sư, còn lại thấy huy hiệu học viên); huy hiệu đã đạt luôn hiện dù khác vai trò hiện tại.
/// </summary>
public sealed record GetMyGamificationQuery : IQuery<Result<GamificationSummaryDto>>;

public sealed class GetMyGamificationQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<GetMyGamificationQuery, Result<GamificationSummaryDto>>
{
    public const int RecentCount = 10;

    public async ValueTask<Result<GamificationSummaryDto>> Handle(
        GetMyGamificationQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var total = await executor.SumAsync(
            db.XpEvents.Where(e => e.UserId == userId).Select(e => (long)e.Points),
            cancellationToken
        );
        var earned = await executor.ToListAsync(
            db.UserBadges.Where(b => b.UserId == userId).Select(b => new { b.Code, b.AwardedAt }),
            cancellationToken
        );
        var recent = await executor.ToListAsync(
            db.XpEvents.Where(e => e.UserId == userId)
                .OrderByDescending(e => e.CreatedAt)
                .ThenByDescending(e => e.Id)
                .Take(RecentCount)
                .Select(e => new RecentXpDto(e.Kind, e.Points, e.CreatedAt)),
            cancellationToken
        );

        var audience = currentUser.IsInRole(Roles.Tutor)
            ? BadgeAudience.Tutor
            : BadgeAudience.Student;
        var earnedAt = earned.ToDictionary(b => b.Code, b => b.AwardedAt);
        var badges = BadgeCatalog
            .All.Where(b => b.Audience == audience || earnedAt.ContainsKey(b.Code))
            .OrderBy(b => b.Audience != audience)
            .Select(b =>
            {
                var has = earnedAt.TryGetValue(b.Code, out var at);
                return new BadgeDto(
                    b.Code,
                    BadgeText.Name(b.Code),
                    BadgeText.Description(b.Code),
                    has,
                    has ? at : null
                );
            })
            .ToList();

        var level = GamificationRules.Level(total);
        return new GamificationSummaryDto(
            total,
            level.Level,
            level.XpIntoLevel,
            level.XpForNextLevel,
            badges,
            recent
        );
    }
}
