using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Tutors.Search;

namespace TutorPlatform.Application.Tutors.Common;

/// <summary>Dựng <see cref="TutorSummaryDto"/> cho một danh sách hồ sơ (3 truy vấn cho cả danh sách, không N+1).</summary>
internal static class TutorSummaryLoader
{
    public static async Task<Dictionary<Guid, TutorSummaryDto>> LoadAsync(
        IAppDbContext db,
        IUserDirectory users,
        IQueryExecutor executor,
        IReadOnlyCollection<Guid> profileIds,
        CancellationToken cancellationToken
    )
    {
        if (profileIds.Count == 0)
        {
            return [];
        }

        var ids = profileIds.ToList();
        var rows = await executor.ToListAsync(
            from p in db.TutorProfiles
            where ids.Contains(p.Id)
            join u in users.Users on p.UserId equals u.Id
            select new
            {
                p.Id,
                u.FullName,
                p.Bio,
                p.HourlyRate,
                p.TeachingMode,
                p.Area,
                p.YearsOfExperience,
                p.RatingAverage,
                p.ReviewCount,
            },
            cancellationToken
        );
        var subjects = await TutorSubjectLookup.LoadAsync(db, executor, ids, cancellationToken);
        return rows.ToDictionary(
            r => r.Id,
            r => new TutorSummaryDto(
                r.Id,
                r.FullName,
                TutorBio.Summarize(r.Bio),
                r.HourlyRate,
                r.TeachingMode,
                r.Area,
                r.YearsOfExperience,
                r.RatingAverage,
                r.ReviewCount,
                subjects.GetValueOrDefault(r.Id) ?? []
            )
        );
    }
}
