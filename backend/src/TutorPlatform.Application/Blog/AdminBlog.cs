using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Blog;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Blog;

// ---------- Kiểm tra đầu vào ----------

public sealed class BlogPostRequestValidator : AbstractValidator<BlogPostRequest>
{
    public BlogPostRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(BlogPost.TitleMaxLength)
            .WithMessage(Messages.BlogTitleRequired);
        RuleFor(x => x.Summary)
            .NotEmpty()
            .MaximumLength(BlogPost.SummaryMaxLength)
            .WithMessage(Messages.BlogSummaryRequired);
        RuleFor(x => x.BodyMarkdown)
            .NotEmpty()
            .MaximumLength(BlogPost.BodyMaxLength)
            .WithMessage(Messages.BlogBodyRequired);
        RuleFor(x => x.CoverImageUrl)
            .Must(url =>
                string.IsNullOrWhiteSpace(url) || BlogPost.IsValidCoverImageUrl(url.Trim())
            )
            .WithMessage(Messages.BlogInvalidCoverImage);
        RuleFor(x => x.Tags)
            .Must(tags =>
                tags is null
                || (
                    tags.Count <= BlogPost.MaxTags * 4
                    && tags.All(t => (t?.Length ?? 0) <= BlogPost.TagMaxLength)
                )
            )
            .WithMessage(Messages.BlogInvalidTags);
    }
}

internal static class BlogSlugs
{
    /// <summary>Slug còn trống: thêm hậu tố <c>-2</c>, <c>-3</c>… vào <paramref name="baseSlug"/> khi bị trùng (chỉ cho slug tự sinh).</summary>
    public static async Task<string> MakeUniqueAsync(
        IAppDbContext db,
        IQueryExecutor executor,
        string baseSlug,
        Guid? excludeId,
        CancellationToken cancellationToken
    )
    {
        if (baseSlug.Length < BlogPost.SlugMinLength)
        {
            return baseSlug;
        }

        var candidate = baseSlug;
        for (var n = 2; n < 1000; n++)
        {
            var current = candidate;
            if (
                !await executor.AnyAsync(
                    db.BlogPosts.Where(p => p.Slug == current && p.Id != excludeId),
                    cancellationToken
                )
            )
            {
                return candidate;
            }

            candidate = $"{baseSlug}-{n}";
        }

        return $"{baseSlug}-{Guid.NewGuid():N}"[..BlogPost.SlugMaxLength];
    }
}

// ---------- Danh sách ----------

public sealed record ListAdminBlogQuery(
    BlogPostStatus? Status = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<AdminBlogPostSummaryDto>>>;

public sealed class ListAdminBlogQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<ListAdminBlogQuery, Result<PagedResult<AdminBlogPostSummaryDto>>>
{
    public async ValueTask<Result<PagedResult<AdminBlogPostSummaryDto>>> Handle(
        ListAdminBlogQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var posts = db.BlogPosts;
        if (query.Status is { } status)
        {
            posts = posts.Where(p => p.Status == status);
        }

        var page = await posts
            .OrderByDescending(p => p.CreatedAt)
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
        return new PagedResult<AdminBlogPostSummaryDto>(
            page.Items.Select(p =>
                    BlogMapping.ToAdminSummary(
                        p,
                        authors.TryGetValue(p.AuthorId, out var a) ? a.FullName : null
                    )
                )
                .ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }
}

// ---------- Chi tiết ----------

public sealed record GetAdminBlogPostQuery(Guid Id) : IQuery<Result<AdminBlogPostDto>>;

public sealed class GetAdminBlogPostQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<GetAdminBlogPostQuery, Result<AdminBlogPostDto>>
{
    public async ValueTask<Result<AdminBlogPostDto>> Handle(
        GetAdminBlogPostQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var post = await executor.FirstOrDefaultAsync(
            db.BlogPosts.Where(p => p.Id == query.Id),
            cancellationToken
        );
        return post is null
            ? BlogErrors.NotFound
            : await AdminBlogReader.ToDtoAsync(post, users, cancellationToken);
    }
}

internal static class AdminBlogReader
{
    public static async Task<AdminBlogPostDto> ToDtoAsync(
        BlogPost post,
        IUserDirectory users,
        CancellationToken cancellationToken
    )
    {
        var authors = await users.GetByIdsAsync([post.AuthorId], cancellationToken);
        return BlogMapping.ToAdmin(
            post,
            authors.TryGetValue(post.AuthorId, out var a) ? a.FullName : null
        );
    }
}

// ---------- Tạo ----------

public sealed record CreateBlogPostCommand(BlogPostRequest Body)
    : ICommand<Result<AdminBlogPostDto>>;

public sealed class CreateBlogPostCommandValidator : AbstractValidator<CreateBlogPostCommand>
{
    public CreateBlogPostCommandValidator() =>
        RuleFor(x => x.Body).NotNull().SetValidator(new BlogPostRequestValidator());
}

public sealed class CreateBlogPostCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    ICurrentUser currentUser,
    TimeProvider timeProvider
) : ICommandHandler<CreateBlogPostCommand, Result<AdminBlogPostDto>>
{
    public async ValueTask<Result<AdminBlogPostDto>> Handle(
        CreateBlogPostCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } authorId)
        {
            return AuthErrors.Unauthenticated;
        }

        var body = command.Body;
        var explicitSlug = !string.IsNullOrWhiteSpace(body.Slug);
        var slug = explicitSlug
            ? body.Slug!.Trim().ToLowerInvariant()
            : await BlogSlugs.MakeUniqueAsync(
                db,
                executor,
                BlogPost.Slugify(body.Title),
                null,
                cancellationToken
            );

        BlogPost post;
        try
        {
            post = BlogPost.Create(
                authorId,
                slug,
                body.Title,
                body.Summary,
                body.BodyMarkdown,
                body.CoverImageUrl,
                body.Tags
            );
            if (body.Publish == true)
            {
                post.Publish(timeProvider.GetUtcNow());
            }
        }
        catch (DomainException ex)
        {
            return BlogErrors.FromDomain(ex);
        }

        if (
            explicitSlug
            && await executor.AnyAsync(
                db.BlogPosts.Where(p => p.Slug == post.Slug),
                cancellationToken
            )
        )
        {
            return BlogErrors.SlugTaken;
        }

        db.Add(post);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            return BlogErrors.SlugTaken;
        }

        return await AdminBlogReader.ToDtoAsync(post, users, cancellationToken);
    }
}

