using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Reviews;

/// <summary>Lỗi nghiệp vụ của module đánh giá (<c>review.*</c>).</summary>
public static class ReviewErrors
{
    /// <summary>Lịch đặt chưa có buổi nào hoàn thành (D8).</summary>
    public static Error NotAllowed { get; } =
        Error.Validation("review.not_allowed", Messages.ReviewNotAllowed);

    /// <summary>Lịch đặt đã có đánh giá (kiểm trước hoặc unique <c>reviews.booking_id</c> khi hai request song song).</summary>
    public static Error AlreadyExists { get; } =
        Error.Conflict("review.already_exists", Messages.ReviewAlreadyExists);
}
