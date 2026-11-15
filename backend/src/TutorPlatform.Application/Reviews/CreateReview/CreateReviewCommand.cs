using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Reviews;

namespace TutorPlatform.Application.Reviews.CreateReview;

/// <summary>Đánh giá vừa tạo (trả cho học viên).</summary>
public sealed record ReviewDto(
    Guid Id,
    Guid BookingId,
    Guid TutorId,
    int Rating,
    string? Comment,
    DateTimeOffset CreatedAt
);

/// <summary>Body của <c>POST /api/bookings/{id}/review</c>.</summary>
public sealed record CreateReviewRequest(int Rating, string? Comment);

/// <summary>
/// Học viên đánh giá gia sư sau buổi học (D8): booking phải của chính học viên (khác → 404), có ≥ 1 buổi đã hoàn thành
/// (400 <c>review.not_allowed</c>), mỗi booking một đánh giá (409 <c>review.already_exists</c>).
/// </summary>
public sealed record CreateReviewCommand(Guid BookingId, int Rating, string? Comment)
    : ICommand<Result<ReviewDto>>;

public sealed class CreateReviewCommandValidator : AbstractValidator<CreateReviewCommand>
{
    public CreateReviewCommandValidator()
    {
        RuleFor(x => x.Rating)
            .InclusiveBetween(Review.MinRating, Review.MaxRating)
            .WithMessage(
                TutorValidation.Format(
                    Messages.ReviewRatingInvalid,
                    Review.MinRating,
                    Review.MaxRating
                )
            );
        RuleFor(x => x.Comment)
            .Must(c => c is null || c.Trim().Length <= Review.CommentMaxLength)
            .WithMessage(
                TutorValidation.Format(Messages.ReviewCommentTooLong, Review.CommentMaxLength)
            );
    }
}

/// <summary>
/// Thêm đánh giá rồi tính lại <c>rating_average</c>/<c>review_count</c> của gia sư bằng aggregate trên bảng
/// <c>reviews</c> trong CÙNG giao dịch.
/// <para>
/// Race hai đánh giá song song cho hai booking khác nhau của cùng gia sư: nếu mỗi giao dịch chỉ đọc aggregate theo
/// snapshot của mình, bên commit sau có thể ghi đè điểm thiếu đánh giá của bên kia. Vì vậy dòng gia sư bị khoá
/// (<see cref="ITutorProfileRepository.GetForRatingUpdateAsync"/>) TRƯỚC khi thêm đánh giá: giao dịch thứ hai chờ tới
/// khi giao dịch thứ nhất commit, và câu aggregate của nó (câu lệnh mới, READ COMMITTED → snapshot mới) thấy cả đánh
/// giá vừa commit. Đơn giản hơn concurrency token + thử lại, không cần SQL UPDATE viết tay.
/// </para>
/// </summary>
public sealed class CreateReviewCommandHandler(
    IBookingRepository bookings,
    ITutorProfileRepository tutors,
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IGamificationService gamification
) : ICommandHandler<CreateReviewCommand, Result<ReviewDto>>
{
    public async ValueTask<Result<ReviewDto>> Handle(
        CreateReviewCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var booking = await bookings.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null || booking.StudentId != userId)
        {
            return BookingErrors.NotFound;
        }

        if (!booking.CanBeReviewed)
        {
            return ReviewErrors.NotAllowed;
        }

        if (
            await executor.AnyAsync(
                db.Reviews.Where(r => r.BookingId == booking.Id),
                cancellationToken
            )
        )
        {
            return ReviewErrors.AlreadyExists;
        }

        Review review;
        try
        {
            review = Review.Create(booking, userId, command.Rating, command.Comment);
        }
        catch (DomainException ex)
        {
            return ex.Code == "review.not_allowed"
                ? ReviewErrors.NotAllowed
                : Error.Validation(ex.Code, ex.Message);
        }

        return await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var tutor = await tutors.GetForRatingUpdateAsync(booking.TutorProfileId, ct);
                if (tutor is null)
                {
                    return Result<ReviewDto>.Failure(TutorErrors.NotFound);
                }

                db.Add(review);
                try
                {
                    await db.SaveChangesAsync(ct);
                }
                catch (UniqueConstraintViolationException)
                {
                    // Hai request song song cho cùng booking: unique reviews.booking_id chặn bên đến sau.
                    return Result<ReviewDto>.Failure(ReviewErrors.AlreadyExists);
                }

                var stats = await executor.FirstOrDefaultAsync(
                    db.Reviews.Where(r => r.TutorProfileId == tutor.Id)
                        .GroupBy(r => r.TutorProfileId)
                        .Select(g => new RatingStats(g.Count(), g.Average(r => (decimal)r.Rating))),
                    ct
                );
                tutor.ApplyRating(stats?.Average ?? 0m, stats?.Count ?? 0);

                // Cùng giao dịch: XP + huy hiệu rollback cùng đánh giá; lần lưu dưới đây ghi cả thông báo huy hiệu.
                await gamification.AwardAsync(userId, XpKind.ReviewGiven, review.Id, ct);
                await db.SaveChangesAsync(ct);

                return Result<ReviewDto>.Success(
                    new ReviewDto(
                        review.Id,
                        review.BookingId,
                        review.TutorProfileId,
                        review.Rating,
                        review.Comment,
                        review.CreatedAt
                    )
                );
            },
            cancellationToken
        );
    }

    private sealed record RatingStats(int Count, decimal Average);
}
