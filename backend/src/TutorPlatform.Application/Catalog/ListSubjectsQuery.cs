using Mediator;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Catalog;

/// <summary>Danh mục môn học đang hoạt động (cho bộ lọc, hồ sơ gia sư, đặt lịch), sắp theo tên.</summary>
public sealed record ListSubjectsQuery : IQuery<Result<IReadOnlyList<SubjectDto>>>;

public sealed record SubjectDto(Guid Id, string Name, string Slug);

public sealed class ListSubjectsQueryHandler(IAppDbContext db, IQueryExecutor executor)
    : IQueryHandler<ListSubjectsQuery, Result<IReadOnlyList<SubjectDto>>>
{
    public async ValueTask<Result<IReadOnlyList<SubjectDto>>> Handle(
        ListSubjectsQuery query,
        CancellationToken cancellationToken
    )
    {
        var subjects = await executor.ToListAsync(
            db.Subjects.Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ThenBy(s => s.Slug)
                .Select(s => new SubjectDto(s.Id, s.Name, s.Slug)),
            cancellationToken
        );
        return subjects;
    }
}
