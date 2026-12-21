using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.GroupClasses;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>Body tạo lớp nhóm.</summary>
public sealed record CreateGroupClassRequest(
    string? Title,
    string? Description,
    Guid SubjectId,
    DateTimeOffset StartsAt,
    int DurationMinutes,
    int Capacity,
    decimal PricePerStudent
);

/// <summary>
/// Buổi học nhóm (Đợt 3, ADR 0023): gia sư mở lớp 2–4 học viên, học viên đặt/huỷ chỗ; phòng học là
/// <c>/api/classroom/sessions/{groupClassId}</c> + hub <c>/hubs/classroom</c> như buổi 1-1. Quyền sở hữu kiểm ở handler
/// (huỷ lớp: chỉ gia sư của lớp, người khác → 404; danh sách học viên chỉ gia sư của lớp thấy).
/// </summary>
public sealed class GroupClassEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/group-classes";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath)
            .WithTags("GroupClasses")
            .RequireAuthorization(Policies.GroupClassUser);

        group
            .MapGet(
                "",
                async (
                    Guid? subjectId,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListGroupClassesQuery(
                                subjectId,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("ListGroupClasses")
            .WithSummary(
                "Lớp học nhóm sắp diễn ra còn mở, sớm nhất trước; lọc subjectId; phân trang ?page=&pageSize=."
            )
            .Produces<PagedResult<GroupClassDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/mine",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new MyGroupClassesQuery(), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("ListMyGroupClasses")
            .WithSummary(
                "Lớp nhóm của tôi (gia sư: lớp mình mở; học viên: lớp đang giữ chỗ), từ 1 ngày trước trở đi, tối đa 50."
            )
            .Produces<IReadOnlyList<GroupClassDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetGroupClassQuery(id), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("GetGroupClass")
            .WithSummary(
                "Chi tiết lớp nhóm; danh sách học viên (students) chỉ gia sư của lớp thấy, người khác nhận mảng rỗng."
            )
            .Produces<GroupClassDto>()
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "",
                async (CreateGroupClassRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new CreateGroupClassCommand(
                                request.Title,
                                request.Description,
                                request.SubjectId,
                                request.StartsAt,
                                request.DurationMinutes,
                                request.Capacity,
                                request.PricePerStudent
                            ),
                            ct
                        )
                    ).ToHttpResult(dto => TypedResults.Created($"{GroupPath}/{dto.Id}", dto))
            )
            .RequireAuthorization(Policies.Tutor)
            .WithMaxRequestBodySize(16 * 1024)
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("CreateGroupClass")
            .WithSummary(
                "Gia sư (hồ sơ đã duyệt, dạy môn này) mở lớp nhóm: title ≤ 120, description ≤ 1000, startsAt ở tương lai,"
                    + " durationMinutes 30–180, capacity 2–4, pricePerStudent 0–5.000.000 VND (chỉ hiển thị, chưa thu"
                    + " tiền). Trùng giờ với buổi 1-1 hoặc lớp nhóm khác của mình → 409 group_class.slot_taken."
            )
            .Produces<GroupClassDto>(StatusCodes.Status201Created)
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/{id:guid}/enroll",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new EnrollGroupClassCommand(id), ct)).ToHttpResult()
            )
            .RequireAuthorization(Policies.Student)
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("EnrollGroupClass")
            .WithSummary(
                "Học viên đặt chỗ: lớp mở, chưa bắt đầu, còn chỗ, không trùng giờ buổi khác của mình. Lỗi 409:"
                    + " group_class.full | closed | started | already_enrolled | student_conflict; tranh chỗ cuối"
                    + " cùng song song → 409 concurrency."
            )
            .Produces<GroupClassDto>()
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapDelete(
                "/{id:guid}/enroll",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new LeaveGroupClassCommand(id), ct)).ToHttpResult()
            )
            .RequireAuthorization(Policies.Student)
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("LeaveGroupClass")
            .WithSummary(
                "Học viên huỷ chỗ trước giờ bắt đầu (đã bắt đầu → 409 group_class.started; không có chỗ → 404)."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/{id:guid}/cancel",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new CancelGroupClassCommand(id), ct)).ToHttpResult()
            )
            .RequireAuthorization(Policies.Tutor)
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("CancelGroupClass")
            .WithSummary(
                "Gia sư của lớp huỷ lớp trước giờ kết thúc; học viên đang giữ chỗ nhận thông báo GroupClassCancelled."
                    + " Không phải lớp của mình → 404; đã huỷ/kết thúc → 409 group_class.closed."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}
