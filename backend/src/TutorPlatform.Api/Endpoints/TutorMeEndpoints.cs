using Mediator;
using Microsoft.AspNetCore.Mvc;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Tutors.Availability;
using TutorPlatform.Application.Tutors.Certificates;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Tutors.Profile;
using TutorPlatform.Application.Tutors.Subjects;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// <c>/api/tutors/me</c>: gia sư tự quản lý hồ sơ, môn dạy, lịch rảnh, bằng cấp. Mọi thao tác lấy người dùng từ claim
/// của access token — không nhận id hồ sơ từ client.
/// </summary>
public sealed class TutorMeEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/tutors/me";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath)
            .WithTags("Tutor self-service")
            .RequireAuthorization(Policies.Tutor);

        group
            .MapGet(
                "/profile",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetMyTutorProfileQuery(), ct)).ToHttpResult()
            )
            .WithName("GetMyTutorProfile")
            .WithSummary(
                "Hồ sơ gia sư của tôi (kèm trạng thái duyệt, môn dạy, bằng cấp); chưa tạo → 404."
            )
            .Produces<MyTutorProfileDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPut(
                "/profile",
                async (UpsertMyTutorProfileCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult(result =>
                        result.Created
                            ? TypedResults.Created(GroupPath + "/profile", result.Profile)
                            : TypedResults.Ok(result.Profile)
                    )
            )
            .WithName("UpsertMyTutorProfile")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary(
                "Tạo (201, chờ duyệt) hoặc cập nhật (200) hồ sơ gia sư. Hồ sơ bị từ chối được sửa sẽ nộp lại chờ duyệt; "
                    + "video giới thiệu chỉ nhận URL https YouTube/Vimeo."
            )
            .Produces<MyTutorProfileDto>()
            .Produces<MyTutorProfileDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group
            .MapPut(
                "/subjects",
                async (SetMyTutorSubjectsCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult()
            )
            .WithName("SetMyTutorSubjects")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary(
                "Thay toàn bộ tập môn – cấp học (1–20 cặp, môn đang hoạt động, cấp học tồn tại)."
            )
            .Produces<IReadOnlyList<TutorSubjectDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapGet(
                "/availability",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetMyAvailabilityQuery(), ct)).ToHttpResult()
            )
            .WithName("GetMyAvailability")
            .WithSummary("Lịch rảnh hằng tuần (giờ Việt Nam).")
            .Produces<IReadOnlyList<AvailabilitySlotDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPut(
                "/availability",
                async (
                    ReplaceMyAvailabilityCommand command,
                    ISender sender,
                    CancellationToken ct
                ) => (await sender.Send(command, ct)).ToHttpResult()
            )
            .WithName("ReplaceMyAvailability")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary(
                "Thay toàn bộ lịch rảnh hằng tuần (tối đa 50 khung, bước 30 phút, không chồng lấn trong ngày; rỗng = tạm ngưng)."
            )
            .Produces<IReadOnlyList<AvailabilitySlotDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPost(
                "/certificates",
                async (
                    [FromForm] string? title,
                    IFormFile? file,
                    ISender sender,
                    CancellationToken ct
                ) =>
                {
                    await using var content = file?.OpenReadStream();
                    var result = await sender.Send(
                        new UploadTutorCertificateCommand(
                            title,
                            content,
                            file?.FileName,
                            file?.Length ?? 0
                        ),
                        ct
                    );
                    return result.ToHttpResult(certificate =>
                        TypedResults.Created(CertificateFilePath(certificate.Id), certificate)
                    );
                }
            )
            // API xác thực bằng Bearer token trong header, không dùng cookie → không có rủi ro CSRF; tắt kiểm tra
            // antiforgery mặc định của form binding (cần token antiforgery mà client API không có).
            .DisableAntiforgery()
            .WithMaxRequestBodySize(RequestBodyLimit.CertificateUploadMaxBodyBytes)
            .WithName("UploadMyCertificate")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary(
                "Tải lên bằng cấp (multipart: title, file). Chỉ PDF/JPEG/PNG (kiểm nội dung), ≤ 5 MB, tối đa 10 file."
            )
            .Produces<TutorCertificateDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

        group
            .MapDelete(
                "/certificates/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new DeleteTutorCertificateCommand(id), ct)).ToHttpResult()
            )
            .WithName("DeleteMyCertificate")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary("Gỡ bằng cấp của tôi và xoá file.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapGet(
                "/certificates/{id:guid}/file",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetMyCertificateFileQuery(id), ct)).ToFileResult()
            )
            .WithName("DownloadMyCertificate")
            .WithSummary("Tải file bằng cấp của tôi (attachment).")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    public static string CertificateFilePath(Guid id) => $"{GroupPath}/certificates/{id}/file";
}
