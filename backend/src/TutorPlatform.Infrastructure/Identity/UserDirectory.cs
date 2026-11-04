using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Cài <see cref="IUserDirectory"/> trên bảng <c>users</c> (Identity) của cùng <see cref="AppDbContext"/>: truy vấn
/// ghép được với hồ sơ/lịch đặt trong một câu SQL.
/// </summary>
public sealed class UserDirectory(AppDbContext db) : IUserDirectory
{
    /// <summary>
    /// Mốc nhận diện khoá của admin (<see cref="IdentityService.AdminLockoutEnd"/>, cùng quy tắc theo năm như
    /// <see cref="IdentityService.IsAdminLock"/>); so "≥" để không phụ thuộc độ chính xác khi đọc lại từ CSDL.
    /// </summary>
    private static readonly DateTimeOffset AdminLockThreshold = new(
        IdentityService.AdminLockoutEnd.Year,
        1,
        1,
        0,
        0,
        0,
        TimeSpan.Zero
    );

    public IQueryable<DirectoryUser> Users =>
        db
            .Users.AsNoTracking()
            .Select(u => new DirectoryUser
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                IsDisabled =
                    u.LockoutEnabled && u.LockoutEnd != null && u.LockoutEnd >= AdminLockThreshold,
            });

    public async Task<IReadOnlyDictionary<Guid, DirectoryUser>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, DirectoryUser>();
        }

        var distinct = ids.Distinct().ToList();
        return await Users
            .Where(u => distinct.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);
    }
}
