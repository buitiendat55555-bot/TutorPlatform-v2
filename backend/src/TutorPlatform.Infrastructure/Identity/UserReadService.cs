using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Admin.Users.Abstractions;
using TutorPlatform.Application.Admin.Users.ListUsers;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Cài <see cref="IUserReadService"/> bằng EF trên các bảng Identity: một truy vấn đếm + một truy vấn trang (vai trò
/// lấy bằng subquery tương quan trong cùng câu SQL, không N+1).
/// </summary>
public sealed class UserReadService(AppDbContext db, IQueryExecutor executor, TimeProvider time)
    : IUserReadService
{
    private const string LikeEscape = "\\";

    public Task<PagedResult<UserSummaryDto>> ListAsync(
        UserListCriteria criteria,
        PageRequest page,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var now = time.GetUtcNow();
        var users = db.Users.AsNoTracking();

        if (criteria.Search is { Length: > 0 } search)
        {
            // ILIKE: không phân biệt hoa thường (kể cả chữ có dấu); ký tự đại diện của người dùng hiểu theo nghĩa đen.
            var pattern = $"%{EscapeLike(search)}%";
            users = users.Where(u =>
                EF.Functions.ILike(u.Email!, pattern, LikeEscape)
                || EF.Functions.ILike(u.FullName, pattern, LikeEscape)
            );
        }

        if (criteria.Role is { } role)
        {
            var normalizedRole = role.ToUpperInvariant();
            users = users.Where(u =>
                db.UserRoles.Any(ur =>
                    ur.UserId == u.Id
                    && db.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == normalizedRole)
                )
            );
        }

        var query = users
            .OrderByDescending(u => u.CreatedAt)
            .ThenByDescending(u => u.Id)
            .Select(u => new UserSummaryDto(
                u.Id,
                u.Email ?? string.Empty,
                u.FullName,
                db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
                    .OrderBy(name => name)
                    .ToList(),
                u.EmailConfirmed,
                // Cùng điều kiện với UserManager.IsLockedOutAsync.
                u.LockoutEnabled
                    && u.LockoutEnd != null
                    && u.LockoutEnd > now,
                u.CreatedAt
            ));

        return query.ToPagedResultAsync(page, executor, cancellationToken);
    }

    private static string EscapeLike(string value) =>
        value
            .Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
