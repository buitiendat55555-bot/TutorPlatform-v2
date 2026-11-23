using TutorPlatform.Domain.Blog;
using TutorPlatform.Domain.Common;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

public class BlogPostTests
{
    private static readonly Guid Author = Guid.CreateVersion7();

    private static BlogPost NewPost(
        string? slug = "meo-hoc-online",
        string? title = "Mẹo học online",
        string? summary = "Tóm tắt",
        string? body = "# Nội dung",
        string? cover = null,
        IEnumerable<string>? tags = null
    ) => BlogPost.Create(Author, slug, title, summary, body, cover, tags);

    [Theory]
    [InlineData("Mẹo học Online hiệu quả!", "meo-hoc-online-hieu-qua")]
    [InlineData("  Đường đến Đại học  ", "duong-den-dai-hoc")]
    [InlineData("C# & .NET 10 -- cơ bản", "c-net-10-co-ban")]
    [InlineData("!!!", "")]
    [InlineData(null, "")]
    public void Slugify_RemovesDiacritics_AndNormalizesSeparators(string? title, string expected) =>
        BlogPost.Slugify(title).ShouldBe(expected);

    [Fact]
    public void Slugify_TruncatesLeavingRoomForSuffix()
    {
        var slug = BlogPost.Slugify(new string('a', 300));

        slug.Length.ShouldBe(BlogPost.SlugMaxLength - 8);
    }

    [Fact]
    public void Create_ValidInput_IsDraftWithNormalizedFields()
    {
        var post = NewPost(
            slug: "  Meo-Hoc  ",
            title: "  Tiêu đề  ",
            tags: [" Học Online ", "học online", "", "Mẹo-Học"]
        );

        post.Status.ShouldBe(BlogPostStatus.Draft);
        post.PublishedAt.ShouldBeNull();
        post.AuthorId.ShouldBe(Author);
        post.Slug.ShouldBe("meo-hoc");
        post.Title.ShouldBe("Tiêu đề");
        post.Tags.ShouldBe(["học online", "mẹo-học"]);
    }

    [Fact]
    public void Create_KeepsMarkdownVerbatim_IncludingRawHtml()
    {
        const string body = "# Tiêu đề\n\n<script>alert(1)</script>\n\n[a](javascript:x)";

        NewPost(body: body).BodyMarkdown.ShouldBe(body);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("Bad Slug")]
    [InlineData("-abc")]
    [InlineData("abc--def")]
    [InlineData("abc_def")]
    public void Create_InvalidSlug_Throws(string? slug) =>
        Should.Throw<DomainException>(() => NewPost(slug: slug)).Code.ShouldBe("blog.invalid_slug");

    [Fact]
    public void Create_SlugOver100_Throws() =>
        Should
            .Throw<DomainException>(() => NewPost(slug: new string('a', 101)))
            .Code.ShouldBe("blog.invalid_slug");

    [Fact]
    public void Create_SlugAt100_IsAccepted() =>
        NewPost(slug: new string('a', 100)).Slug.Length.ShouldBe(100);

    [Fact]
    public void Create_TitleLimits()
    {
        NewPost(title: new string('t', 200)).Title.Length.ShouldBe(200);
        Should
            .Throw<DomainException>(() => NewPost(title: new string('t', 201)))
            .Code.ShouldBe("blog.invalid_title");
        Should
            .Throw<DomainException>(() => NewPost(title: "  "))
            .Code.ShouldBe("blog.invalid_title");
    }

    [Fact]
    public void Create_SummaryLimits()
    {
        NewPost(summary: new string('s', 500)).Summary.Length.ShouldBe(500);
        Should
            .Throw<DomainException>(() => NewPost(summary: new string('s', 501)))
            .Code.ShouldBe("blog.invalid_summary");
        Should
            .Throw<DomainException>(() => NewPost(summary: null))
            .Code.ShouldBe("blog.invalid_summary");
    }

    [Fact]
    public void Create_BodyLimits()
    {
        NewPost(body: new string('b', 50_000)).BodyMarkdown.Length.ShouldBe(50_000);
        Should
            .Throw<DomainException>(() => NewPost(body: new string('b', 50_001)))
            .Code.ShouldBe("blog.invalid_body");
        Should
            .Throw<DomainException>(() => NewPost(body: " \n "))
            .Code.ShouldBe("blog.invalid_body");
        Should
            .Throw<DomainException>(() => NewPost(body: "abc\0def"))
            .Code.ShouldBe("blog.invalid_body");
    }

