using Mediator;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Catalog;

/// <summary>Danh mục cấp học theo thứ tự hiển thị (<c>SortOrder</c>, rồi tên).</summary>
public sealed record ListGradeLevelsQuery : IQuery<Result<IReadOnlyList<GradeLevelDto>>>;

public sealed record GradeLevelDto(Guid Id, string Name, string Slug, int SortOrder);

public sealed class ListGradeLevelsQueryHandler(IAppDbContext db, IQueryExecutor executor)
    : IQueryHandler<ListGradeLevelsQuery, Result<IReadOnlyList<GradeLevelDto>>>
{
    public async ValueTask<Result<IReadOnlyList<GradeLevelDto>>> Handle(
        ListGradeLevelsQuery query,
        CancellationToken cancellationToken
    )
    {
        var gradeLevels = await executor.ToListAsync(
            db.GradeLevels.OrderBy(g => g.SortOrder)
                .ThenBy(g => g.Name)
                .Select(g => new GradeLevelDto(g.Id, g.Name, g.Slug, g.SortOrder)),
            cancellationToken
        );
        return gradeLevels;
    }
}
