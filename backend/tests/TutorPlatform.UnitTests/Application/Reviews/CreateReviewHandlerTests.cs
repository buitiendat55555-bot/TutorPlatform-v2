using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Reviews.CreateReview;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.UnitTests.Application.Auth;
using TutorPlatform.UnitTests.Application.Bookings;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Reviews;

/// <summary>
/// Đánh giá sau buổi học (D8): quyền sở hữu (404), điều kiện có buổi hoàn thành (400), một đánh giá/booking (409, kể
/// cả race qua unique), điểm trung bình tính lại từ aggregate trong cùng giao dịch, dòng gia sư khoá trước khi ghi.
/// </summary>
public class CreateReviewHandlerTests
{
    private readonly BookingTestContext _ctx = new();
    private readonly PassThroughUnitOfWork _uow = new();
    private readonly TutorProfile _tutor;
    private readonly Guid _studentId;

    public CreateReviewHandlerTests()
    {
        _tutor = _ctx.AddTutor("Gia sư chủ");
        _studentId = _ctx.NewUser("Học viên chủ");
        _ctx.TutorRepository.GetForRatingUpdateAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _uow.Observe("lock");
                return _ctx.Profiles.Find(p => p.Id == ci.Arg<Guid>());
            });
        _ctx.Db.When(d => d.Add(Arg.Any<Review>())).Do(_ => _uow.Observe("add"));
        _ctx.SignInAs(_studentId, BookingTestContext.StudentRole);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private CreateReviewCommandHandler Handler() =>
        new(
            _ctx.BookingRepository,
            _ctx.TutorRepository,
            _ctx.Db,
            _ctx.Executor,
            _uow,
            _ctx.CurrentUser,
            _ctx.Gamification
        );

    private Task<Result<ReviewDto>> ReviewAsync(
        Booking booking,
        int rating = 5,
        string? comment = "Rất hay"
    ) => Handler().Handle(new CreateReviewCommand(booking.Id, rating, comment), Ct).AsTask();

    /// <summary>Booking đã xác nhận, buổi đầu đã học xong.</summary>
    private Booking CompletedBooking(Guid? studentId = null, DateTimeOffset? start = null)
    {
        var booking = _ctx.AddBooking(_tutor, studentId ?? _studentId, start);
        booking.Confirm(Now);
        var session = booking.Sessions.OrderBy(s => s.StartsAt).First();
        booking.CompleteSession(session.Id, session.EndsAt.AddMinutes(1));
        return booking;
    }

    [Fact]
    public async Task Review_CompletedBooking_CreatesReview_AndRecalculatesRatingInTransaction()
    {
        var booking = CompletedBooking();

        var result = await ReviewAsync(booking, 4, "  Dạy dễ hiểu  ");

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        result.Value.Rating.ShouldBe(4);
        result.Value.Comment.ShouldBe("Dạy dễ hiểu");
        result.Value.BookingId.ShouldBe(booking.Id);
        result.Value.TutorId.ShouldBe(_tutor.Id);
        _ctx.Reviews.ShouldHaveSingleItem().StudentId.ShouldBe(_studentId);
        _tutor.RatingAverage.ShouldBe(4m);
        _tutor.ReviewCount.ShouldBe(1);
        _uow.ShouldHaveRunInTransaction("lock", "add");
        await _ctx.Db.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Review_SeveralBookings_AverageFromAllReviews_RoundedTo2Digits()
    {
        var first = CompletedBooking();
        var second = CompletedBooking(start: NextMonday18.AddDays(7));
        var third = CompletedBooking(_ctx.NewUser("Học viên khác"), NextMonday18.AddDays(14));

        (await ReviewAsync(first, 5)).IsSuccess.ShouldBeTrue();
        (await ReviewAsync(second, 4)).IsSuccess.ShouldBeTrue();
        _ctx.SignInAs(third.StudentId, BookingTestContext.StudentRole);
        (await ReviewAsync(third, 4)).IsSuccess.ShouldBeTrue();

        // (5 + 4 + 4) / 3 = 4,333… → 4,33.
        _tutor.RatingAverage.ShouldBe(4.33m);
        _tutor.ReviewCount.ShouldBe(3);
    }

    [Fact]
    public async Task Review_OtherStudentsBooking_ReturnsNotFound()
    {
        var booking = CompletedBooking(_ctx.NewUser("Người khác"));

        var result = await ReviewAsync(booking);

        result.Error!.Code.ShouldBe("booking.not_found");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        _ctx.Reviews.ShouldBeEmpty();
    }

    [Fact]
    public async Task Review_UnknownBooking_ReturnsNotFound()
    {
        var result = await Handler()
            .Handle(new CreateReviewCommand(Guid.CreateVersion7(), 5, null), Ct);

        result.Error!.Code.ShouldBe("booking.not_found");
    }

    [Fact]
    public async Task Review_WithoutCompletedSession_ReturnsNotAllowed()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        booking.Confirm(Now);

        var result = await ReviewAsync(booking);

        result.Error!.Code.ShouldBe("review.not_allowed");
        result.Error.Type.ShouldBe(ErrorType.Validation);
        _uow.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task Review_OnlyNoShowSessions_ReturnsNotAllowed()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        booking.Confirm(Now);
        var session = booking.Sessions.Single();
        booking.MarkNoShow(session.Id, session.EndsAt.AddMinutes(1));

        var result = await ReviewAsync(booking);

        result.Error!.Code.ShouldBe("review.not_allowed");
    }

    [Fact]
    public async Task Review_Twice_ReturnsConflict()
    {
        var booking = CompletedBooking();
        (await ReviewAsync(booking)).IsSuccess.ShouldBeTrue();

        var result = await ReviewAsync(booking, 1);

        result.Error!.Code.ShouldBe("review.already_exists");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        _ctx.Reviews.ShouldHaveSingleItem().Rating.ShouldBe(5);
    }

    [Fact]
    public async Task Review_UniqueViolationOnSave_ReturnsConflict()
    {
        // Race: request song song đã chèn đánh giá sau bước kiểm trước.
        var booking = CompletedBooking();
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(
                new UniqueConstraintViolationException("ix_reviews_booking_id", "dup", null)
            );

        var result = await ReviewAsync(booking);

        result.Error!.Code.ShouldBe("review.already_exists");
        _tutor.ReviewCount.ShouldBe(0);
    }

    [Fact]
    public async Task Review_Unauthenticated_ReturnsUnauthorized()
    {
        var booking = CompletedBooking();
        _ctx.CurrentUserId = null;

        var result = await ReviewAsync(booking);

        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(6, false)]
    [InlineData(1, true)]
    [InlineData(5, true)]
    public void Validator_RatingMustBe1To5(int rating, bool valid)
    {
        var result = new CreateReviewCommandValidator().Validate(
            new CreateReviewCommand(Guid.NewGuid(), rating, "ok")
        );

        result.IsValid.ShouldBe(valid);
        if (!valid)
        {
            result.Errors.ShouldContain(e => e.PropertyName == "Rating");
        }
    }

    [Fact]
    public void Validator_CommentOver2000_IsInvalid()
    {
        var validator = new CreateReviewCommandValidator();

        validator
            .Validate(new CreateReviewCommand(Guid.NewGuid(), 5, new string('a', 2001)))
            .Errors.ShouldContain(e => e.PropertyName == "Comment");
        validator
            .Validate(new CreateReviewCommand(Guid.NewGuid(), 5, new string('a', 2000)))
            .IsValid.ShouldBeTrue();
    }
}
