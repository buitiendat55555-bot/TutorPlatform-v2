using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using TutorPlatform.Api.Resources;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Giới hạn kích thước body theo endpoint. Endpoint khai báo bằng metadata <see cref="RequestSizeLimitAttribute"/>
/// (<see cref="IRequestSizeLimitMetadata"/>) — routing của ASP.NET Core áp giá trị đó vào
/// <c>IHttpMaxRequestBodySizeFeature</c> của Kestrel (chặn cả body chunked khi đọc). Middleware này bổ sung: từ chối
/// sớm bằng <c>Content-Length</c> với 413 ProblemDetails, không phụ thuộc server (TestServer không có feature đó).
/// </summary>
public static class RequestBodyLimit
{
    /// <summary>Nhóm <c>/api/auth</c> chỉ nhận JSON nhỏ.</summary>
    public const long AuthMaxBodyBytes = 64 * 1024;

    /// <summary>Upload bằng cấp: file tối đa 5 MB + phần đầu multipart (ranh giới, header, tiêu đề).</summary>
    public const long CertificateUploadMaxBodyBytes =
        TutorPlatform.Domain.Tutors.TutorCertificate.MaxFileSizeBytes + (64 * 1024);

    /// <summary>Upload ảnh đại diện: ảnh tối đa 2 MB + phần đầu multipart.</summary>
    public const long AvatarUploadMaxBodyBytes =
        TutorPlatform.Application.Users.Avatar.AvatarSignature.MaxBytes + (64 * 1024);

    /// <summary>Upload đính kèm chat: tệp tối đa 10 MB + phần đầu multipart.</summary>
    public const long ChatAttachmentUploadMaxBodyBytes =
        TutorPlatform.Domain.Chat.ChatAttachment.MaxFileSizeBytes + (64 * 1024);

    /// <summary>Ghi âm câu hỏi (WAV 16 kHz mono PCM16 tối đa 60 giây, 2,5 MB) + phần đầu multipart.</summary>
    public const long AiTranscriptionMaxBodyBytes = 2_500_000 + (64 * 1024);

    /// <summary>Ảnh đề bài (Đợt 4): 6 MB ảnh + phần bao multipart.</summary>
    public const long AiHomeworkImageMaxBodyBytes = (6L * 1024 * 1024) + (64 * 1024);

    /// <summary>Upload tài liệu học cho trợ giảng: tệp tối đa 10 MB + phần đầu multipart.</summary>
    public const long AiDocumentUploadMaxBodyBytes = (10L * 1024 * 1024) + (64 * 1024);

    public static TBuilder WithMaxRequestBodySize<TBuilder>(this TBuilder builder, long maxBytes)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new RequestSizeLimitAttribute(maxBytes));

    /// <summary>Đặt SAU <c>UseRouting</c> (cần endpoint đã chọn để đọc metadata).</summary>
    public static IApplicationBuilder UseRequestBodyLimit(this IApplicationBuilder app) =>
        app.Use(
            async (context, next) =>
            {
                var limit = context
                    .GetEndpoint()
                    ?.Metadata.GetMetadata<IRequestSizeLimitMetadata>()
                    ?.MaxRequestBodySize;
                if (limit is { } max && context.Request.ContentLength > max)
                {
                    context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    var problems =
                        context.RequestServices.GetRequiredService<IProblemDetailsService>();
                    await problems.WriteAsync(
                        new ProblemDetailsContext
                        {
                            HttpContext = context,
                            ProblemDetails = new ProblemDetails
                            {
                                Status = StatusCodes.Status413PayloadTooLarge,
                                Detail = ApiMessages.RequestTooLarge,
                                Extensions =
                                {
                                    [ResultExtensions.CodeExtension] = "request_too_large",
                                },
                            },
                        }
                    );
                    return;
                }

                await next(context);
            }
        );
}
