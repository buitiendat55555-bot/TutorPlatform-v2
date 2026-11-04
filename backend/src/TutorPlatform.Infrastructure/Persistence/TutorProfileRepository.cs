using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// Nạp trọn aggregate <see cref="TutorProfile"/> (theo dõi thay đổi). Tách truy vấn (split query) để ba tập con
/// (môn ≤ 20, bằng cấp ≤ 10, khung rảnh ≤ 50) không nhân chéo số dòng.
/// </summary>
public sealed class TutorProfileRepository(AppDbContext db) : ITutorProfileRepository
{
    public Task<TutorProfile?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    ) => Aggregate().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public Task<TutorProfile?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) => Aggregate().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    private IQueryable<TutorProfile> Aggregate() =>
        db
            .TutorProfiles.Include(p => p.Subjects)
            .Include(p => p.Certificates)
            .Include(p => p.Availability)
            .AsSplitQuery();
}
