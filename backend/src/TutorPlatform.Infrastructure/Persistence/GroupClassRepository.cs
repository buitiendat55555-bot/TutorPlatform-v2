using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.GroupClasses;
using TutorPlatform.Domain.GroupClasses;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>Nạp trọn aggregate <see cref="GroupClass"/> kèm chỗ (theo dõi thay đổi, có concurrency token xmin).</summary>
public sealed class GroupClassRepository(AppDbContext db) : IGroupClassRepository
{
    public Task<GroupClass?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db
            .GroupClasses.Include(g => g.Enrollments)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public void Add(GroupClass groupClass) => db.GroupClasses.Add(groupClass);
}
