using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Blog;

/// <summary>
/// Bài blog công khai do admin viết. Nội dung là Markdown thuần, lưu nguyên văn: server KHÔNG render HTML và KHÔNG lọc
/// HTML thô. Hợp đồng với client: phải render Markdown ở chế độ an toàn (tắt HTML thô / làm sạch đầu ra) — không bao
/// giờ gán <c>bodyMarkdown</c> vào <c>innerHTML</c>. Ảnh bìa chỉ nhận URL <c>https</c>.
/// </summary>
public sealed partial class BlogPost : AuditableEntity
{
    public const int SlugMinLength = 3;
    public const int SlugMaxLength = 100;
    public const int TitleMaxLength = 200;
    public const int SummaryMaxLength = 500;
    public const int BodyMaxLength = 50_000;
    public const int CoverImageUrlMaxLength = 500;
    public const int MaxTags = 5;
    public const int TagMaxLength = 30;

    private BlogPost() { }

    /// <summary>Tạo bài (nháp). <paramref name="slug"/> do tầng gọi bảo đảm duy nhất (xem <see cref="Slugify"/>).</summary>
    public static BlogPost Create(
        Guid authorId,
        string? slug,
        string? title,
        string? summary,
        string? bodyMarkdown,
        string? coverImageUrl,
        IEnumerable<string>? tags
    )
    {
        DomainGuard.NotEmpty(authorId, "blog.invalid_author", DomainMessages.BlogInvalidAuthor);
        var post = new BlogPost { AuthorId = authorId, Status = BlogPostStatus.Draft };
        post.SetContent(slug, title, summary, bodyMarkdown, coverImageUrl, tags);
        return post;
    }

