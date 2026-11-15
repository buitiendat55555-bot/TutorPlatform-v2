using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Safety;
using TutorPlatform.Application.Assignments;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Assignments;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.UnitTests.Application.Bookings;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Assignments;

/// <summary>
/// Handler bài tập trên CSDL trong bộ nhớ: quyền sở hữu (404 chống IDOR), quá hạn, chấm khi chưa nộp, XP + thông báo, AI lỗi
/// không lưu gì, kiểm duyệt đầu vào.
/// </summary>
public class AssignmentHandlerTests
{
    private readonly BookingTestContext _ctx = new();
    private readonly List<Assignment> _assignments = [];
    private readonly IAssignmentAiGrader _grader = Substitute.For<IAssignmentAiGrader>();
    private readonly TutorProfile _tutor;
    private readonly Guid _studentId;

    public AssignmentHandlerTests()
    {
        _tutor = _ctx.AddTutor("Gia sư chủ");
        _studentId = _ctx.NewUser("Học viên chủ");
        _ctx.Db.Assignments.Returns(_ => _assignments.AsQueryable());
        _ctx.Db.When(d => d.Add(Arg.Any<Assignment>()))
            .Do(ci => _assignments.Add(ci.Arg<Assignment>()));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private DateTimeOffset Now_ => _ctx.Time.GetUtcNow();

    private Booking Booking(Guid? studentId = null, bool paid = true) =>
        _ctx.AddBooking(_tutor, studentId ?? _studentId, paid: paid);

    private void Tutor() => _ctx.SignInAs(_tutor.UserId, BookingTestContext.TutorRole);

    private void Student(Guid? id = null) =>
        _ctx.SignInAs(id ?? _studentId, BookingTestContext.StudentRole);

    private CreateAssignmentCommandHandler CreateHandler() =>
        new(_ctx.Db, _ctx.Users, _ctx.Executor, _ctx.CurrentUser, _ctx.Time, _ctx.Notifier());

    private SubmitAssignmentCommandHandler SubmitHandler() =>
        new(
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.CurrentUser,
            _ctx.Time,
            _ctx.Gamification,
            _ctx.Notifier()
        );

    private GradeAssignmentCommandHandler GradeHandler() =>
        new(
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.CurrentUser,
            _ctx.Time,
            _ctx.Gamification,
            _ctx.Notifier()
        );

    private AiGradeAssignmentCommandHandler AiHandler() =>
        new(
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.CurrentUser,
            _ctx.Time,
            new AiInputGuard(new TestModeration()),
            _grader
        );

    private Task<Result<AssignmentDto>> CreateAsync(
        Booking booking,
        string? title = "Bài 1",
        DateTimeOffset? due = null
    ) =>
        CreateHandler()
            .Handle(
                new CreateAssignmentCommand(
                    booking.Id,
                    title,
                    "Giải các bài tập trang 10",
                    due ?? Now_.AddDays(3)
                ),
                Ct
            )
            .AsTask();

    /// <summary>Bài đã giao (qua handler) cho booking, đăng nhập lại là học viên.</summary>
    private async Task<Assignment> AssignedAsync(Booking? booking = null)
    {
        Tutor();
        var result = await CreateAsync(booking ?? Booking());
        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        Student();
        return _assignments.Single(a => a.Id == result.Value.Id);
    }

    private async Task<Assignment> SubmittedAsync()
    {
        var a = await AssignedAsync();
        (
            await SubmitHandler().Handle(new SubmitAssignmentCommand(a.Id, "Bài làm"), Ct)
        ).IsSuccess.ShouldBeTrue();
        _ctx.Gamification.Awards.Clear();
        _ctx.Notifications.Sent.Clear();
        return a;
    }

    // ---------- Giao bài ----------

    [Fact]
    public async Task Create_ByBookingTutor_StoresAssignment_AndNotifiesStudent()
    {
        var booking = Booking();
        Tutor();

        var result = await CreateAsync(booking, "  Bài 1  ");

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        var dto = result.Value;
        dto.Title.ShouldBe("Bài 1");
        dto.Status.ShouldBe(AssignmentStatus.Open);
        dto.MaxScore.ShouldBe(10m);
        dto.BookingId.ShouldBe(booking.Id);
        dto.StudentId.ShouldBe(_studentId);
        dto.StudentName.ShouldBe("Học viên chủ");
        dto.TutorName.ShouldBe("Gia sư chủ");
        dto.TutorId.ShouldBe(_tutor.Id);
        dto.SubjectName.ShouldBe("Toán");
        dto.SubmissionText.ShouldBeNull();
        _assignments.ShouldHaveSingleItem().TutorUserId.ShouldBe(_tutor.UserId);
        await _ctx.Db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        var note = _ctx.Notifications.Sent.ShouldHaveSingleItem();
        note.UserId.ShouldBe(_studentId);
        note.Type.ShouldBe(NotificationType.AssignmentAssigned);
        note.Args.AssignmentId.ShouldBe(dto.Id);
        note.Args.AssignmentTitle.ShouldBe("Bài 1");
        note.Args.DueAt.ShouldBe(dto.DueAt);
        note.Args.ActorName.ShouldBe("Gia sư chủ");
    }

    [Fact]
    public async Task Create_ByOtherTutor_ReturnsBookingNotFound_AndStoresNothing()
    {
        var booking = Booking();
        var other = _ctx.AddTutor("Gia sư khác");
        _ctx.SignInAs(other.UserId, BookingTestContext.TutorRole);

        var result = await CreateAsync(booking);

        result.Error!.Code.ShouldBe("booking.not_found");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        _assignments.ShouldBeEmpty();
        _ctx.Notifications.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task Create_UnknownBooking_ReturnsNotFound()
    {
        Tutor();

        var result = await CreateHandler()
            .Handle(
                new CreateAssignmentCommand(Guid.CreateVersion7(), "Bài", "Đề", Now_.AddDays(1)),
                Ct
            );

        result.Error!.Code.ShouldBe("booking.not_found");
    }

    [Fact]
    public async Task Create_UnpaidBooking_ReturnsConflict()
    {
        var booking = Booking(paid: false);
        Tutor();

        var result = await CreateAsync(booking);

        result.Error!.Code.ShouldBe("assignment.booking_not_active");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        _assignments.ShouldBeEmpty();
    }

    [Fact]
    public async Task Create_RejectedBooking_ReturnsConflict()
    {
        var booking = Booking();
        booking.Reject("bận");
        Tutor();

        (await CreateAsync(booking)).Error!.Code.ShouldBe("assignment.booking_not_active");
    }

    [Fact]
    public async Task Create_PastDueDate_ReturnsValidationFromDomain()
    {
        var booking = Booking();
        Tutor();

        var result = await CreateAsync(booking, due: Now_.AddMinutes(-1));

        result.Error!.Code.ShouldBe("assignment.invalid_due_date");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task Create_TwentyUnfinished_BlocksTwentyFirst_ButGradedOnesDoNotCount()
    {
        var booking = Booking();
        Tutor();
        for (var i = 0; i < Assignment.MaxUnfinishedPerBooking; i++)
        {
            (await CreateAsync(booking, $"Bài {i}")).IsSuccess.ShouldBeTrue();
        }

        var blocked = await CreateAsync(booking, "Bài thừa");

        blocked.Error!.Code.ShouldBe("assignment.too_many_open");
        blocked.Error.Type.ShouldBe(ErrorType.Conflict);
        _assignments.Count.ShouldBe(Assignment.MaxUnfinishedPerBooking);

        // Một bài đã chấm xong thì giao thêm được một bài.
        var first = _assignments[0];
        first.Submit(_studentId, "x", Now_);
        first.Grade(_tutor.UserId, 5m, null, Now_);
        (await CreateAsync(booking, "Bài mới")).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Create_Validator_RejectsBadInput()
    {
        var validator = new CreateAssignmentCommandValidator(_ctx.Time);
        var due = Now_.AddDays(1);

        (
            await validator.ValidateAsync(
                new CreateAssignmentCommand(Guid.NewGuid(), "Bài", "Đề", due),
                Ct
            )
        ).IsValid.ShouldBeTrue();
        (
            await validator.ValidateAsync(
                new CreateAssignmentCommand(Guid.NewGuid(), " ", "Đề", due),
                Ct
            )
        ).Errors.ShouldContain(e => e.PropertyName == "Title");
        (
            await validator.ValidateAsync(
                new CreateAssignmentCommand(Guid.NewGuid(), new string('a', 201), "Đề", due),
                Ct
            )
        ).Errors.ShouldContain(e => e.PropertyName == "Title");
        (
            await validator.ValidateAsync(
                new CreateAssignmentCommand(Guid.NewGuid(), "Bài", null, due),
                Ct
            )
        ).Errors.ShouldContain(e => e.PropertyName == "Instructions");
        (
            await validator.ValidateAsync(
                new CreateAssignmentCommand(Guid.NewGuid(), "Bài", new string('a', 4001), due),
                Ct
            )
        ).Errors.ShouldContain(e => e.PropertyName == "Instructions");
        (
            await validator.ValidateAsync(
                new CreateAssignmentCommand(Guid.NewGuid(), "Bài", "Đề", Now_.AddSeconds(-1)),
                Ct
            )
        ).Errors.ShouldContain(e => e.PropertyName == "DueAt");
    }

    // ---------- Nộp bài ----------

    [Fact]
    public async Task Submit_ByStudent_StoresText_AwardsXp_NotifiesTutor_InOneTransaction()
    {
        var a = await AssignedAsync();
        _ctx.Notifications.Sent.Clear();

        var result = await SubmitHandler()
            .Handle(new SubmitAssignmentCommand(a.Id, "  Bài làm của em  "), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        result.Value.Status.ShouldBe(AssignmentStatus.Submitted);
        result.Value.SubmissionText.ShouldBe("Bài làm của em");
        _ctx.UnitOfWork.Calls.ShouldBe(1);
        var award = _ctx.Gamification.Awards.ShouldHaveSingleItem();
        award.UserId.ShouldBe(_studentId);
        award.Kind.ShouldBe(XpKind.AssignmentSubmitted);
        award.RefId.ShouldBe(a.Id);
        award.Context.IsTutor.ShouldBeFalse();
        var note = _ctx.Notifications.Sent.ShouldHaveSingleItem();
        note.UserId.ShouldBe(_tutor.UserId);
        note.Type.ShouldBe(NotificationType.AssignmentSubmitted);
        note.Args.AssignmentId.ShouldBe(a.Id);
        note.Args.ActorName.ShouldBe("Học viên chủ");
    }

    [Fact]
    public async Task Submit_ByOtherStudentOrTutor_ReturnsNotFound_AndKeepsAssignmentOpen()
    {
        var a = await AssignedAsync();
        _ctx.Gamification.Awards.Clear();

        _ctx.SignInAs(_ctx.NewUser("Người lạ"), BookingTestContext.StudentRole);
        var stranger = await SubmitHandler().Handle(new SubmitAssignmentCommand(a.Id, "chép"), Ct);
        Tutor();
        var tutor = await SubmitHandler().Handle(new SubmitAssignmentCommand(a.Id, "chép"), Ct);

        stranger.Error!.Code.ShouldBe("assignment.not_found");
        stranger.Error.Type.ShouldBe(ErrorType.NotFound);
        tutor.Error!.Code.ShouldBe("assignment.not_found");
        a.Status.ShouldBe(AssignmentStatus.Open);
        _ctx.Gamification.Awards.ShouldBeEmpty();
    }

    [Fact]
    public async Task Submit_UnknownAssignment_ReturnsNotFound()
    {
        Student();

        var result = await SubmitHandler()
            .Handle(new SubmitAssignmentCommand(Guid.CreateVersion7(), "x"), Ct);

        result.Error!.Code.ShouldBe("assignment.not_found");
    }

    [Fact]
    public async Task Submit_AfterDue_ReturnsPastDue_WithoutXpOrNotification()
    {
        var a = await AssignedAsync();
        _ctx.Notifications.Sent.Clear();
        _ctx.Db.ClearReceivedCalls();
        _ctx.Time.SetUtcNow(a.DueAt.AddMinutes(1));

        var result = await SubmitHandler().Handle(new SubmitAssignmentCommand(a.Id, "trễ"), Ct);

        result.Error!.Code.ShouldBe("assignment.past_due");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        a.Status.ShouldBe(AssignmentStatus.Open);
        _ctx.Gamification.Awards.ShouldBeEmpty();
        _ctx.Notifications.Sent.ShouldBeEmpty();
        await _ctx.Db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Submit_AfterGraded_ReturnsAlreadyGraded()
    {
        var a = await SubmittedAsync();
        a.Grade(_tutor.UserId, 8m, null, Now_);

        var result = await SubmitHandler().Handle(new SubmitAssignmentCommand(a.Id, "sửa"), Ct);

        result.Error!.Code.ShouldBe("assignment.already_graded");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task Submit_ConcurrencyConflict_ReturnsConflict()
    {
        var a = await AssignedAsync();
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConcurrencyConflictException("xmin", null));

        var result = await SubmitHandler().Handle(new SubmitAssignmentCommand(a.Id, "x"), Ct);

        result.Error!.Code.ShouldBe("assignment.concurrency_conflict");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public void Submit_Validator_RejectsEmptyAndTooLong()
    {
        var validator = new SubmitAssignmentCommandValidator();

        validator
            .Validate(new SubmitAssignmentCommand(Guid.NewGuid(), "ok"))
            .IsValid.ShouldBeTrue();
        validator
            .Validate(new SubmitAssignmentCommand(Guid.NewGuid(), null))
            .IsValid.ShouldBeFalse();
        validator
            .Validate(new SubmitAssignmentCommand(Guid.NewGuid(), "  "))
            .IsValid.ShouldBeFalse();
        validator
            .Validate(new SubmitAssignmentCommand(Guid.NewGuid(), new string('a', 8001)))
            .IsValid.ShouldBeFalse();
    }

    // ---------- Chấm cuối ----------

    [Fact]
    public async Task Grade_Submitted_AwardsStudentWithScore_AndTutor_AndNotifiesStudent()
    {
        var a = await SubmittedAsync();
        Tutor();

        var result = await GradeHandler()
            .Handle(new GradeAssignmentCommand(a.Id, 8.5m, "  Làm tốt  "), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        result.Value.Status.ShouldBe(AssignmentStatus.Graded);
        result.Value.FinalScore.ShouldBe(8.5m);
        result.Value.TutorFeedback.ShouldBe("Làm tốt");
        _ctx.UnitOfWork.Calls.ShouldBeGreaterThan(0);
        _ctx.Gamification.Awards.Count.ShouldBe(2);
        var student = _ctx.Gamification.Awards.Single(x => x.UserId == _studentId);
        student.Kind.ShouldBe(XpKind.AssignmentGraded);
        student.RefId.ShouldBe(a.Id);
        student.Context.IsTutor.ShouldBeFalse();
        student.Context.Score.ShouldBe(8.5m);
        var tutor = _ctx.Gamification.Awards.Single(x => x.UserId == _tutor.UserId);
        tutor.Kind.ShouldBe(XpKind.AssignmentGraded);
        tutor.Context.IsTutor.ShouldBeTrue();
        var note = _ctx.Notifications.Sent.ShouldHaveSingleItem();
        note.UserId.ShouldBe(_studentId);
        note.Type.ShouldBe(NotificationType.AssignmentGraded);
        note.Args.Score.ShouldBe(8.5m);
        note.Args.AssignmentId.ShouldBe(a.Id);
    }

    [Fact]
    public async Task Grade_BeforeSubmission_ReturnsConflict_WithoutXp()
    {
        var a = await AssignedAsync();
        Tutor();
        _ctx.Gamification.Awards.Clear();

        var result = await GradeHandler().Handle(new GradeAssignmentCommand(a.Id, 5m, null), Ct);

        result.Error!.Code.ShouldBe("assignment.not_submitted");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        a.Status.ShouldBe(AssignmentStatus.Open);
        _ctx.Gamification.Awards.ShouldBeEmpty();
    }

    [Fact]
    public async Task Grade_ByOtherTutorOrStudent_ReturnsNotFound()
    {
        var a = await SubmittedAsync();
        var other = _ctx.AddTutor("Gia sư khác");
        _ctx.SignInAs(other.UserId, BookingTestContext.TutorRole);
        var otherTutor = await GradeHandler()
            .Handle(new GradeAssignmentCommand(a.Id, 10m, null), Ct);
        Student();
        var student = await GradeHandler().Handle(new GradeAssignmentCommand(a.Id, 10m, null), Ct);

        otherTutor.Error!.Code.ShouldBe("assignment.not_found");
        student.Error!.Code.ShouldBe("assignment.not_found");
        a.Status.ShouldBe(AssignmentStatus.Submitted);
        a.FinalScore.ShouldBeNull();
        _ctx.Gamification.Awards.ShouldBeEmpty();
    }

    [Fact]
    public async Task Grade_Twice_SecondReturnsAlreadyGraded()
    {
        var a = await SubmittedAsync();
        Tutor();
        (
            await GradeHandler().Handle(new GradeAssignmentCommand(a.Id, 7m, null), Ct)
        ).IsSuccess.ShouldBeTrue();

        var again = await GradeHandler().Handle(new GradeAssignmentCommand(a.Id, 9m, null), Ct);

        again.Error!.Code.ShouldBe("assignment.already_graded");
        a.FinalScore.ShouldBe(7m);
    }

    [Fact]
    public void Grade_Validator_RequiresScoreInRangeAndStep()
    {
        var validator = new GradeAssignmentCommandValidator();
        bool Valid(decimal score, string? feedback = null) =>
            validator.Validate(new GradeAssignmentCommand(Guid.NewGuid(), score, feedback)).IsValid;

        Valid(0m).ShouldBeTrue();
        Valid(10m).ShouldBeTrue();
        Valid(7.5m, "ok").ShouldBeTrue();
        Valid(-0.5m).ShouldBeFalse();
        Valid(10.5m).ShouldBeFalse();
        Valid(7.3m).ShouldBeFalse();
        Valid(5m, new string('a', 2001)).ShouldBeFalse();
    }

    // ---------- AI chấm sơ bộ ----------

    [Fact]
    public async Task AiGrade_ByStudent_StoresScoreAndFeedback_KeepsStatus()
    {
        var a = await SubmittedAsync();
        _grader
            .GradeAsync(_studentId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new AssignmentGradeDto(7.5m, "Làm đúng hướng"));

        var result = await AiHandler().Handle(new AiGradeAssignmentCommand(a.Id), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        result.Value.Status.ShouldBe(AssignmentStatus.Submitted);
        result.Value.AiScore.ShouldBe(7.5m);
        result.Value.AiFeedback.ShouldBe("Làm đúng hướng");
        result.Value.AiGradedAt.ShouldNotBeNull();
        result.Value.FinalScore.ShouldBeNull();
        _ctx.Gamification.Awards.ShouldBeEmpty();
        _ctx.Notifications.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task AiGrade_ByTutor_SendsSubjectTitleInstructionsAndSubmissionAsData()
    {
        var a = await SubmittedAsync();
        Tutor();
        string? prompt = null;
        _grader
            .GradeAsync(
                _tutor.UserId,
                Arg.Do<string>(m => prompt = m),
                Arg.Any<CancellationToken>()
            )
            .Returns(new AssignmentGradeDto(6m, "Tạm được"));

        (await AiHandler().Handle(new AiGradeAssignmentCommand(a.Id), Ct)).IsSuccess.ShouldBeTrue();

        prompt.ShouldNotBeNull();
        prompt.ShouldContain("Môn: Toán");
        prompt.ShouldContain("<de_bai tieu_de=\"Bài 1\">");
        prompt.ShouldContain("Giải các bài tập trang 10");
        prompt.ShouldContain("<bai_nop>\nBài làm\n</bai_nop>");
    }

    [Fact]
    public async Task AiGrade_ByStranger_ReturnsNotFound_WithoutCallingAi()
    {
        var a = await SubmittedAsync();
        _ctx.SignInAs(_ctx.NewUser("Người lạ"), BookingTestContext.StudentRole);

        var result = await AiHandler().Handle(new AiGradeAssignmentCommand(a.Id), Ct);

        result.Error!.Code.ShouldBe("assignment.not_found");
        await _grader.DidNotReceiveWithAnyArgs().GradeAsync(default, default!, Ct);
    }

    [Fact]
    public async Task AiGrade_BeforeSubmission_ReturnsConflict_WithoutCallingAi()
    {
        var a = await AssignedAsync();

        var result = await AiHandler().Handle(new AiGradeAssignmentCommand(a.Id), Ct);

        result.Error!.Code.ShouldBe("assignment.not_submitted");
        await _grader.DidNotReceiveWithAnyArgs().GradeAsync(default, default!, Ct);
    }

    [Fact]
    public async Task AiGrade_AfterGraded_ReturnsConflict_WithoutCallingAi()
    {
        var a = await SubmittedAsync();
        a.Grade(_tutor.UserId, 8m, null, Now_);

        var result = await AiHandler().Handle(new AiGradeAssignmentCommand(a.Id), Ct);

        result.Error!.Code.ShouldBe("assignment.already_graded");
        await _grader.DidNotReceiveWithAnyArgs().GradeAsync(default, default!, Ct);
    }

    [Theory]
    [InlineData("ai.unavailable", ErrorType.ServiceUnavailable)]
    [InlineData("ai.disabled", ErrorType.ServiceUnavailable)]
    [InlineData("ai.quota_exceeded", ErrorType.TooManyRequests)]
    [InlineData("ai.invalid_output", ErrorType.BadGateway)]
    public async Task AiGrade_AiFailure_PropagatesError_AndSavesNothing(string code, ErrorType type)
    {
        var a = await SubmittedAsync();
        var error = code switch
        {
            "ai.unavailable" => AiErrors.Unavailable,
            "ai.disabled" => AiErrors.Disabled,
            "ai.quota_exceeded" => AiErrors.QuotaExceeded,
            _ => AiErrors.InvalidOutput,
        };
        _grader
            .GradeAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result<AssignmentGradeDto>.Failure(error));
        _ctx.Db.ClearReceivedCalls();

        var result = await AiHandler().Handle(new AiGradeAssignmentCommand(a.Id), Ct);

        result.Error!.Code.ShouldBe(code);
        result.Error.Type.ShouldBe(type);
        a.AiScore.ShouldBeNull();
        a.AiFeedback.ShouldBeNull();
        a.AiGradedAt.ShouldBeNull();
        await _ctx.Db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AiGrade_BlockedSubmission_ReturnsContentBlocked_WithoutCallingAi()
    {
        Tutor();
        var result0 = await CreateAsync(Booking());
        Student();
        var a = _assignments.Single(x => x.Id == result0.Value.Id);
        (
            await SubmitHandler()
                .Handle(new SubmitAssignmentCommand(a.Id, "đây là vcl bài làm"), Ct)
        ).IsSuccess.ShouldBeTrue();

        var result = await AiHandler().Handle(new AiGradeAssignmentCommand(a.Id), Ct);

        result.Error!.Code.ShouldBe("ai.content_blocked");
        result.Error.Type.ShouldBe(ErrorType.Validation);
        await _grader.DidNotReceiveWithAnyArgs().GradeAsync(default, default!, Ct);
    }

    [Fact]
    public async Task AiGrade_ConcurrencyConflictWhileSaving_ReturnsConflict()
    {
        var a = await SubmittedAsync();
        _grader
            .GradeAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new AssignmentGradeDto(7m, "Ổn"));
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConcurrencyConflictException("xmin", null));

        var result = await AiHandler().Handle(new AiGradeAssignmentCommand(a.Id), Ct);

        result.Error!.Code.ShouldBe("assignment.concurrency_conflict");
    }

    // ---------- Truy vấn ----------

    [Fact]
    public async Task List_StudentSeesOwn_TutorSeesGiven_NewestFirst_FilterByStatus()
    {
        var booking = Booking();
        var otherStudent = _ctx.NewUser("Học viên khác");
        var otherBooking = _ctx.AddBooking(_tutor, otherStudent, NextMonday18.AddDays(7));
        Tutor();
        var first = (await CreateAsync(booking, "Bài cũ")).Value;
        _ctx.Time.Advance(TimeSpan.FromMinutes(1));
        var second = (await CreateAsync(booking, "Bài mới")).Value;
        _ctx.Time.Advance(TimeSpan.FromMinutes(1));
        await CreateAsync(otherBooking, "Bài của bạn khác");
        _assignments.Single(a => a.Id == first.Id).Submit(_studentId, "x", Now_);
        var list = new ListAssignmentsQueryHandler(
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.CurrentUser
        );

        var tutorView = await list.Handle(new ListAssignmentsQuery(), Ct);
        Student();
        var studentView = await list.Handle(new ListAssignmentsQuery(), Ct);
        var open = await list.Handle(new ListAssignmentsQuery(AssignmentStatus.Open), Ct);
        var paged = await list.Handle(new ListAssignmentsQuery(null, 2, 1), Ct);

        tutorView.Value.TotalCount.ShouldBe(3);
        studentView.Value.Items.Select(i => i.Title).ShouldBe(["Bài mới", "Bài cũ"]);
        studentView.Value.Items.ShouldAllBe(i => i.StudentName == "Học viên chủ");
        studentView.Value.Items[0].SubjectName.ShouldBe("Toán");
        open.Value.Items.Select(i => i.Id).ShouldBe([second.Id]);
        paged.Value.Items.Select(i => i.Title).ShouldBe(["Bài cũ"]);
        paged.Value.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task Get_OnlyBothPartiesSeeIt_OthersGetNotFound()
    {
        var a = await SubmittedAsync();
        var get = new GetAssignmentQueryHandler(
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.CurrentUser
        );

        var asStudent = await get.Handle(new GetAssignmentQuery(a.Id), Ct);
        Tutor();
        var asTutor = await get.Handle(new GetAssignmentQuery(a.Id), Ct);
        _ctx.SignInAs(_ctx.NewUser("Người lạ"), BookingTestContext.StudentRole);
        var stranger = await get.Handle(new GetAssignmentQuery(a.Id), Ct);
        var other = _ctx.AddTutor("Gia sư khác");
        _ctx.SignInAs(other.UserId, BookingTestContext.TutorRole);
        var otherTutor = await get.Handle(new GetAssignmentQuery(a.Id), Ct);

        asStudent.IsSuccess.ShouldBeTrue();
        asStudent.Value.SubmissionText.ShouldBe("Bài làm");
        asTutor.IsSuccess.ShouldBeTrue();
        stranger.Error!.Code.ShouldBe("assignment.not_found");
        otherTutor.Error!.Code.ShouldBe("assignment.not_found");
    }

    [Fact]
    public async Task Handlers_WithoutUser_ReturnUnauthenticated()
    {
        _ctx.CurrentUserId = null;

        (await CreateAsync(Booking())).Error!.Type.ShouldBe(ErrorType.Unauthorized);
        (
            await SubmitHandler().Handle(new SubmitAssignmentCommand(Guid.NewGuid(), "x"), Ct)
        ).Error!.Type.ShouldBe(ErrorType.Unauthorized);
        (
            await GradeHandler().Handle(new GradeAssignmentCommand(Guid.NewGuid(), 5m, null), Ct)
        ).Error!.Type.ShouldBe(ErrorType.Unauthorized);
        (
            await AiHandler().Handle(new AiGradeAssignmentCommand(Guid.NewGuid()), Ct)
        ).Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    private sealed class TestModeration : IModerationData
    {
        public Blocklist Blocked { get; } = new(["vcl"]);

        public Blocklist SelfHarm { get; } = new(["tự tử"]);
    }
}
