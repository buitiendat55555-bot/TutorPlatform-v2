using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Blog;

/// <summary>Lỗi nghiệp vụ của blog (<c>blog.*</c>).</summary>
public static class BlogErrors
{
    /// <summary>Không có bài (hoặc bài nháp với người xem công khai — không phân biệt để không lộ nháp).</summary>
    public static Error NotFound { get; } = Error.NotFound("blog.not_found", Messages.BlogNotFound);

    public static Error SlugTaken { get; } =
        Error.Conflict("blog.slug_taken", Messages.BlogSlugTaken);

    /// <summary>Vi phạm bất biến miền (<c>blog.invalid_*</c>) → 400 giữ mã và thông điệp của miền.</summary>
    public static Error FromDomain(DomainException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return Error.Validation(exception.Code, exception.Message);
    }
}
