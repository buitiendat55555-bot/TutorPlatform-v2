using Mediator;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Querying;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Blog;

namespace TutorPlatform.Application.Blog;

// ---------- Danh sách công khai ----------

/// <summary>Bài đã xuất bản, mới nhất trước; lọc theo nhãn và từ khoá (tiêu đề/tóm tắt).</summary>
public sealed record ListPublicBlogQuery(
    string? Tag = null,
    string? Q = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<BlogPostSummaryDto>>>;

public sealed class ListPublicBlogQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<ListPublicBlogQuery, Result<PagedResult<BlogPostSummaryDto>>>
{
    public const int MaxSearchLength = 100;

    public async ValueTask<Result<PagedResult<BlogPostSummaryDto>>> Handle(
        ListPublicBlogQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var posts = db.BlogPosts.Where(p => p.Status == BlogPostStatus.Published);

        var tag = BlogPost.NormalizeTag(query.Tag);
        if (tag.Length > 0)
        {
            posts = posts.Where(p => p.Tags.Contains(tag));
        }

        var q = query.Q?.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            if (q.Length > MaxSearchLength)
            {
                q = q[..MaxSearchLength];
            }

            var pattern = TextSearch.ContainsPattern(q);
            posts = posts.Where(p =>
                TextSearch.ILike(p.Title, pattern) || TextSearch.ILike(p.Summary, pattern)
            );
        }

        var page = await posts
            .OrderByDescending(p => p.PublishedAt)
            .ThenByDescending(p => p.Id)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
        var authors = await users.GetByIdsAsync(
            page.Items.Select(p => p.AuthorId).Distinct().ToList(),
            cancellationToken
        );
        return new PagedResult<BlogPostSummaryDto>(
            page.Items.Select(p =>
                    BlogMapping.ToSummary(
                        p,
                        authors.TryGetValue(p.AuthorId, out var a) ? a.FullName : string.Empty
                    )
                )
                .ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }
}

// ---------- Chi tiết công khai ----------

/// <summary>Một bài đã xuất bản theo slug; nháp/không có → <c>blog.not_found</c> (404).</summary>
public sealed record GetPublicBlogPostQuery(string? Slug) : IQuery<Result<BlogPostDetailDto>>;

public sealed class GetPublicBlogPostQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<GetPublicBlogPostQuery, Result<BlogPostDetailDto>>
{
    public async ValueTask<Result<BlogPostDetailDto>> Handle(
        GetPublicBlogPostQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var slug = query.Slug?.Trim().ToLowerInvariant() ?? string.Empty;
        var post = await executor.FirstOrDefaultAsync(
            db.BlogPosts.Where(p => p.Slug == slug && p.Status == BlogPostStatus.Published),
            cancellationToken
        );
        if (post is null)
        {
            return BlogErrors.NotFound;
        }

        var authors = await users.GetByIdsAsync([post.AuthorId], cancellationToken);
        var authorName = authors.TryGetValue(post.AuthorId, out var a) ? a.FullName : string.Empty;
        return new BlogPostDetailDto(
            post.Slug,
            post.Title,
            post.Summary,
            post.CoverImageUrl,
            post.Tags,
            post.PublishedAt ?? post.CreatedAt,
            authorName,
            post.BodyMarkdown
        );
    }
}
