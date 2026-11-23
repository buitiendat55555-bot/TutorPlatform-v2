using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Blog;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Domain.Blog;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Blog. Công khai (<c>/api/blog</c>, ẩn danh, rate limit <see cref="RateLimiting.PublicPolicy"/>): chỉ bài đã xuất bản,
/// không lộ id/AuthorId/email. Admin (<c>/api/admin/blog</c>): CRUD + xuất bản/gỡ. <c>bodyMarkdown</c> là Markdown thuần
/// lưu nguyên văn — server không render/lọc HTML, client PHẢI render an toàn (tắt HTML thô), không dùng innerHTML.
/// </summary>
public sealed class BlogEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/blog";
    public const string AdminGroupPath = "/api/admin/blog";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath)
            .WithTags("Blog")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.PublicPolicy);

        group
            .MapGet(
                "",
                async (
                    string? tag,
                    string? q,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListPublicBlogQuery(
                                tag,
                                q,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListBlogPosts")
            .WithSummary(
                "Bài blog đã xuất bản, mới nhất trước; lọc theo nhãn (tag) và từ khoá q (tiêu đề/tóm tắt). Không cần "
                    + "đăng nhập; rate limit công khai (429)."
            )
            .Produces<PagedResult<BlogPostSummaryDto>>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/{slug}",
                async (string slug, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetPublicBlogPostQuery(slug), ct)).ToHttpResult()
            )
            .WithName("GetBlogPost")
            .WithSummary(
                "Chi tiết một bài đã xuất bản theo slug. bodyMarkdown là Markdown thuần — client không được render HTML "
                    + "thô. Bài nháp hoặc không có → 404 blog.not_found."
            )
            .Produces<BlogPostDetailDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        var admin = app.MapGroup(AdminGroupPath)
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        admin
            .MapGet(
                "",
                async (
                    BlogPostStatus? status,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListAdminBlogQuery(
                                status,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminListBlogPosts")
            .WithSummary(
                "Danh sách bài (cả nháp), mới tạo trước; lọc theo status Draft | Published."
            )
            .Produces<PagedResult<AdminBlogPostSummaryDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        admin
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetAdminBlogPostQuery(id), ct)).ToHttpResult()
            )
            .WithName("AdminGetBlogPost")
            .WithSummary("Một bài đầy đủ (kể cả nháp).")
            .Produces<AdminBlogPostDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin
            .MapPost(
                "",
                async (BlogPostRequest request, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new CreateBlogPostCommand(request), ct)).ToHttpResult(dto =>
                        TypedResults.Created($"{AdminGroupPath}/{dto.Id}", dto)
                    )
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("AdminCreateBlogPost")
            .WithSummary(
                "Tạo bài: Draft, hoặc xuất bản ngay khi publish=true. Slug bỏ trống thì sinh từ tiêu đề (tự thêm hậu tố "
                    + "-2, -3 nếu trùng). Dữ liệu sai → 400 blog.invalid_*; slug nhập tay đã có → 409 blog.slug_taken."
            )
            .Produces<AdminBlogPostDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin
            .MapPut(
                "/{id:guid}",
                async (Guid id, BlogPostRequest request, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new UpdateBlogPostCommand(id, request), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("AdminUpdateBlogPost")
            .WithSummary(
                "Thay nội dung bài (không đổi trạng thái; publish trong body bị bỏ qua). Slug bỏ trống thì giữ slug cũ."
            )
            .Produces<AdminBlogPostDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin
            .MapPost(
                "/{id:guid}/publish",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new PublishBlogPostCommand(id), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("AdminPublishBlogPost")
            .WithSummary("Xuất bản bài (đặt publishedAt = bây giờ; đã xuất bản thì giữ nguyên).")
            .Produces<AdminBlogPostDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin
            .MapPost(
                "/{id:guid}/unpublish",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new UnpublishBlogPostCommand(id), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("AdminUnpublishBlogPost")
            .WithSummary("Gỡ bài về nháp (xoá publishedAt); bài biến mất khỏi API công khai.")
            .Produces<AdminBlogPostDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin
            .MapDelete(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new DeleteBlogPostCommand(id), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("AdminDeleteBlogPost")
            .WithSummary("Xoá hẳn bài.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}
