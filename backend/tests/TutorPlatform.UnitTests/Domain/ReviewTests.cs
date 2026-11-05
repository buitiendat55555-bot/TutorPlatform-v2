using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Reviews;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

public class ReviewTests
{
    private static readonly Guid StudentId = Guid.CreateVersion7();

    private static Booking CompletedBooking()
    {
        var booking = NewPaidBooking(studentId: StudentId);
        booking.Confirm(Now);
        var session = booking.Sessions.Single();
        booking.CompleteSession(session.Id, session.EndsAt);
        return booking;
    }

    [Fact]
    public void Create_AfterCompletedSession_IsStored()
    {
        var booking = CompletedBooking();

        var review = Review.Create(booking, StudentId, 5, "  Dạy dễ hiểu  ");

        review.BookingId.ShouldBe(booking.Id);
        review.StudentId.ShouldBe(StudentId);
        review.TutorProfileId.ShouldBe(booking.TutorProfileId);
        review.Rating.ShouldBe(5);
        review.Comment.ShouldBe("Dạy dễ hiểu");
    }

    [Fact]
    public void Create_EmptyComment_IsNull()
    {
        Review.Create(CompletedBooking(), StudentId, 4, " ").Comment.ShouldBeNull();
    }

    [Fact]
    public void Create_NoCompletedSession_Throws()
    {
        var booking = NewPaidBooking(studentId: StudentId);
        booking.Confirm(Now);

        Should
            .Throw<DomainException>(() => Review.Create(booking, StudentId, 5, null))
            .Code.ShouldBe("review.not_allowed");
    }

    [Fact]
    public void Create_OtherStudent_Throws()
    {
        Should
            .Throw<DomainException>(() =>
                Review.Create(CompletedBooking(), Guid.CreateVersion7(), 5, null)
            )
            .Code.ShouldBe("review.not_owner");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Create_RatingOutOfRange_Throws(int rating)
    {
        Should
            .Throw<DomainException>(() =>
                Review.Create(CompletedBooking(), StudentId, rating, null)
            )
            .Code.ShouldBe("review.invalid_rating");
    }

    [Fact]
    public void Create_CommentTooLong_Throws()
    {
        Should
            .Throw<DomainException>(() =>
                Review.Create(CompletedBooking(), StudentId, 5, new string('a', 2001))
            )
            .Code.ShouldBe("review.invalid_comment");
    }
}
