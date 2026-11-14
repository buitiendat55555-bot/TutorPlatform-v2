using Microsoft.Net.Http.Headers;
using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Tutors.Certificates;

namespace TutorPlatform.Api.Infrastructure;

public static class FileResultExtensions
{
    /// <summary>
    /// File riêng tư → luôn tải về (<c>Content-Disposition: attachment</c>, không hiển thị inline trong trình duyệt),
    /// Content-Type là loại đã nhận diện bằng magic bytes lúc tải lên; header <c>nosniff</c> do
    /// <see cref="SecurityHeaders"/> gắn cho mọi response. Thêm <c>Content-Security-Policy: sandbox</c>: nếu trình duyệt
    /// vẫn mở file (vd. trình xem PDF nhúng), nội dung chạy trong origin rỗng, không script/form. Luồng được đóng sau khi
    /// ghi xong.
    /// </summary>
    public static IResult ToFileResult(this Result<CertificateFile> result) =>
        result.ToHttpResult(file => new SandboxedResult(
            TypedResults.File(
                file.Content,
                file.ContentType,
                fileDownloadName: file.FileName,
                enableRangeProcessing: false
            )
        ));

    /// <summary>
    /// Đính kèm chat (R4): ảnh hiển thị <c>inline</c> (thẻ img), tệp khác luôn <c>attachment</c>; mọi trường hợp kèm
    /// <c>Content-Security-Policy: sandbox</c> và <c>nosniff</c> (từ <see cref="SecurityHeaders"/>). Content-Type là loại đã
    /// nhận diện bằng nội dung lúc tải lên; tên tệp mã hoá theo RFC 6266 (<c>filename*</c>).
    /// </summary>
    public static IResult ToFileResult(this Result<ChatAttachmentFile> result) =>
        result.ToHttpResult(file =>
        {
            var disposition = new ContentDispositionHeaderValue(
                file.IsImage ? "inline" : "attachment"
            );
            disposition.SetHttpFileName(file.FileName);
            return new SandboxedResult(
                TypedResults.File(file.Content, file.ContentType, enableRangeProcessing: false),
                disposition.ToString()
            );
        });

    /// <summary>Tài liệu học của trợ giảng: luôn <c>attachment</c>, kèm sandbox + nosniff; tên tệp mã hoá theo RFC 6266.</summary>
    public static IResult ToFileResult(
        this Result<TutorPlatform.Application.Ai.Documents.DocumentFile> result
    ) =>
        result.ToHttpResult(file =>
        {
            var disposition = new ContentDispositionHeaderValue("attachment");
            disposition.SetHttpFileName(file.FileName);
            return new SandboxedResult(
                TypedResults.File(file.Content, file.ContentType, enableRangeProcessing: false),
                disposition.ToString()
            );
        });

    /// <summary>
    /// Ảnh đại diện: hiển thị <c>inline</c> (thẻ img), Content-Type là loại đã nhận diện bằng magic bytes lúc tải lên, kèm
    /// sandbox + nosniff. URL có tham số <c>v</c> (đổi ảnh ⇒ URL đổi) nên cho cache riêng 1 giờ ở trình duyệt.
    /// </summary>
    public static IResult ToFileResult(
        this Result<TutorPlatform.Application.Users.Avatar.AvatarFile> result
    ) =>
        result.ToHttpResult(file => new SandboxedResult(
            TypedResults.File(file.Content, file.ContentType, enableRangeProcessing: false),
            contentDisposition: "inline",
            cacheControl: "private, max-age=3600"
        ));

    /// <summary>Gắn <c>Content-Security-Policy: sandbox</c> (và Content-Disposition nếu có) rồi ghi kết quả bên trong.</summary>
    private sealed class SandboxedResult(
        IResult inner,
        string? contentDisposition = null,
        string? cacheControl = null
    ) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            httpContext.Response.Headers.ContentSecurityPolicy = "sandbox";
            if (cacheControl is not null)
            {
                httpContext.Response.Headers.CacheControl = cacheControl;
            }

            if (contentDisposition is not null)
            {
                httpContext.Response.Headers.ContentDisposition = contentDisposition;
            }

            return inner.ExecuteAsync(httpContext);
        }
    }
}
