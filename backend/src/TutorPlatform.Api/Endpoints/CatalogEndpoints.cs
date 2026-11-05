using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Catalog;

namespace TutorPlatform.Api.Endpoints;

/// <summary><c>/api/catalog</c>: danh mục môn học, cấp học (công khai, cho bộ lọc và form).</summary>
public sealed class CatalogEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/catalog").WithTags("Catalog").AllowAnonymous();

        group
            .MapGet(
                "/subjects",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new ListSubjectsQuery(), ct)).ToHttpResult()
            )
            .WithName("ListSubjects")
            .WithSummary("Môn học đang hoạt động, sắp theo tên.")
            .Produces<IReadOnlyList<SubjectDto>>();

        group
            .MapGet(
                "/grade-levels",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new ListGradeLevelsQuery(), ct)).ToHttpResult()
            )
            .WithName("ListGradeLevels")
            .WithSummary("Cấp học theo thứ tự hiển thị.")
            .Produces<IReadOnlyList<GradeLevelDto>>();
    }
}
