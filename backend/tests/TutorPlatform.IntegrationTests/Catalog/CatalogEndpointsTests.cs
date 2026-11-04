using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Catalog;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Seeding;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Catalog;

public class CatalogEndpointsTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Subjects_Anonymous_ReturnsActiveSubjectsSortedByName()
    {
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hidden = Subject.Create("Môn đã ẩn", "mon-da-an");
            hidden.Deactivate();
            db.AddRange(
                Subject.Create("Vật lý", "vat-ly"),
                Subject.Create("Hoá học", "hoa-hoc"),
                hidden
            );
            await db.SaveChangesAsync(Ct);
        }

        using var client = Factory.CreateClient();
        using var response = await client.GetAsync("/api/catalog/subjects", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var subjects = await response.Content.ReadFromJsonAsync<List<SubjectDto>>(Ct);
        subjects.ShouldNotBeNull().Select(s => s.Slug).ShouldBe(["hoa-hoc", "vat-ly"]);
        subjects.ShouldAllBe(s => s.Id != Guid.Empty);
    }

    [Fact]
    public async Task Subjects_ReturnsSeededCatalog()
    {
        await Factory.SeedReferenceDataAsync();
        using var client = Factory.CreateClient();

        var subjects = await client.GetFromJsonAsync<List<SubjectDto>>("/api/catalog/subjects", Ct);

        subjects.ShouldNotBeNull().Count.ShouldBe(SeedData.Subjects.Count);
        subjects
            .Select(s => s.Slug)
            .ShouldBe(SeedData.Subjects.Select(s => s.Slug), ignoreOrder: true);
    }

    [Fact]
    public async Task GradeLevels_Anonymous_ReturnsSortedBySortOrder()
    {
        await Factory.SeedReferenceDataAsync();
        using var client = Factory.CreateClient();

        using var response = await client.GetAsync("/api/catalog/grade-levels", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var levels = await response.Content.ReadFromJsonAsync<List<GradeLevelDto>>(Ct);
        levels
            .ShouldNotBeNull()
            .Select(g => g.Slug)
            .ShouldBe(SeedData.GradeLevels.OrderBy(g => g.SortOrder).Select(g => g.Slug));
        levels.Select(g => g.SortOrder).ShouldBeInOrder();
    }

    [Theory]
    [InlineData("/api/catalog/subjects")]
    [InlineData("/api/catalog/grade-levels")]
    public async Task Catalog_EmptyDatabase_ReturnsEmptyArray(string url)
    {
        using var client = Factory.CreateClient();

        using var response = await client.GetAsync(url, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("[]");
    }
}
