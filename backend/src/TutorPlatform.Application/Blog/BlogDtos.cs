using TutorPlatform.Domain.Blog;

namespace TutorPlatform.Application.Blog;

/// <summary>Mục trong danh sách blog công khai: không có id/AuthorId/email, không có nội dung.</summary>
public sealed record BlogPostSummaryDto(
    string Slug,
    string Title,
    string Summary,
    string? CoverImageUrl,
    IReadOnlyList<string> Tags,
    DateTimeOffset PublishedAt,
    string AuthorName
);

/// <summary>Chi tiết bài công khai. <c>BodyMarkdown</c> là Markdown thuần: client không được render HTML thô.</summary>
public sealed record BlogPostDetailDto(
    string Slug,
    string Title,
    string Summary,
    string? CoverImageUrl,
    IReadOnlyList<string> Tags,
    DateTimeOffset PublishedAt,
    string AuthorName,
    string BodyMarkdown
);

/// <summary>Mục trong danh sách của admin (kể cả nháp).</summary>
public sealed record AdminBlogPostSummaryDto(
    Guid Id,
    string Slug,
    string Title,
    string Summary,
    string? CoverImageUrl,
    IReadOnlyList<string> Tags,
    BlogPostStatus Status,
    DateTimeOffset? PublishedAt,
    string? AuthorName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

/// <summary>Bài đầy đủ cho admin.</summary>
public sealed record AdminBlogPostDto(
    Guid Id,
    string Slug,
    string Title,
    string Summary,
    string BodyMarkdown,
    string? CoverImageUrl,
    IReadOnlyList<string> Tags,
    BlogPostStatus Status,
    DateTimeOffset? PublishedAt,
    Guid AuthorId,
    string? AuthorName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

/// <summary>
/// Nội dung tạo/sửa bài. <c>Slug</c> bỏ trống thì sinh từ tiêu đề (tự thêm hậu tố nếu trùng); khi sửa bỏ trống thì giữ
/// slug cũ. <c>Publish</c> chỉ có tác dụng khi tạo (true = xuất bản ngay); sửa bỏ qua trường này — dùng
/// publish/unpublish.
/// </summary>
public sealed record BlogPostRequest(
    string? Slug,
    string? Title,
    string? Summary,
    string? BodyMarkdown,
    string? CoverImageUrl,
    IReadOnlyList<string>? Tags,
    bool? Publish
);

internal static class BlogMapping
{
    public static BlogPostSummaryDto ToSummary(BlogPost p, string authorName) =>
        new(
            p.Slug,
            p.Title,
            p.Summary,
            p.CoverImageUrl,
            p.Tags,
            p.PublishedAt ?? p.CreatedAt,
            authorName
        );

    public static AdminBlogPostSummaryDto ToAdminSummary(BlogPost p, string? authorName) =>
        new(
            p.Id,
            p.Slug,
            p.Title,
            p.Summary,
            p.CoverImageUrl,
            p.Tags,
            p.Status,
            p.PublishedAt,
            authorName,
            p.CreatedAt,
            p.UpdatedAt
        );

    public static AdminBlogPostDto ToAdmin(BlogPost p, string? authorName) =>
        new(
            p.Id,
            p.Slug,
            p.Title,
            p.Summary,
            p.BodyMarkdown,
            p.CoverImageUrl,
            p.Tags,
            p.Status,
            p.PublishedAt,
            p.AuthorId,
            authorName,
            p.CreatedAt,
            p.UpdatedAt
        );
}
