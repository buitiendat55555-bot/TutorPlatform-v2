using Mediator;
using Microsoft.AspNetCore.Mvc;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Bookings.Actions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Bookings.Create;
using TutorPlatform.Application.Bookings.Queries;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Reviews.CreateReview;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// <c>/api/bookings</c>: đặt lịch (học viên), xem lịch của tôi, xác nhận/từ chối/huỷ, hoàn thành buổi. Quyền sở hữu
/// kiểm ở handler: không phải học viên/gia sư của booking → 404. Đánh giá sau buổi học: <c>POST {id}/review</c>.
/// </summary>
public sealed class BookingEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/bookings";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath).WithTags("Bookings").RequireAuthorization();

        group
            .MapPost(
                "",
                async (CreateBookingCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult(dto =>
                        TypedResults.Created($"{GroupPath}/{dto.Id}", dto)
                    )
            )
            .RequireAuthorization(Policies.Student)
            .RequireRateLimiting(RateLimiting.BookingCreatePolicy)
            .WithName("CreateBooking")
            .WithSummary(
                "Đặt lịch với gia sư đã duyệt (weeks bỏ trống/1 = đơn lẻ, 2–12 = định kỳ hằng tuần; couponCode tuỳ chọn: mã không dùng được → 404 coupon.not_found hoặc 400 coupon.*). Mọi buổi phải nằm "
                    + "trong lịch rảnh; trùng buổi của gia sư → 409 booking.slot_taken, của chính học viên → 409 "
                    + "booking.student_conflict. Học viên giữ tối đa Booking:MaxPendingPerStudent lịch chờ, 1 lịch chờ với "
                    + "mỗi gia sư (409 booking.too_many_pending); rate limit theo người dùng (429)."
            )
            .Produces<BookingDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "",
                async (
                    [FromQuery(Name = "as")] string? asParty,
                    BookingStatus? status,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListMyBookingsQuery(
                                asParty,
                                status,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListMyBookings")
            .WithSummary(
                "Lịch đặt của tôi, mới nhất trước. as = student | tutor (mặc định theo vai trò; tutor cần vai trò Tutor "
                    + "và hồ sơ gia sư); lọc theo trạng thái."
            )
            .Produces<PagedResult<BookingSummaryDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetBookingQuery(id), ct)).ToHttpResult()
            )
            .WithName("GetBooking")
            .WithSummary("Chi tiết lịch đặt kèm các buổi (học viên, gia sư của lịch hoặc Admin).")
            .Produces<BookingDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPost(
                "/{id:guid}/confirm",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new ConfirmBookingCommand(id), ct)).ToHttpResult()
            )
            .RequireAuthorization(Policies.Tutor)
            .WithName("ConfirmBooking")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary("Gia sư xác nhận lịch đang chờ (trạng thái khác/buổi đầu đã qua → 409).")
            .Produces<BookingDto>()
            .ProducesActionErrors();

        group
            .MapPost(
                "/{id:guid}/reject",
                async (
                    Guid id,
                    BookingReasonRequest? request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new RejectBookingCommand(id, request?.Reason), ct)
                    ).ToHttpResult()
            )
            .RequireAuthorization(Policies.Tutor)
            .WithName("RejectBooking")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary("Gia sư từ chối lịch đang chờ (lý do tuỳ chọn).")
            .Produces<BookingDto>()
            .ProducesActionErrors();

        group
            .MapPost(
                "/{id:guid}/cancel",
                async (
                    Guid id,
                    BookingReasonRequest? request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new CancelBookingCommand(id, request?.Reason), ct)
                    ).ToHttpResult()
            )
            .WithName("CancelBooking")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary(
                "Học viên hoặc gia sư huỷ lịch. Học viên huỷ lịch đã xác nhận cần còn ≥ Booking:FreeCancellationHours giờ "
                    + "(400 booking.cancellation_window_passed); gia sư bắt buộc lý do (400 booking.cancel_reason_required). Chỉ "
                    + "huỷ buổi sắp tới; buổi đã qua giờ chưa chốt giữ Scheduled để gia sư complete/no-show (409 "
                    + "booking.no_upcoming_sessions khi không còn buổi sắp tới)."
            )
            .Produces<BookingDto>()
            .ProducesActionErrors();

        group
            .MapPost(
                "/{id:guid}/sessions/{sessionId:guid}/complete",
                async (Guid id, Guid sessionId, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new CompleteBookingSessionCommand(id, sessionId), ct)
                    ).ToHttpResult()
            )
            .RequireAuthorization(Policies.Tutor)
            .WithName("CompleteBookingSession")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary(
                "Gia sư đánh dấu buổi đã học (sau giờ kết thúc, lịch đã xác nhận; trước giờ → 400 booking.session_not_ended)."
            )
            .Produces<BookingDto>()
            .ProducesActionErrors();

        group
            .MapPost(
                "/{id:guid}/sessions/{sessionId:guid}/no-show",
                async (Guid id, Guid sessionId, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new MarkBookingSessionNoShowCommand(id, sessionId), ct)
                    ).ToHttpResult()
            )
            .RequireAuthorization(Policies.Tutor)
            .WithName("MarkBookingSessionNoShow")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary("Gia sư đánh dấu học viên vắng mặt (sau giờ kết thúc, lịch đã xác nhận).")
            .Produces<BookingDto>()
            .ProducesActionErrors();

        group
            .MapPost(
                "/{id:guid}/review",
                async (
                    Guid id,
                    CreateReviewRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new CreateReviewCommand(id, request.Rating, request.Comment),
                            ct
                        )
                    ).ToHttpResult(dto => TypedResults.Created((string?)null, dto))
            )
            .RequireAuthorization(Policies.Student)
            .WithName("CreateBookingReview")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary(
                "Học viên đánh giá gia sư (1–5 sao, nhận xét ≤ 2000 ký tự) khi lịch có ≥ 1 buổi đã hoàn thành (400 "
                    + "review.not_allowed); mỗi lịch một đánh giá (409 review.already_exists)."
            )
            .Produces<ReviewDto>(StatusCodes.Status201Created)
            .ProducesActionErrors();
    }
}

internal static class BookingEndpointExtensions
{
    /// <summary>Lỗi chung của thao tác đổi trạng thái: 400 chính sách, 404 không phải chủ, 409 trạng thái/song song.</summary>
    public static RouteHandlerBuilder ProducesActionErrors(this RouteHandlerBuilder builder) =>
        builder
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
}