    public string Slug { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    public string Summary { get; private set; } = string.Empty;

    /// <summary>Markdown thuần, nguyên văn (không HTML hoá ở server).</summary>
    public string BodyMarkdown { get; private set; } = string.Empty;

    /// <summary>URL ảnh bìa (https) hoặc <c>null</c>.</summary>
    public string? CoverImageUrl { get; private set; }

    public BlogPostStatus Status { get; private set; }

    /// <summary>Thời điểm xuất bản (UTC); <c>null</c> khi là nháp.</summary>
    public DateTimeOffset? PublishedAt { get; private set; }

    /// <summary>Id tài khoản admin tạo bài (không đưa ra API công khai).</summary>
    public Guid AuthorId { get; private set; }

    /// <summary>Tối đa <see cref="MaxTags"/> nhãn, chữ thường, không trùng.</summary>
    public string[] Tags { get; private set; } = [];

    /// <summary>Thay toàn bộ nội dung (không đổi trạng thái xuất bản).</summary>
    public void SetContent(
        string? slug,
        string? title,
        string? summary,
        string? bodyMarkdown,
        string? coverImageUrl,
        IEnumerable<string>? tags
    )
    {
        var newSlug = NormalizeSlug(slug);
        var newTitle = RequiredText(
            title,
            TitleMaxLength,
            "blog.invalid_title",
            DomainMessages.BlogInvalidTitle
        );
        var newSummary = RequiredText(
            summary,
            SummaryMaxLength,
            "blog.invalid_summary",
            DomainMessages.BlogInvalidSummary
        );
        if (
            string.IsNullOrWhiteSpace(bodyMarkdown)
            || bodyMarkdown.Length > BodyMaxLength
            || bodyMarkdown.Contains('\0', StringComparison.Ordinal)
        )
        {
            throw new DomainException("blog.invalid_body", DomainMessages.BlogInvalidBody);
        }

        var newCover = NormalizeCoverImageUrl(coverImageUrl);
        var newTags = NormalizeTags(tags);

        Slug = newSlug;
        Title = newTitle;
        Summary = newSummary;
        BodyMarkdown = bodyMarkdown;
        CoverImageUrl = newCover;
        Tags = newTags;
    }

    /// <summary>Xuất bản (đặt mốc <see cref="PublishedAt"/>; gọi lại khi đã xuất bản thì giữ nguyên mốc).</summary>
    public void Publish(DateTimeOffset now)
    {
        if (Status == BlogPostStatus.Published)
        {
            return;
        }

        Status = BlogPostStatus.Published;
        PublishedAt = now;
    }

    /// <summary>Gỡ về nháp (xoá mốc xuất bản; gọi lại khi đã là nháp thì không đổi gì).</summary>
    public void Unpublish()
    {
        Status = BlogPostStatus.Draft;
        PublishedAt = null;
    }

    /// <summary>
    /// Sinh slug từ tiêu đề: bỏ dấu tiếng Việt, chữ thường, ký tự lạ thành một dấu gạch ngang, cắt tối đa
    /// <paramref name="maxLength"/> (chừa chỗ cho hậu tố chống trùng). Trả chuỗi rỗng nếu không còn ký tự hợp lệ.
    /// </summary>
    public static string Slugify(string? text, int maxLength = SlugMaxLength - 8)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var decomposed = text.Replace('đ', 'd')
            .Replace('Đ', 'D')
            .Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(c);
            if (lower is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
            {
                builder.Append(lower);
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        var slug = builder.ToString().Trim('-');
        if (slug.Length > maxLength)
        {
            slug = slug[..maxLength].Trim('-');
        }

        return slug;
    }

    /// <summary>Cắt khoảng trắng, chữ thường, kiểm định dạng slug (3–100, a-z0-9 nối bằng gạch ngang).</summary>
    public static string NormalizeSlug(string? slug)
    {
        var normalized = slug?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalized.Length < SlugMinLength)
        {
            throw new DomainException("blog.invalid_slug", DomainMessages.BlogInvalidSlug);
        }

        return DomainGuard.Slug(
            normalized,
            SlugMaxLength,
            "blog.invalid_slug",
            DomainMessages.BlogInvalidSlug
        );
    }

    /// <summary>Chuẩn hoá một nhãn: cắt khoảng trắng, chữ thường; <c>null</c> thành rỗng. Không kiểm độ dài.</summary>
    public static string NormalizeTag(string? tag) =>
        tag?.Trim().ToLowerInvariant() ?? string.Empty;

    /// <summary>URL ảnh bìa hợp lệ: tuyệt đối, scheme <c>https</c>, không kèm user:pass, không khoảng trắng/ký tự điều khiển, tối đa 500 ký tự.</summary>
    public static bool IsValidCoverImageUrl(string? url) =>
        url is { Length: > 0 and <= CoverImageUrlMaxLength }
        && url.All(c => !char.IsWhiteSpace(c) && !char.IsControl(c))
        && Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.Host.Length > 0
        && string.IsNullOrEmpty(uri.UserInfo);

    private static string? NormalizeCoverImageUrl(string? url)
    {
        var trimmed = url?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (!IsValidCoverImageUrl(trimmed))
        {
            throw new DomainException(
                "blog.invalid_cover_image",
                DomainMessages.BlogInvalidCoverImage
            );
        }

        return trimmed;
    }

    private static string[] NormalizeTags(IEnumerable<string>? tags)
    {
        var result = new List<string>();
        foreach (var raw in tags ?? [])
        {
            var tag = NormalizeTag(raw);
            if (tag.Length == 0)
            {
                continue;
            }

            if (tag.Length > TagMaxLength || !TagRegex().IsMatch(tag))
            {
                throw new DomainException("blog.invalid_tags", DomainMessages.BlogInvalidTags);
            }

            if (!result.Contains(tag, StringComparer.Ordinal))
            {
                result.Add(tag);
            }
        }

        if (result.Count > MaxTags)
        {
            throw new DomainException("blog.invalid_tags", DomainMessages.BlogInvalidTags);
        }

        return [.. result];
    }

    private static string RequiredText(string? value, int max, string code, string message)
    {
        var trimmed = DomainGuard.RequiredText(value, max, code, message);
        if (trimmed.Contains('\0', StringComparison.Ordinal))
        {
            throw new DomainException(code, message);
        }

        return trimmed;
    }

    /// <summary>Chữ (mọi ngôn ngữ), số, khoảng trắng, gạch ngang/dưới; bắt đầu bằng chữ hoặc số.</summary>
    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N}_ -]*$", RegexOptions.CultureInvariant)]
    private static partial Regex TagRegex();
}
