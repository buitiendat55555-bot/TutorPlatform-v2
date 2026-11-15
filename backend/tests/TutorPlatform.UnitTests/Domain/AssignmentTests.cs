using TutorPlatform.Domain.Assignments;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

/// <summary>Bất biến của bài tập: giao (trạng thái lịch, độ dài, hạn), nộp (chủ, hạn, trạng thái), AI chấm, chấm cuối.</summary>
public class AssignmentTests
{
    private static readonly Guid TutorUserId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Due = Now.AddDays(3);

    private readonly Guid _studentId = Guid.CreateVersion7();

    private Booking PaidBooking() => NewPaidBooking(studentId: _studentId);

    private Assignment Open(Booking? booking = null) =>
        Assignment.Create(
            booking ?? PaidBooking(),
            TutorUserId,
            "  Bài 1  ",
            "  Giải phương trình  ",
            Due,
            Now
        );

    private Assignment Submitted(string text = "Đáp án của em")
    {
        var assignment = Open();
        assignment.Submit(_studentId, text, Now.AddDays(1));
        return assignment;
    }

    private static string CodeOf(Action action) => Should.Throw<DomainException>(action).Code;

    // ---------- Giao bài ----------

    [Fact]
    public void Create_PaidBooking_StoresBothPartiesAndTrimsText()
    {
        var booking = PaidBooking();

        var a = Open(booking);

        a.BookingId.ShouldBe(booking.Id);
        a.TutorProfileId.ShouldBe(booking.TutorProfileId);
        a.TutorUserId.ShouldBe(TutorUserId);
        a.StudentId.ShouldBe(_studentId);
        a.Title.ShouldBe("Bài 1");
        a.Instructions.ShouldBe("Giải phương trình");
        a.DueAt.ShouldBe(Due.ToUniversalTime());
        a.Status.ShouldBe(AssignmentStatus.Open);
        a.CreatedAt.ShouldBe(Now.ToUniversalTime());
        a.SubmissionText.ShouldBeNull();
        a.AiScore.ShouldBeNull();
        a.FinalScore.ShouldBeNull();
    }

