using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Bookings.Create;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Bookings;

public class CreateBookingHandlerTests
{
    private readonly BookingTestContext _ctx = new();
    private readonly Guid _studentId;

    public CreateBookingHandlerTests()
    {
        _studentId = _ctx.NewUser("Học viên B");
        _ctx.SignInAs(_studentId, BookingTestContext.StudentRole);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Single_CreatesAwaitingPaymentBooking_WithLockedPriceAndTotal()
    {
        var tutor = _ctx.AddTutor("Nguyễn Văn Gia Sư");

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        var dto = result.Value;
        dto.Status.ShouldBe(BookingStatus.AwaitingPayment);
        dto.Type.ShouldBe(BookingType.Single);
        dto.StudentId.ShouldBe(_studentId);
        dto.StudentName.ShouldBe("Học viên B");
        dto.TutorId.ShouldBe(tutor.Id);
        dto.TutorName.ShouldBe("Nguyễn Văn Gia Sư");
        dto.SubjectName.ShouldBe("Toán");
        dto.GradeLevelName.ShouldBe("Lớp 10");
        dto.HourlyRate.ShouldBe(200_000m);
        dto.TotalAmount.ShouldBe(300_000m);
        var session = dto.Sessions.ShouldHaveSingleItem();
        session.StartsAt.ShouldBe(NextMonday18);
        session.DurationMinutes.ShouldBe(90);
        session.Amount.ShouldBe(300_000m);
        _ctx.Bookings.ShouldHaveSingleItem();
        await _ctx.Db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SecondPendingWithSameTutor_Returns409TooManyPending()
    {
        var tutor = _ctx.AddTutor();
        _ctx.AddBooking(tutor, _studentId, NextMonday18.AddDays(7));

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.Error.ShouldNotBeNull();
        result.Error.Code.ShouldBe("booking.too_many_pending");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        _ctx.Bookings.Count.ShouldBe(1);
    }

    [Fact]
    public async Task PendingLimitPerStudent_FourthPending_Returns409_ConfirmedOrExpiredNotCounted()
    {
        var tutors = Enumerable.Range(0, 5).Select(i => _ctx.AddTutor($"GS {i}")).ToList();
        for (var i = 0; i < 3; i++)
        {
            _ctx.AddBooking(tutors[i], _studentId, NextMonday18.AddDays(7 * (i + 1)));
        }

        var blocked = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutors[3]), Ct);
        blocked.Error!.Code.ShouldBe("booking.too_many_pending");

        // Một lịch được xác nhận ⇒ không còn tính là lịch chờ.
        _ctx.Bookings[0].Confirm(_ctx.Time.GetUtcNow());
        var ok = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutors[3]), Ct);
        ok.IsSuccess.ShouldBeTrue(ok.Error?.Code);
    }

    [Fact]
    public async Task PendingPastTtl_NotYetExpiredByJob_IsNotCounted()
    {
        var tutor = _ctx.AddTutor();
        _ctx.AddBooking(tutor, _studentId, NextMonday18.AddDays(14));
        _ctx.Time.Advance(TimeSpan.FromHours(48));

        var result = await _ctx.CreateHandler()
            .Handle(_ctx.CreateCommand(tutor, NextMonday18.AddDays(7)), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
    }

    [Fact]
    public async Task UnpaidBookings_CountTowardPendingLimit()
    {
        var tutors = Enumerable.Range(0, 4).Select(i => _ctx.AddTutor($"GS {i}")).ToList();
        _ctx.AddBooking(tutors[0], _studentId, NextMonday18.AddDays(7), paid: false);
        _ctx.AddBooking(tutors[1], _studentId, NextMonday18.AddDays(14), paid: false);
        _ctx.AddBooking(tutors[2], _studentId, NextMonday18.AddDays(21));

        var sameTutor = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutors[0]), Ct);
        sameTutor.Error!.Code.ShouldBe("booking.too_many_pending");
        var blocked = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutors[3]), Ct);
        blocked.Error!.Code.ShouldBe("booking.too_many_pending");
    }

    [Fact]
    public async Task UnpaidPastPaymentTimeout_NotYetExpiredByJob_IsNotCounted()
    {
        var tutor = _ctx.AddTutor();
        _ctx.AddBooking(tutor, _studentId, NextMonday18.AddDays(14), paid: false);
        _ctx.Time.Advance(TimeSpan.FromMinutes(15));

        var result = await _ctx.CreateHandler()
            .Handle(_ctx.CreateCommand(tutor, NextMonday18.AddDays(7)), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
    }

    [Fact]
    public async Task Recurring4Weeks_Creates4Sessions7DaysApart()
    {
        var tutor = _ctx.AddTutor();

        var result = await _ctx.CreateHandler()
            .Handle(_ctx.CreateCommand(tutor, duration: 60, weeks: 4), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        result.Value.Type.ShouldBe(BookingType.Recurring);
        result
            .Value.Sessions.Select(s => s.StartsAt)
            .ShouldBe([.. Enumerable.Range(0, 4).Select(w => NextMonday18.AddDays(7 * w))]);
        result.Value.TotalAmount.ShouldBe(800_000m);
    }

    [Theory]
    [InlineData(TutorStatus.Pending, false)]
    [InlineData(TutorStatus.Approved, true)]
    public async Task TutorNotPublic_ReturnsNotFound(TutorStatus status, bool disabled)
    {
        var tutor = _ctx.AddTutor(status: status, disabled: disabled);

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.Error!.Code.ShouldBe("booking.tutor_not_found");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        _ctx.Bookings.ShouldBeEmpty();
    }

    [Fact]
    public async Task UnknownTutor_ReturnsNotFound()
    {
        var result = await _ctx.CreateHandler()
            .Handle(
                _ctx.CreateCommand(_ctx.AddTutor()) with
                {
                    TutorId = Guid.CreateVersion7(),
                },
                Ct
            );

        result.Error!.Code.ShouldBe("booking.tutor_not_found");
    }

    [Fact]
    public async Task OutsideAvailability_ReturnsValidation()
    {
        var tutor = _ctx.AddTutor();

        // Thứ Hai 21:00 + 90 phút vượt khung 17:00–22:00.
        var result = await _ctx.CreateHandler()
            .Handle(_ctx.CreateCommand(tutor, start: NextMonday18.AddHours(3)), Ct);

        result.Error!.Code.ShouldBe("booking.outside_availability");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task ModeNotSupported_ReturnsValidation()
    {
        var tutor = _ctx.AddTutor(mode: TeachingMode.Online);

        var result = await _ctx.CreateHandler()
            .Handle(_ctx.CreateCommand(tutor, mode: BookingMode.Offline), Ct);

        result.Error!.Code.ShouldBe("booking.mode_not_supported");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task TutorSlotTaken_ReturnsConflict()
    {
        var tutor = _ctx.AddTutor();
        _ctx.AddBooking(tutor, _ctx.NewUser("Học viên khác"));

        // Lệch 30 phút nhưng vẫn chồng giờ.
        var result = await _ctx.CreateHandler()
            .Handle(_ctx.CreateCommand(tutor, start: NextMonday18.AddMinutes(60)), Ct);

        result.Error!.Code.ShouldBe("booking.slot_taken");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        await _ctx.Db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecurringWeek3OverlapsExisting_ReturnsConflict()
    {
        var tutor = _ctx.AddTutor();
        _ctx.AddBooking(tutor, _ctx.NewUser("Học viên khác"), start: NextMonday18.AddDays(14));

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor, weeks: 4), Ct);

        result.Error!.Code.ShouldBe("booking.slot_taken");
    }

    [Fact]
    public async Task AdjacentSlot_IsAllowed()
    {
        var tutor = _ctx.AddTutor();
        _ctx.AddBooking(tutor, _ctx.NewUser("Học viên khác"));

        var result = await _ctx.CreateHandler()
            .Handle(_ctx.CreateCommand(tutor, start: NextMonday18.AddMinutes(90)), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
    }

    [Fact]
    public async Task StudentHasOverlappingSessionWithAnotherTutor_ReturnsStudentConflict()
    {
        var other = _ctx.AddTutor("Gia sư khác");
        _ctx.AddBooking(other, _ctx.CurrentUserId!.Value);
        var tutor = _ctx.AddTutor();

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.Error!.Code.ShouldBe("booking.student_conflict");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task CancelledSessions_DoNotBlock()
    {
        var tutor = _ctx.AddTutor();
        var existing = _ctx.AddBooking(tutor, _ctx.NewUser("Học viên khác"));
        existing.Reject(null);

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
    }

    [Fact]
    public async Task ExclusionViolationOnSave_ReturnsSlotTaken()
    {
        var tutor = _ctx.AddTutor();
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(
                new ExclusionConstraintViolationException(
                    "ex_booking_sessions_tutor_no_overlap",
                    "overlap",
                    null
                )
            );

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.Error!.Code.ShouldBe("booking.slot_taken");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task LocksTutorAndStudentSchedules_InTransaction_BeforeCheckingAndSaving()
    {
        var tutor = _ctx.AddTutor();
        var order = new List<string>();
        _ctx.BookingRepository.LockSchedulesAsync(
                Arg.Any<Guid>(),
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ =>
            {
                order.Add("lock");
                _ctx.UnitOfWork.Observe("lock");
                return Task.CompletedTask;
            });
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                order.Add("save");
                _ctx.UnitOfWork.Observe("save");
                return Task.FromResult(1);
            });

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        await _ctx
            .BookingRepository.Received(1)
            .LockSchedulesAsync(tutor.Id, _studentId, Arg.Any<CancellationToken>());
        order.ShouldBe(["lock", "save"]);
        _ctx.UnitOfWork.ShouldHaveRunInTransaction("lock", "save");
    }

    [Fact]
    public async Task SlotTakenWhileWaitingForLock_Returns409SlotTaken_WithoutSaving()
    {
        var tutor = _ctx.AddTutor();
        var winner = _ctx.NewUser("Học viên thắng");
        // Bên thắng commit trong lúc request này chờ khoá → bước kiểm (sau khoá) thấy buổi của bên thắng.
        _ctx.BookingRepository.LockSchedulesAsync(
                Arg.Any<Guid>(),
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ =>
            {
                _ctx.AddBooking(tutor, winner);
                return Task.CompletedTask;
            });

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.Error!.Code.ShouldBe("booking.slot_taken");
        await _ctx.Db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        _ctx.Bookings.ShouldHaveSingleItem().StudentId.ShouldBe(winner);
    }

    [Theory]
    [InlineData("40P01: deadlock detected")]
    [InlineData("40001: serialization failure")]
    public async Task TransientConflictOnSave_Returns409ConcurrencyConflict_Not500(string message)
    {
        var tutor = _ctx.AddTutor();
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new TransientDatabaseConflictException(message));

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.Error!.Code.ShouldBe("booking.concurrency_conflict");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task TooSoon_ReturnsInvalidStart()
    {
        var tutor = _ctx.AddTutor();
        _ctx.Time.SetUtcNow(NextMonday18.AddHours(-1));

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.Error!.Code.ShouldBe("booking.invalid_start");
    }

    [Fact]
    public async Task Unauthenticated_ReturnsUnauthorized()
    {
        var tutor = _ctx.AddTutor();
        _ctx.CurrentUserId = null;

        var result = await _ctx.CreateHandler().Handle(_ctx.CreateCommand(tutor), Ct);

        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Theory]
    [InlineData(45, null, "durationMinutes")]
    [InlineData(75, null, "durationMinutes")]
    [InlineData(210, null, "durationMinutes")]
    [InlineData(90, 0, "weeks")]
    [InlineData(90, 13, "weeks")]
    public void Validator_RejectsInvalidDurationOrWeeks(int duration, int? weeks, string field)
    {
        var command = new CreateBookingCommand(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            BookingMode.Online,
            NextMonday18,
            duration,
            weeks
        );

        var result = new CreateBookingCommandValidator().Validate(command);

        result
            .Errors.Select(e => e.PropertyName)
            .ShouldContain(field[..1].ToUpperInvariant() + field[1..]);
    }

    [Fact]
    public void Validator_RejectsEmptyIdsAndUnknownMode()
    {
        var command = new CreateBookingCommand(
            Guid.Empty,
            Guid.Empty,
            Guid.Empty,
            (BookingMode)9,
            default,
            90,
            null
        );

        var names = new CreateBookingCommandValidator()
            .Validate(command)
            .Errors.Select(e => e.PropertyName)
            .ToList();

        names.ShouldBe(
            ["TutorId", "SubjectId", "GradeLevelId", "Mode", "StartsAt"],
            ignoreOrder: true
        );
    }
}
