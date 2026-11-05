using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Reviews;

/// <summary>
/// Đánh giá của học viên cho gia sư sau buổi học (D8): một đánh giá cho mỗi lịch đặt (unique <c>booking_id</c>), chỉ
/// khi lịch có ít nhất một buổi đã hoàn thành.
/// </summary>
public sealed class Review : AuditableEntity
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int CommentMaxLength = 2000;

    private Review() { }

    private Review(Guid bookingId, Guid studentId, Guid tutorProfileId, int rating, string? comment)
    {
        BookingId = bookingId;
        StudentId = studentId;
        TutorProfileId = tutorProfileId;
        Rating = rating;
        Comment = comment;
    }

    public Guid BookingId { get; private set; }

    /// <summary>Id tài khoản học viên (<c>users.id</c>).</summary>
    public Guid StudentId { get; private set; }

    public Guid TutorProfileId { get; private set; }

    /// <summary>Số sao 1–5.</summary>
    public int Rating { get; private set; }

    public string? Comment { get; private set; }

    public static Review Create(Booking booking, Guid studentId, int rating, string? comment)
    {
        ArgumentNullException.ThrowIfNull(booking);
        if (booking.StudentId != studentId)
        {
            throw new DomainException("review.not_owner", DomainMessages.ReviewNotOwner);
        }

        if (!booking.CanBeReviewed)
        {
            throw new DomainException("review.not_allowed", DomainMessages.ReviewNotAllowed);
        }

        if (rating is < MinRating or > MaxRating)
        {
            throw new DomainException(
                "review.invalid_rating",
                MessageFormat.Format(DomainMessages.ReviewInvalidRating, MinRating, MaxRating)
            );
        }

        var validComment = DomainGuard.OptionalText(
            comment,
            CommentMaxLength,
            "review.invalid_comment",
            MessageFormat.Format(DomainMessages.ReviewInvalidComment, CommentMaxLength)
        );

        return new Review(booking.Id, studentId, booking.TutorProfileId, rating, validComment);
    }
}
