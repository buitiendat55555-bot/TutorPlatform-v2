using NSubstitute;
using TutorPlatform.Application.Catalog;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.UnitTests.Application.Catalog;

public class CatalogQueryTests
{
    private readonly IAppDbContext _db = Substitute.For<IAppDbContext>();
    private readonly EfQueryExecutor _executor = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListSubjects_ReturnsOnlyActive_SortedByName()
    {
        var hidden = Subject.Create("Âm nhạc", "am-nhac");
        hidden.Deactivate();
        var math = Subject.Create("Toán", "toan");
        var chemistry = Subject.Create("Hoá học", "hoa-hoc");
        _db.Subjects.Returns(new[] { math, hidden, chemistry }.AsQueryable());

        var result = await new ListSubjectsQueryHandler(_db, _executor).Handle(
            new ListSubjectsQuery(),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe([
            new SubjectDto(chemistry.Id, "Hoá học", "hoa-hoc"),
            new SubjectDto(math.Id, "Toán", "toan"),
        ]);
    }

    [Fact]
    public async Task ListGradeLevels_SortedBySortOrderThenName()
    {
        var high = GradeLevel.Create("THPT", "thpt", 3);
        var primary = GradeLevel.Create("Tiểu học", "tieu-hoc", 1);
        var exam = GradeLevel.Create("Luyện thi", "luyen-thi", 3);
        _db.GradeLevels.Returns(new[] { high, primary, exam }.AsQueryable());

        var result = await new ListGradeLevelsQueryHandler(_db, _executor).Handle(
            new ListGradeLevelsQuery(),
            Ct
        );

        result.Value.Select(g => g.Slug).ShouldBe(["tieu-hoc", "luyen-thi", "thpt"]);
        result.Value[0].SortOrder.ShouldBe(1);
    }
}