    [Theory]
    [InlineData(BookingStatus.Pending)]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Completed)]
    public void Create_ActiveBookingStatuses_Allowed(BookingStatus status)
    {
        var booking = PaidBooking();
        if (status >= BookingStatus.Confirmed)
        {
            booking.Confirm(Now);
        }

        if (status == BookingStatus.Completed)
        {
            var session = booking.Sessions.Single();
            booking.CompleteSession(session.Id, session.EndsAt);
        }

        booking.Status.ShouldBe(status);
        Open(booking).Status.ShouldBe(AssignmentStatus.Open);
    }

    [Fact]
    public void Create_AwaitingPaymentBooking_Throws()
    {
        var booking = NewBooking(studentId: _studentId);

        CodeOf(() => Open(booking)).ShouldBe("assignment.booking_not_active");
    }

    [Fact]
    public void Create_RejectedAndCancelledBooking_Throws()
    {
        var rejected = PaidBooking();
        rejected.Reject("bận");
        var cancelled = PaidBooking();
        cancelled.Cancel(BookingParty.Student, null, Now, BookingPolicy.Default);

        CodeOf(() => Open(rejected)).ShouldBe("assignment.booking_not_active");
        CodeOf(() => Open(cancelled)).ShouldBe("assignment.booking_not_active");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Create_EmptyTitle_Throws(string? title) =>
        CodeOf(() => Assignment.Create(PaidBooking(), TutorUserId, title, "đề", Due, Now))
            .ShouldBe("assignment.invalid_title");

    [Fact]
    public void Create_TitleAndInstructionsLimits()
    {
        Assignment
            .Create(
                PaidBooking(),
                TutorUserId,
                new string('a', Assignment.TitleMaxLength),
                new string('b', Assignment.InstructionsMaxLength),
                Due,
                Now
            )
            .Status.ShouldBe(AssignmentStatus.Open);

        CodeOf(() =>
                Assignment.Create(
                    PaidBooking(),
                    TutorUserId,
                    new string('a', Assignment.TitleMaxLength + 1),
                    "đề",
                    Due,
                    Now
                )
            )
            .ShouldBe("assignment.invalid_title");
        CodeOf(() =>
                Assignment.Create(
                    PaidBooking(),
                    TutorUserId,
                    "Bài",
                    new string('b', Assignment.InstructionsMaxLength + 1),
                    Due,
                    Now
                )
            )
            .ShouldBe("assignment.invalid_instructions");
        CodeOf(() => Assignment.Create(PaidBooking(), TutorUserId, "Bài", " ", Due, Now))
            .ShouldBe("assignment.invalid_instructions");
    }

    [Fact]
    public void Create_DueInThePastOrNow_Throws()
    {
        CodeOf(() => Assignment.Create(PaidBooking(), TutorUserId, "Bài", "đề", Now, Now))
            .ShouldBe("assignment.invalid_due_date");
        CodeOf(() =>
                Assignment.Create(PaidBooking(), TutorUserId, "Bài", "đề", Now.AddMinutes(-1), Now)
            )
            .ShouldBe("assignment.invalid_due_date");
    }

    // ---------- Nộp bài ----------

    [Fact]
    public void Submit_ByStudent_MovesToSubmitted()
    {
        var a = Open();

        a.Submit(_studentId, "  Bài làm  ", Now.AddDays(1));

        a.Status.ShouldBe(AssignmentStatus.Submitted);
        a.SubmissionText.ShouldBe("Bài làm");
        a.SubmittedAt.ShouldBe(Now.AddDays(1).ToUniversalTime());
    }

    [Fact]
    public void Submit_ByOtherUser_ThrowsNotOwner()
    {
        var a = Open();

        CodeOf(() => a.Submit(Guid.CreateVersion7(), "x", Now.AddDays(1)))
            .ShouldBe("assignment.not_owner");
        CodeOf(() => a.Submit(TutorUserId, "x", Now.AddDays(1))).ShouldBe("assignment.not_owner");
    }

    [Fact]
    public void Submit_AtDueTimeAllowed_AfterDueThrowsPastDue()
    {
        Open().Submit(_studentId, "đúng hạn", Due);
        var late = Open();

        CodeOf(() => late.Submit(_studentId, "trễ", Due.AddSeconds(1)))
            .ShouldBe("assignment.past_due");
        late.Status.ShouldBe(AssignmentStatus.Open);
        late.SubmissionText.ShouldBeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Submit_EmptyText_Throws(string? text) =>
        CodeOf(() => Open().Submit(_studentId, text, Now.AddDays(1)))
            .ShouldBe("assignment.invalid_submission");

    [Fact]
    public void Submit_TooLong_Throws()
    {
        var a = Open();

        a.Submit(_studentId, new string('x', Assignment.SubmissionMaxLength), Now.AddDays(1));
        CodeOf(() =>
                a.Submit(
                    _studentId,
                    new string('x', Assignment.SubmissionMaxLength + 1),
                    Now.AddDays(1)
                )
            )
            .ShouldBe("assignment.invalid_submission");
    }

    [Fact]
    public void Submit_Again_ReplacesTextAndClearsStaleAiGrade()
    {
        var a = Submitted("bài cũ");
        a.RecordAiGrade(6m, "Tạm được", Now.AddDays(1));

        a.Submit(_studentId, "bài mới", Now.AddDays(2));

        a.Status.ShouldBe(AssignmentStatus.Submitted);
        a.SubmissionText.ShouldBe("bài mới");
        a.SubmittedAt.ShouldBe(Now.AddDays(2).ToUniversalTime());
        a.AiScore.ShouldBeNull();
        a.AiFeedback.ShouldBeNull();
        a.AiGradedAt.ShouldBeNull();
    }

    [Fact]
    public void Submit_AfterGraded_Throws()
    {
        var a = Submitted();
        a.Grade(TutorUserId, 8m, null, Now.AddDays(2));

        CodeOf(() => a.Submit(_studentId, "sửa lại", Now.AddDays(2)))
            .ShouldBe("assignment.already_graded");
        a.SubmissionText.ShouldBe("Đáp án của em");
    }

    // ---------- AI chấm sơ bộ ----------

    [Fact]
    public void RecordAiGrade_StoresScoreAndFeedback_WithoutChangingStatus()
    {
        var a = Submitted();

        a.RecordAiGrade(7.5m, "  Làm đúng hướng  ", Now.AddDays(1));

        a.Status.ShouldBe(AssignmentStatus.Submitted);
        a.AiScore.ShouldBe(7.5m);
        a.AiFeedback.ShouldBe("Làm đúng hướng");
        a.AiGradedAt.ShouldBe(Now.AddDays(1).ToUniversalTime());
        a.FinalScore.ShouldBeNull();
    }

    [Fact]
    public void RecordAiGrade_BeforeSubmit_Throws() =>
        CodeOf(() => Open().RecordAiGrade(5m, "x", Now)).ShouldBe("assignment.not_submitted");

    [Fact]
    public void RecordAiGrade_AfterGraded_Throws()
    {
        var a = Submitted();
        a.Grade(TutorUserId, 8m, null, Now.AddDays(2));

        CodeOf(() => a.RecordAiGrade(5m, "x", Now.AddDays(2)))
            .ShouldBe("assignment.already_graded");
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(10.5)]
    public void RecordAiGrade_ScoreOutOfRange_Throws(double score) =>
        CodeOf(() => Submitted().RecordAiGrade((decimal)score, "x", Now.AddDays(1)))
            .ShouldBe("assignment.invalid_score");

    [Fact]
    public void RecordAiGrade_EmptyOrTooLongFeedback_Throws()
    {
        var a = Submitted();

        CodeOf(() => a.RecordAiGrade(5m, " ", Now.AddDays(1)))
            .ShouldBe("assignment.invalid_feedback");
        CodeOf(() => a.RecordAiGrade(5m, new string('x', Assignment.FeedbackMaxLength + 1), Now))
            .ShouldBe("assignment.invalid_feedback");
        a.AiScore.ShouldBeNull();
    }

    // ---------- Chấm cuối ----------

    [Fact]
    public void Grade_ByOwnerTutor_SetsFinalScoreAndStatus()
    {
        var a = Submitted();

        a.Grade(TutorUserId, 8.5m, "  Tốt  ", Now.AddDays(2));

        a.Status.ShouldBe(AssignmentStatus.Graded);
        a.FinalScore.ShouldBe(8.5m);
        a.TutorFeedback.ShouldBe("Tốt");
        a.GradedAt.ShouldBe(Now.AddDays(2).ToUniversalTime());
    }

    [Fact]
    public void Grade_WithoutFeedback_IsAllowed()
    {
        var a = Submitted();

        a.Grade(TutorUserId, 0m, null, Now.AddDays(2));

        a.FinalScore.ShouldBe(0m);
        a.TutorFeedback.ShouldBeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.5)]
    [InlineData(7)]
    [InlineData(10)]
    public void Grade_ValidScores_Accepted(double score) =>
        Submitted().Grade(TutorUserId, (decimal)score, null, Now.AddDays(2));

    [Theory]
    [InlineData(-0.5)]
    [InlineData(10.5)]
    [InlineData(7.3)]
    [InlineData(0.25)]
    public void Grade_InvalidScores_Throw(double score)
    {
        var a = Submitted();

        CodeOf(() => a.Grade(TutorUserId, (decimal)score, null, Now.AddDays(2)))
            .ShouldBe("assignment.invalid_score");
        a.Status.ShouldBe(AssignmentStatus.Submitted);
        a.FinalScore.ShouldBeNull();
    }

    [Fact]
    public void Grade_BeforeSubmit_Throws() =>
        CodeOf(() => Open().Grade(TutorUserId, 5m, null, Now)).ShouldBe("assignment.not_submitted");

    [Fact]
    public void Grade_ByOtherTutor_ThrowsNotOwner() =>
        CodeOf(() => Submitted().Grade(Guid.CreateVersion7(), 5m, null, Now.AddDays(2)))
            .ShouldBe("assignment.not_owner");

    [Fact]
    public void Grade_Twice_Throws()
    {
        var a = Submitted();
        a.Grade(TutorUserId, 8m, null, Now.AddDays(2));

        CodeOf(() => a.Grade(TutorUserId, 9m, null, Now.AddDays(3)))
            .ShouldBe("assignment.already_graded");
        a.FinalScore.ShouldBe(8m);
    }

    [Fact]
    public void Grade_TooLongFeedback_Throws() =>
        CodeOf(() =>
                Submitted()
                    .Grade(
                        TutorUserId,
                        5m,
                        new string('x', Assignment.FeedbackMaxLength + 1),
                        Now.AddDays(2)
                    )
            )
            .ShouldBe("assignment.invalid_feedback");
}
