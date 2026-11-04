using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Admin.Tutors;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Tutors.Certificates;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary><c>/api/admin/tutors</c>: admin xem, tải bằng cấp, duyệt/từ chối hồ sơ gia sư.</summary>
public sealed class AdminTutorEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/tutors")
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        group
            .MapGet(
                "",
                async (
                    TutorStatus? status,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListTutorProfilesQuery(
                                status,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminListTutors")
            .WithSummary(
                "Hồ sơ gia sư, cũ nhất trước; lọc theo trạng thái (Pending/Approved/Rejected), pageSize tối đa 100."
            )
            .Produces<PagedResult<AdminTutorSummaryDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetTutorProfileDetailQuery(id), ct)).ToHttpResult()
            )
            .WithName("AdminGetTutor")
            .WithSummary("Chi tiết hồ sơ gia sư (kèm bằng cấp, môn dạy, lịch rảnh, họ tên/email).")
            .Produces<AdminTutorDetailDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapGet(
                "/{id:guid}/certificates/{certId:guid}/file",
                async (Guid id, Guid certId, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new GetTutorCertificateFileQuery(id, certId), ct)
                    ).ToFileResult()
            )
            .WithName("AdminDownloadTutorCertificate")
            .WithSummary("Tải file bằng cấp của hồ sơ (attachment).")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPost(
                "/{id:guid}/approve",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new ApproveTutorProfileCommand(id), ct)).ToHttpResult()
            )
            .WithName("AdminApproveTutor")
            .WithSummary("Duyệt hồ sơ đang chờ (trạng thái khác → 409 tutor.invalid_status).")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group
            .MapPost(
                "/{id:guid}/reject",
                async (
                    Guid id,
                    RejectTutorProfileRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new RejectTutorProfileCommand(id, request.Reason), ct)
                    ).ToHttpResult()
            )
            .WithName("AdminRejectTutor")
            .WithSummary(
                "Từ chối hồ sơ đang chờ, bắt buộc lý do (trạng thái khác → 409 tutor.invalid_status)."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
