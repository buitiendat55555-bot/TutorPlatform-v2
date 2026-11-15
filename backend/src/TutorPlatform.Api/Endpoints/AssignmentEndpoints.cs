using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Assignments;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Domain.Assignments;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Bài tập (giao, nộp, AI chấm sơ bộ, gia sư chấm cuối). Quyền sở hữu kiểm ở handler: học viên chỉ thấy bài của mình, gia
/// sư chỉ thấy bài mình giao, người khác → 404 (chống IDOR). Điểm AI chỉ tham khảo, không đổi trạng thái bài.
/// </summary>
public sealed class AssignmentEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/assignments";

    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGroup(BookingEndpoints.GroupPath)
            .WithTags("Assignments")
            .RequireAuthorization(Policies.Tutor)
            .MapPost(
                "/{bookingId:guid}/assignments",
                async (
                    Guid bookingId,
                    CreateAssignmentRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new CreateAssignmentCommand(
                                bookingId,
                                request.Title,
                                request.Instructions,
                                request.DueAt
                            ),
                            ct
                        )
                    ).ToHttpResult(dto => TypedResults.Created((string?)null, dto))
            )
            .WithMaxRequestBodySize(32 * 1024)
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("CreateBookingAssignment")
            .WithSummary(
                "Gia sư của lịch giao bài tập (title ≤ 200, instructions ≤ 4000 ký tự, dueAt ở tương lai; thang điểm 10). Lịch"
                    + " không phải của gia sư → 404 booking.not_found; lịch đã huỷ/từ chối/hết hạn/chưa thanh toán → 409"
                    + " assignment.booking_not_active; đã có 20 bài chưa chấm xong → 409 assignment.too_many_open. Thông báo"
                    + " AssignmentAssigned cho học viên."
            )
            .Produces<AssignmentDto>(StatusCodes.Status201Created)
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        var group = app.MapGroup(GroupPath)
            .WithTags("Assignments")
            .RequireAuthorization(Policies.AssignmentUser);

        group
            .MapGet(
                "",
                async (
                    AssignmentStatus? status,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListAssignmentsQuery(
                                status,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("ListAssignments")
            .WithSummary(
                "Bài tập của tôi, mới nhất trước: gia sư thấy bài mình giao, học viên thấy bài của mình; lọc status = Open |"
                    + " Submitted | Graded; phân trang ?page=&pageSize=."
            )
            .Produces<PagedResult<AssignmentSummaryDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetAssignmentQuery(id), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("GetAssignment")
            .WithSummary(
                "Chi tiết bài tập: đề, bài nộp, điểm AI sơ bộ (chỉ tham khảo) và điểm cuối của gia sư, kèm tên hai bên và"
                    + " môn. Chỉ học viên hoặc gia sư của bài xem được; người khác → 404."
            )
            .Produces<AssignmentDto>()
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPut(
                "/{id:guid}/submission",
                async (
                    Guid id,
                    SubmitAssignmentRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new SubmitAssignmentCommand(id, request.Text), ct)
                    ).ToHttpResult()
            )
            .RequireAuthorization(Policies.Student)
            .WithMaxRequestBodySize(64 * 1024)
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("SubmitAssignment")
            .WithSummary(
                "Học viên nộp (hoặc nộp lại) bài làm text ≤ 8000 ký tự trước hạn khi chưa chấm xong; nộp lại thay bài cũ và"
                    + " xoá điểm AI cũ. Sau hạn → 409 assignment.past_due; đã chấm cuối → 409 assignment.already_graded;"
                    + " song song với thao tác khác → 409 assignment.concurrency_conflict. Cộng XP và báo gia sư."
            )
            .Produces<AssignmentDto>()
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/{id:guid}/ai-grade",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new AiGradeAssignmentCommand(id), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.AiGeneratePolicy)
            .WithName("AiGradeAssignment")
            .WithSummary(
                "AI chấm sơ bộ bài đã nộp (gia sư của bài hoặc học viên chủ bài): điểm 0-10 + nhận xét ngắn lưu vào aiScore/"
                    + "aiFeedback/aiGradedAt, KHÔNG đổi trạng thái. Điểm AI chỉ để tham khảo. Chưa nộp → 409"
                    + " assignment.not_submitted; đã chấm cuối → 409 assignment.already_graded; nội dung bị chặn → 400"
                    + " ai.content_blocked; hết hạn mức → 429 ai.quota_exceeded; AI tắt/ngoại tuyến → 503 ai.disabled/"
                    + "ai.unavailable và không lưu gì; JSON sai schema sau thử lại → 502 ai.invalid_output."
            )
            .Produces<AssignmentDto>()
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group
            .MapPost(
                "/{id:guid}/grade",
                async (
                    Guid id,
                    GradeAssignmentRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new GradeAssignmentCommand(id, request.Score, request.Feedback),
                            ct
                        )
                    ).ToHttpResult()
            )
            .RequireAuthorization(Policies.Tutor)
            .WithMaxRequestBodySize(16 * 1024)
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("GradeAssignment")
            .WithSummary(
                "Gia sư giao bài chốt điểm cuối (score 0-10, bước 0,5; feedback ≤ 2000 ký tự, tuỳ chọn) cho bài đã nộp → trạng"
                    + " thái Graded. Chưa nộp → 409 assignment.not_submitted; đã chấm → 409 assignment.already_graded."
                    + " Cộng XP cho học viên (theo điểm) và gia sư, báo học viên."
            )
            .Produces<AssignmentDto>()
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}
