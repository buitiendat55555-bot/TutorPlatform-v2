using TutorPlatform.Application.Blog;
using TutorPlatform.Domain.Blog;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.UnitTests.Application.Blog;

public class BlogValidatorTests
{
    private static readonly BlogPostRequestValidator Validator = new();

    private static BlogPostRequest Valid() =>
        new("meo-hoc", "Tiêu đề", "Tóm tắt", "Nội dung", null, ["a1"], null);

    [Fact]
    public void Valid_Passes() => Validator.Validate(Valid()).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData(nameof(BlogPostRequest.Title))]
    [InlineData(nameof(BlogPostRequest.Summary))]
    [InlineData(nameof(BlogPostRequest.BodyMarkdown))]
    public void MissingRequiredField_Fails(string field)
    {
        var request = field switch
        {
            nameof(BlogPostRequest.Title) => Valid() with { Title = " " },
            nameof(BlogPostRequest.Summary) => Valid() with { Summary = null },
            _ => Valid() with { BodyMarkdown = "" },
        };

        var result = Validator.Validate(request);

        result.Errors.ShouldContain(e => e.PropertyName == field);
    }

    [Fact]
    public void Lengths_AtLimitPass_OverLimitFail()
    {
        Validator
            .Validate(
                Valid() with
                {
                    Title = new string('t', 200),
                    Summary = new string('s', 500),
                    BodyMarkdown = new string('b', 50_000),
                }
            )
            .IsValid.ShouldBeTrue();

        var over = Validator.Validate(
            Valid() with
            {
                Title = new string('t', 201),
                Summary = new string('s', 501),
                BodyMarkdown = new string('b', 50_001),
            }
        );

        over.Errors.Select(e => e.PropertyName)
            .Distinct()
            .ShouldBe(["Title", "Summary", "BodyMarkdown"], ignoreOrder: true);
    }

    [Theory]
    [InlineData("http://example.com/a.png", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("https://example.com/a.png", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    public void CoverImageUrl_OnlyHttpsOrEmpty(string? url, bool valid) =>
        Validator.Validate(Valid() with { CoverImageUrl = url }).IsValid.ShouldBe(valid);

    [Fact]
    public void BlogErrors_FromDomain_IsValidationWithDomainCode()
    {
        var error = BlogErrors.FromDomain(new DomainException("blog.invalid_slug", "x"));

        error.Code.ShouldBe("blog.invalid_slug");
        error.Type.ShouldBe(TutorPlatform.Application.Common.Results.ErrorType.Validation);
    }

    [Fact]
    public void BlogErrors_NotFoundAndSlugTaken_HaveStableCodes()
    {
        BlogErrors.NotFound.Code.ShouldBe("blog.not_found");
        BlogErrors.NotFound.Type.ShouldBe(
            TutorPlatform.Application.Common.Results.ErrorType.NotFound
        );
        BlogErrors.SlugTaken.Code.ShouldBe("blog.slug_taken");
        BlogErrors.SlugTaken.Type.ShouldBe(
            TutorPlatform.Application.Common.Results.ErrorType.Conflict
        );
    }

    [Fact]
    public void Status_EnumHasDraftAndPublishedOnly() =>
        Enum.GetValues<BlogPostStatus>().ShouldBe([BlogPostStatus.Draft, BlogPostStatus.Published]);
}
