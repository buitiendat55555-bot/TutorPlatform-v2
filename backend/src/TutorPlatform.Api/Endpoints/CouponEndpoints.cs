using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Coupons;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>Nội dung <c>POST /api/coupons/validate</c>.</summary>
public sealed record ValidateCouponRequest(string? Code, decimal? Amount);

/// <summary>
/// Mã giảm giá: học viên kiểm mã (<c>POST /api/coupons/validate</c>, rate limit theo người dùng) và nhập mã khi đặt lịch
/// (<c>couponCode</c> của <c>POST /api/bookings</c>); admin quản lý mã ở <c>/api/admin/coupons</c>. Ngữ nghĩa tiền:
/// ADR 0016.
/// </summary>
public sealed class CouponEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/coupons";
    public const string AdminGroupPath = "/api/admin/coupons";

    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGroup(GroupPath)
            .WithTags("Coupons")
            .RequireAuthorization(Policies.Student)
            .MapPost(
                "/validate",
                async (ValidateCouponRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new ValidateCouponQuery(request.Code, request.Amount), ct)
                    ).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.CouponValidatePolicy)
            .WithName("ValidateCoupon")
            .WithSummary(
                "Học viên kiểm mã giảm giá, tuỳ chọn kèm tổng tiền (amount, VND) để biết mức giảm. Mã không dùng được "
                    + "vẫn 200 với valid=false và reason (coupon.not_found | expired | min_order_not_met | exhausted | "
                    + "user_limit_reached | no_discount); không lộ giới hạn nội bộ của mã. Thiếu mã → 400; rate limit "
                    + "theo người dùng (429). Không giữ lượt — lượt chỉ được giữ khi đặt lịch."
            )
            .Produces<CouponValidationDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        var admin = app.MapGroup(AdminGroupPath)
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        admin
            .MapGet(
                "",
                async (
                    int? page,
                    int? pageSize,
                    string? search,
                    bool? isActive,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListCouponsQuery(
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize,
                                search,
                                isActive
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminListCoupons")
            .WithSummary("Danh sách mã giảm giá, mới nhất trước; tìm theo mã, lọc theo bật/tắt.")
            .Produces<PagedResult<CouponDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        admin
            .MapPost(
                "",
                async (CouponRequest request, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new CreateCouponCommand(request), ct)).ToHttpResult(dto =>
                        TypedResults.Created($"{AdminGroupPath}/{dto.Id}", dto)
                    )
            )
            .WithName("AdminCreateCoupon")
            .WithSummary(
                "Tạo mã (mã chuẩn hoá chữ hoa, 6–32 ký tự A-Z0-9_-). Percent 1–100 (maxDiscount tuỳ chọn), Fixed > 0 "
                    + "VND nguyên. Dữ liệu sai → 400 coupon.invalid_*; mã đã có → 409 coupon.code_taken."
            )
            .Produces<CouponDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        admin
            .MapPut(
                "/{id:guid}",
                async (Guid id, CouponRequest request, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new UpdateCouponCommand(id, request), ct)).ToHttpResult()
            )
            .WithName("AdminUpdateCoupon")
            .WithSummary(
                "Thay các trường của mã (bật/tắt, hạn, giới hạn). Mã đã có lượt dùng không đổi được code/kind/value/"
                    + "maxDiscount (409 coupon.immutable_after_use); tổng lượt không thấp hơn số lượt đang giữ (409 "
                    + "coupon.invalid_max_redemptions)."
            )
            .Produces<CouponDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        admin
            .MapGet(
                "/{id:guid}/redemptions",
                async (Guid id, int? page, int? pageSize, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new ListCouponRedemptionsQuery(
                                id,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminListCouponRedemptions")
            .WithSummary("Các lượt dùng mã (kể cả lượt đã trả lại), mới nhất trước.")
            .Produces<PagedResult<CouponRedemptionDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
