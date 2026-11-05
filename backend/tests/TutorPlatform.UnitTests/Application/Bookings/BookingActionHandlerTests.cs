using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Bookings.Actions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Bookings;

/// <summary>Xác nhận / từ chối / huỷ / hoàn thành buổi: quyền sở hữu (404), trạng thái (409), chính sách (400).</summary>
public class BookingActionHandlerTests
{
    private readonly BookingTestContext _ctx = new();
    private readonly TutorProfile _tutor;
    private readonly Guid _studentId;
    private readonly Booking _booking;

    public BookingActionHandlerTests()
    {
        _tutor = _ctx.AddTutor("Gia sư chủ");
        _studentId = _ctx.NewUser("Học viên chủ");
        _booking = _ctx.AddBooking(_tutor, _studentId);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private void AsTutor() => _ctx.SignInAs(_tutor.UserId, BookingTestContext.TutorRole);

    private void AsStudent() => _ctx.SignInAs(_studentId, BookingTestContext.StudentRole);

    private Task<Result<BookingDto>> ConfirmAsync() =>
        new ConfirmBookingCommandHandler(_ctx.ActionContext())
            .Handle(new ConfirmBookingCommand(_booking.Id), Ct)
            .AsTask();

    private Task<Result<BookingDto>> CancelAsync(string? reason) =>
        new CancelBookingCommandHandler(_ctx.ActionContext())
            .Handle(new CancelBookingCommand(_booking.Id, reason), Ct)
            .AsTask();

    private Task<Result<BookingDto>> CompleteAsync(Guid sessionId) =>
        new CompleteBookingSessionCommandHandler(_ctx.ActionContext())
            .Handle(new CompleteBookingSessionCommand(_booking.Id, sessionId), Ct)
            .AsTask();

    // ---------- Xác nhận / từ chối ----------

    [Fact]
    public async Task Confirm_ByOwnerTutor_Confirms()
    {
        AsTutor();

        var result = await ConfirmAsync();

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        result.Value.Status.ShouldBe(BookingStatus.Confirmed);
        await _ctx.Db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_TutorAccountLocked_Returns409_BookingStaysPending()
    {
        AsTutor();
        var index = _ctx.DirectoryUsers.FindIndex(u => u.Id == _tutor.UserId);
        var old = _ctx.DirectoryUsers[index];
        _ctx.DirectoryUsers[index] = new DirectoryUser
        {
            Id = old.Id,
            FullName = old.FullName,
            Email = old.Email,
            IsDisabled = true,
        };

        var result = await ConfirmAsync();

        result.Error!.Code.ShouldBe("booking.tutor_not_available");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        _booking.Status.ShouldBe(BookingStatus.Pending);
        await _ctx.Db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_ByOtherTutor_ReturnsNotFound()
    {
        var other = _ctx.AddTutor("Gia sư khác");
        _ctx.SignInAs(other.UserId, BookingTestContext.TutorRole);

        var result = await ConfirmAsync();

        result.Error!.Code.ShouldBe("booking.not_found");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        _booking.Status.ShouldBe(BookingStatus.Pending);
    }

    [Fact]
    public async Task Confirm_ByStudentOfBooking_ReturnsNotFound()
    {
        AsStudent();

        (await ConfirmAsync()).Error!.Code.ShouldBe("booking.not_found");
    }

    [Fact]
    public async Task Confirm_UnknownBooking_ReturnsNotFound()
    {
        AsTutor();

        var result = await new ConfirmBookingCommandHandler(_ctx.ActionContext()).Handle(
            new ConfirmBookingCommand(Guid.CreateVersion7()),
            Ct
        );

        result.Error!.Code.ShouldBe("booking.not_found");
    }

    [Fact]
    public async Task Confirm_Twice_ReturnsConflict()
    {
        AsTutor();
        await ConfirmAsync();

        var result = await ConfirmAsync();

        result.Error!.Code.ShouldBe("booking.invalid_status");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task Confirm_AfterFirstSessionStarted_ReturnsConflictExpired()
    {
        AsTutor();
        _ctx.Time.SetUtcNow(NextMonday18);

        var result = await ConfirmAsync();

        result.Error!.Code.ShouldBe("booking.expired");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task Confirm_ConcurrencyConflictOnSave_ReturnsConflict()
    {
        AsTutor();
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConcurrencyConflictException("xmin"));

        var result = await ConfirmAsync();

        result.Error!.Code.ShouldBe("booking.concurrency_conflict");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task Reject_ByOwnerTutor_RejectsAndCancelsSessions()
    {
        AsTutor();

        var result = await new RejectBookingCommandHandler(_ctx.ActionContext()).Handle(
            new RejectBookingCommand(_booking.Id, "Bận việc"),
            Ct
        );

        result.Value.Status.ShouldBe(BookingStatus.Rejected);
        result.Value.RejectionReason.ShouldBe("Bận việc");
        result.Value.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
    }

    [Fact]
    public void RejectValidator_ReasonTooLong_Fails()
    {
        new RejectBookingCommandValidator()
            .Validate(new RejectBookingCommand(_booking.Id, new string('a', 1001)))
            .IsValid.ShouldBeFalse();
    }

    // ---------- Huỷ ----------

    [Fact]
    public async Task Cancel_ByStudent_Pending_Succeeds()
    {
        AsStudent();

        var result = await CancelAsync(null);

        result.Value.Status.ShouldBe(BookingStatus.Cancelled);
        result.Value.CancelledBy.ShouldBe(BookingParty.Student);
    }

    [Fact]
    public async Task Cancel_ByStudent_ConfirmedWithin24h_ReturnsValidation()
    {
        AsTutor();
        await ConfirmAsync();
        AsStudent();
        _ctx.Time.SetUtcNow(NextMonday18.AddHours(-23));

        var result = await CancelAsync("Có việc bận");

        result.Error!.Code.ShouldBe("booking.cancellation_window_passed");
        result.Error.Type.ShouldBe(ErrorType.Validation);
        _booking.Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public async Task Cancel_ByStudent_ConfirmedBeforeWindow_Succeeds()
    {
        AsTutor();
        await ConfirmAsync();
        AsStudent();
        _ctx.Time.SetUtcNow(NextMonday18.AddHours(-25));

        (await CancelAsync(null)).Value.Status.ShouldBe(BookingStatus.Cancelled);
    }

    [Fact]
    public async Task Cancel_ByTutorWithoutReason_ReturnsValidation()
    {
        AsTutor();

        var result = await CancelAsync("  ");

        result.Error!.Code.ShouldBe("booking.cancel_reason_required");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task Cancel_ByTutorWithReason_Succeeds()
    {
        AsTutor();

        var result = await CancelAsync("Ốm");

        result.Value.CancelledBy.ShouldBe(BookingParty.Tutor);
        result.Value.CancelReason.ShouldBe("Ốm");
    }

    [Fact]
    public async Task Cancel_ByStranger_ReturnsNotFound()
    {
        _ctx.SignInAs(_ctx.NewUser("Người lạ"), BookingTestContext.StudentRole);

        (await CancelAsync("x")).Error!.Code.ShouldBe("booking.not_found");
    }

    [Fact]
    public async Task Cancel_AlreadyCancelled_ReturnsConflict()
    {
        AsStudent();
        await CancelAsync(null);

        var result = await CancelAsync(null);

        result.Error!.Code.ShouldBe("booking.invalid_status");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    // ---------- Hoàn thành / vắng mặt ----------

    [Fact]
    public async Task Complete_BeforeSessionEnds_ReturnsValidation()
    {
        AsTutor();
        await ConfirmAsync();
        _ctx.Time.SetUtcNow(NextMonday18.AddMinutes(60));

        var result = await CompleteAsync(_booking.Sessions.Single().Id);

        result.Error!.Code.ShouldBe("booking.session_not_ended");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task Complete_AfterSessionEnds_CompletesBooking()
    {
        AsTutor();
        await ConfirmAsync();
        _ctx.Time.SetUtcNow(NextMonday18.AddMinutes(90));

        var result = await CompleteAsync(_booking.Sessions.Single().Id);

        result.Value.Status.ShouldBe(BookingStatus.Completed);
        var session = result.Value.Sessions.ShouldHaveSingleItem();
        session.Status.ShouldBe(SessionStatus.Completed);
        session.CompletedAt.ShouldBe(NextMonday18.AddMinutes(90));
    }

    [Fact]
    public async Task Complete_PendingBooking_ReturnsConflict()
    {
        AsTutor();
        _ctx.Time.SetUtcNow(NextMonday18.AddMinutes(90));

        (await CompleteAsync(_booking.Sessions.Single().Id)).Error!.Type.ShouldBe(
            ErrorType.Conflict
        );
    }

    [Fact]
    public async Task Complete_UnknownSession_ReturnsNotFound()
    {
        AsTutor();
        await ConfirmAsync();
        _ctx.Time.SetUtcNow(NextMonday18.AddMinutes(90));

        var result = await CompleteAsync(Guid.CreateVersion7());

        result.Error!.Code.ShouldBe("booking.session_not_found");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Complete_ByOtherTutor_ReturnsNotFound()
    {
        AsTutor();
        await ConfirmAsync();
        var other = _ctx.AddTutor("Gia sư khác");
        _ctx.SignInAs(other.UserId, BookingTestContext.TutorRole);
        _ctx.Time.SetUtcNow(NextMonday18.AddMinutes(90));

        (await CompleteAsync(_booking.Sessions.Single().Id)).Error!.Code.ShouldBe(
            "booking.not_found"
        );
    }

    [Fact]
    public async Task NoShow_AfterSessionEnds_MarksNoShow()
    {
        AsTutor();
        await ConfirmAsync();
        _ctx.Time.SetUtcNow(NextMonday18.AddHours(2));

        var result = await new MarkBookingSessionNoShowCommandHandler(_ctx.ActionContext()).Handle(
            new MarkBookingSessionNoShowCommand(_booking.Id, _booking.Sessions.Single().Id),
            Ct
        );

        result.Value.Sessions.Single().Status.ShouldBe(SessionStatus.NoShow);
        result.Value.Status.ShouldBe(BookingStatus.Completed);
    }
}
