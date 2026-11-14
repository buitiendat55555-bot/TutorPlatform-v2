using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>Cài <see cref="IUserAvatars"/> trên cột <c>avatar_key</c> của bảng <c>users</c>.</summary>
public sealed class UserAvatars(AppDbContext db) : IUserAvatars
{
    public Task<string?> GetKeyAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db
            .Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.AvatarKey)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> SetKeyAsync(
        Guid userId,
        string? key,
        CancellationToken cancellationToken = default
    )
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return false;
        }

        user.AvatarKey = key;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
