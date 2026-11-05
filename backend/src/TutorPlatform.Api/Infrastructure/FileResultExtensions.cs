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
        result.ToHttpResult(file =>
            new SandboxedResult(
                TypedResults.File(
                    file.Content,
                    file.ContentType,
                    fileDownloadName: file.FileName,
                    enableRangeProcessing: false
                )
            )
        );

    /// <summary>Gắn <c>Content-Security-Policy: sandbox</c> rồi ghi kết quả bên trong.</summary>
    private sealed class SandboxedResult(IResult inner) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            httpContext.Response.Headers.ContentSecurityPolicy = "sandbox";
            return inner.ExecuteAsync(httpContext);
        }
    }
}
