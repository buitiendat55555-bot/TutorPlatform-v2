using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Tutors.Certificates;

namespace TutorPlatform.Api.Infrastructure;

public static class FileResultExtensions
{
    /// <summary>
    /// File riêng tư → luôn tải về (<c>Content-Disposition: attachment</c>, không hiển thị inline trong trình duyệt),
    /// Content-Type là loại đã nhận diện bằng magic bytes lúc tải lên; header <c>nosniff</c> do
    /// <see cref="SecurityHeaders"/> gắn cho mọi response. Luồng được đóng sau khi ghi xong.
    /// </summary>
    public static IResult ToFileResult(this Result<CertificateFile> result) =>
        result.ToHttpResult(file =>
            TypedResults.File(
                file.Content,
                file.ContentType,
                fileDownloadName: file.FileName,
                enableRangeProcessing: false
            )
        );
}