    [Theory]
    [InlineData("https://cdn.example.com/a.png")]
    [InlineData("https://example.com/a.png?x=1&y=2")]
    public void Create_HttpsCover_IsAccepted(string url) =>
        NewPost(cover: url).CoverImageUrl.ShouldBe(url);

    [Theory]
    [InlineData("http://example.com/a.png")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("//example.com/a.png")]
    [InlineData("/a.png")]
    [InlineData("https://user:pw@example.com/a.png")]
    [InlineData("https://example.com/a b.png")]
    public void Create_NonHttpsOrMalformedCover_Throws(string url) =>
        Should
            .Throw<DomainException>(() => NewPost(cover: url))
            .Code.ShouldBe("blog.invalid_cover_image");

    [Fact]
    public void Create_CoverOver500_Throws() =>
        Should
            .Throw<DomainException>(() =>
                NewPost(cover: "https://example.com/" + new string('a', 490))
            )
            .Code.ShouldBe("blog.invalid_cover_image");

    [Fact]
    public void Create_BlankCover_BecomesNull() =>
        NewPost(cover: "  ").CoverImageUrl.ShouldBeNull();

    [Fact]
    public void Create_FiveTagsOk_SixThrows_LongTagThrows()
    {
        NewPost(tags: ["a1", "b1", "c1", "d1", "e1"]).Tags.Length.ShouldBe(5);
        Should
            .Throw<DomainException>(() => NewPost(tags: ["a1", "b1", "c1", "d1", "e1", "f1"]))
            .Code.ShouldBe("blog.invalid_tags");
        Should
            .Throw<DomainException>(() => NewPost(tags: [new string('t', 31)]))
            .Code.ShouldBe("blog.invalid_tags");
        Should
            .Throw<DomainException>(() => NewPost(tags: ["<b>"]))
            .Code.ShouldBe("blog.invalid_tags");
        NewPost(tags: [new string('t', 30)]).Tags.Single().Length.ShouldBe(30);
    }

    [Fact]
    public void Create_DuplicateTagsCollapse_BeforeCountingLimit() =>
        NewPost(tags: ["a1", "A1", "b1", "c1", "d1", "e1", " a1 "]).Tags.Length.ShouldBe(5);

    [Fact]
    public void Create_EmptyAuthor_Throws() =>
        Should
            .Throw<DomainException>(() =>
                BlogPost.Create(Guid.Empty, "abc", "t", "s", "b", null, null)
            )
            .Code.ShouldBe("blog.invalid_author");

    [Fact]
    public void Publish_SetsStatusAndTimestamp_AndIsIdempotent()
    {
        var post = NewPost();

        post.Publish(Now);
        post.Publish(Now.AddHours(1));

        post.Status.ShouldBe(BlogPostStatus.Published);
        post.PublishedAt.ShouldBe(Now);
    }

    [Fact]
    public void Unpublish_ReturnsToDraft_ClearsTimestamp_AndIsIdempotent()
    {
        var post = NewPost();
        post.Publish(Now);

        post.Unpublish();
        post.Unpublish();

        post.Status.ShouldBe(BlogPostStatus.Draft);
        post.PublishedAt.ShouldBeNull();
    }

    [Fact]
    public void SetContent_Invalid_LeavesPostUnchanged()
    {
        var post = NewPost();

        Should.Throw<DomainException>(() =>
            post.SetContent("slug-moi", "Tiêu đề mới", "s", "b", "http://x.com/a.png", null)
        );

        post.Slug.ShouldBe("meo-hoc-online");
        post.Title.ShouldBe("Mẹo học online");
    }

    [Fact]
    public void SetContent_DoesNotChangeStatus()
    {
        var post = NewPost();
        post.Publish(Now);

        post.SetContent("slug-moi", "Mới", "s", "b", null, ["x1"]);

        post.Status.ShouldBe(BlogPostStatus.Published);
        post.PublishedAt.ShouldBe(Now);
        post.Slug.ShouldBe("slug-moi");
    }
}
