using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Blog;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Domain.Blog;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Seeding;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Blog;

public class BlogSeedingTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static SeedOptions Options =>
        new()
        {
            Demo = true,
            AdminPassword = "Admin-Demo-12345",
            DemoPassword = "Demo-12345-xyz",
        };

    private async Task RunDemoAsync(SeedOptions options)
    {
        await using var scope = Factory.CreateScope();
        var seeder = ActivatorUtilities.CreateInstance<DemoSeeder>(
            scope.ServiceProvider,
            Microsoft.Extensions.Options.Options.Create(options)
        );
        await seeder.SeedAsync(Ct);
    }

    [Fact]
    public async Task Demo_SeedsThreePosts_TwoPublishedOneDraft_Idempotent_AndVisibleViaApi()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(Options);
        await RunDemoAsync(Options);

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var posts = await db.BlogPosts.ToListAsync(Ct);
            posts.Count.ShouldBe(3);
            posts.Count(p => p.Status == BlogPostStatus.Published).ShouldBe(2);
            posts.Count(p => p.Status == BlogPostStatus.Draft).ShouldBe(1);
            posts.Select(p => p.Slug).Distinct().Count().ShouldBe(3);
            posts.ShouldAllBe(p => p.Tags.Length >= 1 && p.Tags.Length <= BlogPost.MaxTags);
        }

        using var client = Factory.CreateClient();
        var page = (
            await client.GetFromJsonAsync<PagedResult<BlogPostSummaryDto>>(
                "/api/blog",
                JsonSerializerOptions.Web,
                Ct
            )
        )!;
        page.TotalCount.ShouldBe(2);
        page.Items.ShouldAllBe(i => i.AuthorName.Length > 0);
        using var draft = await client.GetAsync("/api/blog/dung-tro-giang-ai-chay-cuc-bo", Ct);
        draft.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Demo_DoesNotOverwriteAdminEdits()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(Options);
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var post = await db.BlogPosts.SingleAsync(
                p => p.Slug == "cach-chon-gia-su-phu-hop",
                Ct
            );
            post.SetContent(
                post.Slug,
                "Tiêu đề do admin sửa",
                post.Summary,
                post.BodyMarkdown,
                null,
                post.Tags
            );
            await db.SaveChangesAsync(Ct);
        }

        await RunDemoAsync(Options);

        await using var check = Factory.CreateScope();
        var db2 = check.ServiceProvider.GetRequiredService<AppDbContext>();
        (
            await db2.BlogPosts.SingleAsync(p => p.Slug == "cach-chon-gia-su-phu-hop", Ct)
        ).Title.ShouldBe("Tiêu đề do admin sửa");
    }
}
