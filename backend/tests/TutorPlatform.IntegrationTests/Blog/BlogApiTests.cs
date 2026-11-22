using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Blog;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Domain.Blog;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Blog;

public class BlogApiTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string AdminUrl = "/api/admin/blog";
    private const string PublicUrl = "/api/blog";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api { get; } = new(factory, factory.CreateClient());

    private static object Body(
        string title = "Mẹo học online",
        string? slug = null,
        string[]? tags = null,
        bool? publish = null,
        string? cover = null,
        string body = "# Xin chào\n\nNội dung **markdown**."
    ) =>
        new
        {
            slug,
            title,
            summary = "Tóm tắt " + title,
            bodyMarkdown = body,
            coverImageUrl = cover,
            tags,
            publish,
        };

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? token,
        object? body = null
    )
    {
        using var request = new HttpRequestMessage(method, url);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Api.Client.SendAsync(request, Ct);
    }

    private async Task<AdminBlogPostDto> CreateAsync(string token, object body)
    {
        using var response = await SendAsync(HttpMethod.Post, AdminUrl, token, body);
        response.StatusCode.ShouldBe(
            HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync(Ct)
        );
        response.Headers.Location!.ToString().ShouldStartWith(AdminUrl + "/");
        return (await response.Content.ReadFromJsonAsync<AdminBlogPostDto>(Json, Ct))!;
    }

    private async Task<PagedResult<BlogPostSummaryDto>> ListPublicAsync(string query = "")
    {
        using var response = await SendAsync(HttpMethod.Get, PublicUrl + query, null);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (
            await response.Content.ReadFromJsonAsync<PagedResult<BlogPostSummaryDto>>(Json, Ct)
        )!;
    }

    // ---------- Quyền ----------

    [Fact]
    public async Task Admin_Anonymous_Returns401()
    {
        using var list = await SendAsync(HttpMethod.Get, AdminUrl, null);
        using var create = await SendAsync(HttpMethod.Post, AdminUrl, null, Body());

        list.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        create.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("Student")]
    [InlineData("Tutor")]
    public async Task Admin_NonAdmin_Returns403_OnEveryEndpoint(string role)
    {
        using var client = Factory.CreateAuthenticatedClient(role);
        var id = Guid.CreateVersion7();

        var responses = new[]
        {
            await client.GetAsync(AdminUrl, Ct),
            await client.GetAsync($"{AdminUrl}/{id}", Ct),
            await client.PostAsJsonAsync(AdminUrl, Body(), Ct),
            await client.PutAsJsonAsync($"{AdminUrl}/{id}", Body(), Ct),
            await client.PostAsync($"{AdminUrl}/{id}/publish", null, Ct),
            await client.PostAsync($"{AdminUrl}/{id}/unpublish", null, Ct),
            await client.DeleteAsync($"{AdminUrl}/{id}", Ct),
        };

        responses.ShouldAllBe(r => r.StatusCode == HttpStatusCode.Forbidden);
    }

    // ---------- Admin CRUD ----------

    [Fact]
    public async Task Create_DraftThenPublishUnpublishUpdateDelete_FullCycle()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        var created = await CreateAsync(token, Body(tags: ["Học Online", "mẹo"]));
        created.Status.ShouldBe(BlogPostStatus.Draft);
        created.PublishedAt.ShouldBeNull();
        created.Slug.ShouldBe("meo-hoc-online");
        created.Tags.ShouldBe(["học online", "mẹo"]);
        created.AuthorName.ShouldBe("Quản trị viên");

        using (var got = await SendAsync(HttpMethod.Get, $"{AdminUrl}/{created.Id}", token))
        {
            got.StatusCode.ShouldBe(HttpStatusCode.OK);
            (
                await got.Content.ReadFromJsonAsync<AdminBlogPostDto>(Json, Ct)
            )!.BodyMarkdown.ShouldBe("# Xin chào\n\nNội dung **markdown**.");
        }

        Factory.Time.Advance(TimeSpan.FromMinutes(5));
        using (
            var published = await SendAsync(
                HttpMethod.Post,
                $"{AdminUrl}/{created.Id}/publish",
                token
            )
        )
        {
            published.StatusCode.ShouldBe(HttpStatusCode.OK);
            var dto = (await published.Content.ReadFromJsonAsync<AdminBlogPostDto>(Json, Ct))!;
            dto.Status.ShouldBe(BlogPostStatus.Published);
            dto.PublishedAt.ShouldBe(Factory.Time.GetUtcNow());
        }

        using (
            var updated = await SendAsync(
                HttpMethod.Put,
                $"{AdminUrl}/{created.Id}",
                token,
                Body(title: "Tiêu đề mới", slug: "tieu-de-moi")
            )
        )
        {
            updated.StatusCode.ShouldBe(HttpStatusCode.OK);
            var dto = (await updated.Content.ReadFromJsonAsync<AdminBlogPostDto>(Json, Ct))!;
            dto.Slug.ShouldBe("tieu-de-moi");
            dto.Title.ShouldBe("Tiêu đề mới");
            dto.Status.ShouldBe(BlogPostStatus.Published);
            dto.UpdatedAt.ShouldNotBeNull();
        }

        using (
            var unpublished = await SendAsync(
                HttpMethod.Post,
                $"{AdminUrl}/{created.Id}/unpublish",
                token
            )
        )
        {
            unpublished.StatusCode.ShouldBe(HttpStatusCode.OK);
            var dto = (await unpublished.Content.ReadFromJsonAsync<AdminBlogPostDto>(Json, Ct))!;
            dto.Status.ShouldBe(BlogPostStatus.Draft);
            dto.PublishedAt.ShouldBeNull();
        }

        using (var deleted = await SendAsync(HttpMethod.Delete, $"{AdminUrl}/{created.Id}", token))
        {
            deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var gone = await SendAsync(HttpMethod.Get, $"{AdminUrl}/{created.Id}", token);
        gone.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await AuthApi.ReadProblemCodeAsync(gone)).ShouldBe("blog.not_found");
    }

    [Fact]
    public async Task Create_WithPublishTrue_IsPublishedImmediately()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        var created = await CreateAsync(token, Body(publish: true));

        created.Status.ShouldBe(BlogPostStatus.Published);
        created.PublishedAt.ShouldBe(Factory.Time.GetUtcNow());
        (await ListPublicAsync()).Items.Select(i => i.Slug).ShouldBe([created.Slug]);
    }

    [Fact]
    public async Task Create_AutoSlug_DeduplicatesWithSuffix()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        var first = await CreateAsync(token, Body(title: "Mẹo học tập"));
        var second = await CreateAsync(token, Body(title: "Mẹo học tập"));
        var third = await CreateAsync(token, Body(title: "Mẹo học tập"));

        first.Slug.ShouldBe("meo-hoc-tap");
        second.Slug.ShouldBe("meo-hoc-tap-2");
        third.Slug.ShouldBe("meo-hoc-tap-3");
    }

    [Fact]
    public async Task Create_ExplicitSlugTaken_Returns409()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        await CreateAsync(token, Body(slug: "bai-viet"));

        using var response = await SendAsync(
            HttpMethod.Post,
            AdminUrl,
            token,
            Body(slug: "Bai-Viet")
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("blog.slug_taken");
    }

    [Fact]
    public async Task Update_ToSlugOfAnotherPost_Returns409_ButKeepingOwnSlugIsFine()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var a = await CreateAsync(token, Body(slug: "bai-a"));
        var b = await CreateAsync(token, Body(slug: "bai-b"));

        using var clash = await SendAsync(
            HttpMethod.Put,
            $"{AdminUrl}/{b.Id}",
            token,
            Body(slug: "bai-a")
        );
        using var own = await SendAsync(
            HttpMethod.Put,
            $"{AdminUrl}/{a.Id}",
            token,
            Body(slug: "bai-a", title: "Đổi tiêu đề")
        );
        using var keep = await SendAsync(
            HttpMethod.Put,
            $"{AdminUrl}/{b.Id}",
            token,
            Body(slug: null)
        );

        clash.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await AuthApi.ReadProblemCodeAsync(clash)).ShouldBe("blog.slug_taken");
        own.StatusCode.ShouldBe(HttpStatusCode.OK);
        keep.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await keep.Content.ReadFromJsonAsync<AdminBlogPostDto>(Json, Ct))!.Slug.ShouldBe("bai-b");
    }

    [Theory]
    [InlineData("Bad Slug!", "blog.invalid_slug")]
    [InlineData("ab", "blog.invalid_slug")]
    public async Task Create_InvalidSlug_Returns400(string slug, string code)
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        using var response = await SendAsync(HttpMethod.Post, AdminUrl, token, Body(slug: slug));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe(code);
    }

    [Fact]
    public async Task Create_TitleWithNoSluggableChars_Returns400InvalidSlug()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        using var response = await SendAsync(HttpMethod.Post, AdminUrl, token, Body(title: "!!!"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("blog.invalid_slug");
    }

    [Fact]
    public async Task Create_InvalidFields_Return400()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        using var http = await SendAsync(
            HttpMethod.Post,
            AdminUrl,
            token,
            Body(cover: "http://example.com/a.png")
        );
        using var js = await SendAsync(
            HttpMethod.Post,
            AdminUrl,
            token,
            Body(cover: "javascript:alert(1)")
        );
        using var longTitle = await SendAsync(
            HttpMethod.Post,
            AdminUrl,
            token,
            Body(title: new string('t', 201), slug: "abc")
        );
        using var longBody = await SendAsync(
            HttpMethod.Post,
            AdminUrl,
            token,
            Body(body: new string('b', 50_001))
        );
        using var tooManyTags = await SendAsync(
            HttpMethod.Post,
            AdminUrl,
            token,
            Body(tags: ["a1", "b1", "c1", "d1", "e1", "f1"])
        );
        using var empty = await SendAsync(HttpMethod.Post, AdminUrl, token, Body(body: " "));

        foreach (var r in new[] { http, js, longTitle, longBody, tooManyTags, empty })
        {
            r.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        (await AuthApi.ReadProblemCodeAsync(tooManyTags)).ShouldBe("blog.invalid_tags");
    }

    [Fact]
    public async Task Create_HttpsCover_IsStored()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        var created = await CreateAsync(token, Body(cover: "https://cdn.example.com/a.png"));

        created.CoverImageUrl.ShouldBe("https://cdn.example.com/a.png");
    }

    [Fact]
    public async Task Create_MarkdownWithRawHtml_IsStoredVerbatim_AndServedVerbatim()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        const string md = "Xin chào\n\n<script>alert(1)</script>\n";

        var created = await CreateAsync(token, Body(body: md, publish: true));

        using var response = await SendAsync(HttpMethod.Get, $"{PublicUrl}/{created.Slug}", null);
        (
            await response.Content.ReadFromJsonAsync<BlogPostDetailDto>(Json, Ct)
        )!.BodyMarkdown.ShouldBe(md);
    }

    [Fact]
    public async Task UnknownId_Returns404_OnGetPutPublishUnpublishDelete()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var id = Guid.CreateVersion7();

        var responses = new[]
        {
            await SendAsync(HttpMethod.Get, $"{AdminUrl}/{id}", token),
            await SendAsync(HttpMethod.Put, $"{AdminUrl}/{id}", token, Body()),
            await SendAsync(HttpMethod.Post, $"{AdminUrl}/{id}/publish", token),
            await SendAsync(HttpMethod.Post, $"{AdminUrl}/{id}/unpublish", token),
            await SendAsync(HttpMethod.Delete, $"{AdminUrl}/{id}", token),
        };

        responses.ShouldAllBe(r => r.StatusCode == HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AdminList_ShowsDraftsToo_FiltersByStatus_AndPages()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var ids = new List<Guid>();
        for (var i = 1; i <= 3; i++)
        {
            Factory.Time.Advance(TimeSpan.FromSeconds(1));
            ids.Add((await CreateAsync(token, Body(title: $"Bài số {i}", publish: i == 1))).Id);
        }

        async Task<PagedResult<AdminBlogPostSummaryDto>> ListAsync(string q)
        {
            using var r = await SendAsync(HttpMethod.Get, AdminUrl + q, token);
            r.StatusCode.ShouldBe(HttpStatusCode.OK);
            return (
                await r.Content.ReadFromJsonAsync<PagedResult<AdminBlogPostSummaryDto>>(Json, Ct)
            )!;
        }

        var all = await ListAsync("?pageSize=2");
        all.TotalCount.ShouldBe(3);
        all.Items.Select(i => i.Id).ShouldBe([ids[2], ids[1]]);
        (await ListAsync("?pageSize=2&page=2")).Items.Select(i => i.Id).ShouldBe([ids[0]]);
        (await ListAsync("?status=Draft")).TotalCount.ShouldBe(2);
        (await ListAsync("?status=Published")).Items.Select(i => i.Id).ShouldBe([ids[0]]);
        using var bad = await SendAsync(HttpMethod.Get, AdminUrl + "?status=Nope", token);
        bad.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ---------- Công khai ----------

    [Fact]
    public async Task Public_OnlyPublished_NewestFirst_AndDraftIs404()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var draft = await CreateAsync(token, Body(title: "Bản nháp"));
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        var older = await CreateAsync(token, Body(title: "Bài cũ", publish: true));
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        var newer = await CreateAsync(token, Body(title: "Bài mới", publish: true));

        var list = await ListPublicAsync();

        list.Items.Select(i => i.Slug).ShouldBe([newer.Slug, older.Slug]);
        list.TotalCount.ShouldBe(2);
        using var detailDraft = await SendAsync(HttpMethod.Get, $"{PublicUrl}/{draft.Slug}", null);
        detailDraft.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await AuthApi.ReadProblemCodeAsync(detailDraft)).ShouldBe("blog.not_found");
        using var missing = await SendAsync(HttpMethod.Get, $"{PublicUrl}/khong-co", null);
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Public_UnpublishedPostDisappears_AndRepublishedReturns()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var post = await CreateAsync(token, Body(publish: true));
        (await SendAsync(HttpMethod.Post, $"{AdminUrl}/{post.Id}/unpublish", token)).Dispose();

        (await ListPublicAsync()).TotalCount.ShouldBe(0);
        using (var hidden = await SendAsync(HttpMethod.Get, $"{PublicUrl}/{post.Slug}", null))
        {
            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        (await SendAsync(HttpMethod.Post, $"{AdminUrl}/{post.Id}/publish", token)).Dispose();
        (await ListPublicAsync()).TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task Public_DoesNotExposeInternalFields()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var post = await CreateAsync(token, Body(publish: true, tags: ["a1"]));

        using var list = await SendAsync(HttpMethod.Get, PublicUrl, null);
        using var detail = await SendAsync(HttpMethod.Get, $"{PublicUrl}/{post.Slug}", null);
        var listRaw = await list.Content.ReadAsStringAsync(Ct);
        var detailRaw = await detail.Content.ReadAsStringAsync(Ct);

        using var listJson = JsonDocument.Parse(listRaw);
        using var detailJson = JsonDocument.Parse(detailRaw);
        listJson
            .RootElement.GetProperty("items")[0]
            .EnumerateObject()
            .Select(p => p.Name)
            .ShouldBe(
                ["slug", "title", "summary", "coverImageUrl", "tags", "publishedAt", "authorName"],
                ignoreOrder: true
            );
        detailJson
            .RootElement.EnumerateObject()
            .Select(p => p.Name)
            .ShouldBe(
                [
                    "slug",
                    "title",
                    "summary",
                    "coverImageUrl",
                    "tags",
                    "publishedAt",
                    "authorName",
                    "bodyMarkdown",
                ],
                ignoreOrder: true
            );
        foreach (var raw in new[] { listRaw, detailRaw })
        {
            raw.ShouldNotContain("admin@example.com");
            raw.ShouldNotContain(post.AuthorId.ToString());
            raw.ShouldNotContain(post.Id.ToString());
        }

        detailJson.RootElement.GetProperty("authorName").GetString().ShouldBe("Quản trị viên");
    }

    [Fact]
    public async Task Public_FilterByTag_AndSearch_AndPaging()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        await CreateAsync(
            token,
            Body(title: "Học toán online", tags: ["toán", "online"], publish: true)
        );
        Factory.Time.Advance(TimeSpan.FromSeconds(1));
        await CreateAsync(token, Body(title: "Luyện viết văn", tags: ["văn"], publish: true));
        Factory.Time.Advance(TimeSpan.FromSeconds(1));
        await CreateAsync(
            token,
            Body(title: "Tiếng Anh 100% hiệu quả", tags: ["anh", "online"], publish: true)
        );
        await CreateAsync(token, Body(title: "Toán nháp", tags: ["toán"]));

        (await ListPublicAsync("?tag=toán"))
            .Items.Select(i => i.Title)
            .ShouldBe(["Học toán online"]);
        (await ListPublicAsync("?tag=ONLINE")).TotalCount.ShouldBe(2);
        (await ListPublicAsync("?tag=khong-co")).TotalCount.ShouldBe(0);
        (await ListPublicAsync("?q=VIẾT")).Items.Select(i => i.Title).ShouldBe(["Luyện viết văn"]);
        // Ký tự đại diện của LIKE được hiểu theo nghĩa đen.
        (await ListPublicAsync("?q=%25"))
            .Items.Select(i => i.Title)
            .ShouldBe(["Tiếng Anh 100% hiệu quả"]);
        (await ListPublicAsync("?q=_")).TotalCount.ShouldBe(0);
        (await ListPublicAsync("?tag=online&q=toán")).TotalCount.ShouldBe(1);

        var page1 = await ListPublicAsync("?pageSize=2&page=1");
        var page2 = await ListPublicAsync("?pageSize=2&page=2");
        page1.TotalCount.ShouldBe(3);
        page1.TotalPages.ShouldBe(2);
        page1.Items.Count.ShouldBe(2);
        page2.Items.Count.ShouldBe(1);
        page2.Items[0].Title.ShouldBe("Học toán online");
        (await ListPublicAsync("?pageSize=1000")).PageSize.ShouldBe(PageRequest.MaxPageSize);
    }

    [Fact]
    public async Task Public_Anonymous_NoAuthNeeded_AndCreateStoresUtcAuditColumns()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var post = await CreateAsync(token, Body(publish: true));

        using var response = await Factory.CreateClient().GetAsync($"{PublicUrl}/{post.Slug}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.BlogPosts.SingleAsync(Ct);
        stored.CreatedAt.Offset.ShouldBe(TimeSpan.Zero);
        stored.Tags.ShouldBeEmpty();
    }
}
