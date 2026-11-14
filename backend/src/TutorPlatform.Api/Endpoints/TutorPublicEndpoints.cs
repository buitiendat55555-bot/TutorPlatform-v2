using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Tutors.Public;
using TutorPlatform.Application.Tutors.Search;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// <c>/api/tutors</c> công khai (ẩn danh, rate limit <see cref="RateLimiting.PublicPolicy"/>): tìm kiếm, hồ sơ, đánh giá
/// và lịch bận của gia sư đã duyệt. Không trả email, userId, bằng cấp hay thông tin học viên/booking.
/// </summary>
public sealed class TutorPublicEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tutors")
            .WithTags("Tutors")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.PublicPolicy);

        group
            .MapGet(
                "",
                async (
                    Guid? subjectId,
                    Guid? gradeLevelId,
                    decimal? minRate,
                    decimal? maxRate,
                    decimal? minRating,
                    TeachingMode? mode,
                    string? area,
                    string? q,
                    string? sort,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new SearchTutorsQuery(
                                subjectId,
                                gradeLevelId,
                                minRate,
                                maxRate,
                                minRating,
                                mode,
                                area,
                                q,
                                sort,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("SearchTutors")
            .WithSummary(
                "Tìm gia sư đã duyệt: lọc môn/cấp/học phí/điểm đánh giá/hình thức (Online|Offline khớp cả Both)/khu vực/"
                    + "từ khoá (họ tên, giới thiệu); sort = rating (mặc định) | price_asc | price_desc | experience | newest."
            )
            .Produces<PagedResult<TutorSummaryDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetPublicTutorProfileQuery(id), ct)).ToHttpResult()
            )
            .WithName("GetTutor")
            .WithSummary(
                "Hồ sơ công khai của gia sư đã duyệt (môn/cấp, lịch rảnh, video, đánh giá); chưa duyệt → 404."
            )
            .Produces<PublicTutorProfileDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/{id:guid}/reviews",
                async (Guid id, int? page, int? pageSize, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new ListTutorReviewsQuery(
                                id,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListTutorReviews")
            .WithSummary(
                "Đánh giá của gia sư, mới nhất trước; tên học viên che bớt (vd. \"Nguyễn V. A.\")."
            )
            .Produces<PagedResult<TutorReviewDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/{id:guid}/avatar",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetTutorAvatarQuery(id), ct)).ToFileResult()
            )
            .WithName("GetTutorAvatar")
            .WithSummary(
                "Ảnh đại diện của gia sư đã duyệt (công khai). 404 khi chưa có ảnh/chưa duyệt."
            )
            .Produces(
                StatusCodes.Status200OK,
                contentType: "image/png",
                additionalContentTypes: ["image/jpeg", "image/webp"]
            )
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/{id:guid}/busy",
                async (
                    Guid id,
                    DateTimeOffset? from,
                    DateTimeOffset? to,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (await sender.Send(new GetTutorBusySlotsQuery(id, from, to), ct)).ToHttpResult()
            )
            .WithName("GetTutorBusySlots")
            .WithSummary(
                "Các khoảng gia sư đã có buổi học giao với [from, to) (tối đa 31 ngày, ISO 8601) — chỉ thời gian."
            )
            .Produces<IReadOnlyList<BusySlotDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}