// ---------- Sửa ----------

public sealed record UpdateBlogPostCommand(Guid Id, BlogPostRequest Body)
    : ICommand<Result<AdminBlogPostDto>>;

public sealed class UpdateBlogPostCommandValidator : AbstractValidator<UpdateBlogPostCommand>
{
    public UpdateBlogPostCommandValidator() =>
        RuleFor(x => x.Body).NotNull().SetValidator(new BlogPostRequestValidator());
}

public sealed class UpdateBlogPostCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users
) : ICommandHandler<UpdateBlogPostCommand, Result<AdminBlogPostDto>>
{
    public async ValueTask<Result<AdminBlogPostDto>> Handle(
        UpdateBlogPostCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var post = await executor.FirstOrDefaultAsync(
            db.BlogPosts.Where(p => p.Id == command.Id),
            cancellationToken
        );
        if (post is null)
        {
            return BlogErrors.NotFound;
        }

        var body = command.Body;
        var slug = string.IsNullOrWhiteSpace(body.Slug)
            ? post.Slug
            : body.Slug.Trim().ToLowerInvariant();
        try
        {
            post.SetContent(
                slug,
                body.Title,
                body.Summary,
                body.BodyMarkdown,
                body.CoverImageUrl,
                body.Tags
            );
        }
        catch (DomainException ex)
        {
            return BlogErrors.FromDomain(ex);
        }

        if (
            await executor.AnyAsync(
                db.BlogPosts.Where(p => p.Slug == post.Slug && p.Id != post.Id),
                cancellationToken
            )
        )
        {
            return BlogErrors.SlugTaken;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            return BlogErrors.SlugTaken;
        }

        return await AdminBlogReader.ToDtoAsync(post, users, cancellationToken);
    }
}

// ---------- Xuất bản / gỡ / xoá ----------

public sealed record PublishBlogPostCommand(Guid Id) : ICommand<Result<AdminBlogPostDto>>;

public sealed class PublishBlogPostCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    TimeProvider timeProvider
) : ICommandHandler<PublishBlogPostCommand, Result<AdminBlogPostDto>>
{
    public async ValueTask<Result<AdminBlogPostDto>> Handle(
        PublishBlogPostCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var post = await executor.FirstOrDefaultAsync(
            db.BlogPosts.Where(p => p.Id == command.Id),
            cancellationToken
        );
        if (post is null)
        {
            return BlogErrors.NotFound;
        }

        post.Publish(timeProvider.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return await AdminBlogReader.ToDtoAsync(post, users, cancellationToken);
    }
}

public sealed record UnpublishBlogPostCommand(Guid Id) : ICommand<Result<AdminBlogPostDto>>;

public sealed class UnpublishBlogPostCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users
) : ICommandHandler<UnpublishBlogPostCommand, Result<AdminBlogPostDto>>
{
    public async ValueTask<Result<AdminBlogPostDto>> Handle(
        UnpublishBlogPostCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var post = await executor.FirstOrDefaultAsync(
            db.BlogPosts.Where(p => p.Id == command.Id),
            cancellationToken
        );
        if (post is null)
        {
            return BlogErrors.NotFound;
        }

        post.Unpublish();
        await db.SaveChangesAsync(cancellationToken);
        return await AdminBlogReader.ToDtoAsync(post, users, cancellationToken);
    }
}

public sealed record DeleteBlogPostCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteBlogPostCommandHandler(IAppDbContext db, IQueryExecutor executor)
    : ICommandHandler<DeleteBlogPostCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteBlogPostCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var post = await executor.FirstOrDefaultAsync(
            db.BlogPosts.Where(p => p.Id == command.Id),
            cancellationToken
        );
        if (post is null)
        {
            return BlogErrors.NotFound;
        }

        db.Remove(post);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
