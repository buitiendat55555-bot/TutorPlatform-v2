using NSubstitute;
using TutorPlatform.Application.Admin.Tutors;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Tutors.Availability;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Tutors.Profile;
using TutorPlatform.Application.Tutors.Subjects;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.UnitTests.Application.Tutors;

public class TutorProfileHandlerTests
{
    private readonly TutorTestContext _ctx = new();

    private readonly Notifications.RecordingNotificationService _notifications = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static UpsertMyTutorProfileCommand ValidUpsert(
        decimal rate = 250_000m,
        string? video = "https://youtu.be/abc"
    ) => new(rate, TeachingMode.Both, "Giới thiệu", 3, "Cầu Giấy, Hà Nội", video);

    private UpsertMyTutorProfileCommandHandler UpsertHandler() =>
        new(_ctx.Repository, _ctx.Db, _ctx.Executor, _ctx.CurrentUser);

    [Fact]
    public async Task GetMyProfile_NoProfile_ReturnsProfileNotFound()
    {
        var result = await new GetMyTutorProfileQueryHandler(
            _ctx.Repository,
            _ctx.Db,
            _ctx.Executor,
            _ctx.CurrentUser
        ).Handle(new GetMyTutorProfileQuery(), Ct);

        result.Error!.Code.ShouldBe("tutor.profile_not_found");
    }

    [Fact]
    public async Task Upsert_NoProfile_CreatesPendingProfileForCurrentUser()
    {
        var result = await UpsertHandler().Handle(ValidUpsert(), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Created.ShouldBeTrue();
        result.Value.Profile.Status.ShouldBe(TutorStatus.Pending);
        result.Value.Profile.HourlyRate.ShouldBe(250_000m);
        result.Value.Profile.IntroVideoUrl.ShouldBe("https://youtu.be/abc");
        _ctx.Db.Received(1).Add(Arg.Is<TutorProfile>(p => p.UserId == _ctx.UserId));
        await _ctx.Db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Upsert_RejectedProfile_IsResubmittedAsPending()
    {
        var profile = _ctx.AddOwnProfile(TutorStatus.Rejected);

        var result = await UpsertHandler().Handle(ValidUpsert(), Ct);

        result.Value.Created.ShouldBeFalse();
        profile.Status.ShouldBe(TutorStatus.Pending);
        profile.RejectionReason.ShouldBeNull();
        _ctx.Db.DidNotReceive().Add(Arg.Any<TutorProfile>());
    }

    [Fact]
    public async Task Upsert_ApprovedProfile_StaysApproved()
    {
        var profile = _ctx.AddOwnProfile(TutorStatus.Approved);

        var result = await UpsertHandler().Handle(ValidUpsert(rate: 300_000m), Ct);

        result.Value.Profile.Status.ShouldBe(TutorStatus.Approved);
        profile.HourlyRate.ShouldBe(300_000m);
    }

    [Fact]
    public async Task Upsert_DomainViolation_ReturnsValidationErrorWithDomainCode()
    {
        _ctx.AddOwnProfile();

        var result = await UpsertHandler().Handle(ValidUpsert(video: "https://evil.com/x"), Ct);

        result.Error!.Code.ShouldBe("tutor.invalid_intro_video");
        await _ctx.Db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Upsert_Unauthenticated_Fails()
    {
        _ctx.CurrentUser.UserId.Returns((Guid?)null);

        var result = await UpsertHandler().Handle(ValidUpsert(), Ct);

        result.IsFailure.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0, TeachingMode.Online, null, null, "hourlyRate")]
    [InlineData(100_000.5, TeachingMode.Online, null, null, "hourlyRate")]
    [InlineData(20_000_000, TeachingMode.Online, null, null, "hourlyRate")]
    [InlineData(100_000, TeachingMode.Offline, null, null, "area")]
    [InlineData(100_000, TeachingMode.Online, null, "http://youtu.be/x", "introVideoUrl")]
    [InlineData(100_000, (TeachingMode)9, null, null, "teachingMode")]
    public void UpsertValidator_RejectsInvalidInput(
        double rate,
        TeachingMode mode,
        string? area,
        string? video,
        string field
    )
    {
        var result = new UpsertMyTutorProfileCommandValidator().Validate(
            new UpsertMyTutorProfileCommand((decimal)rate, mode, null, 1, area, video)
        );

        result
            .Errors.Select(e => e.PropertyName.ToUpperInvariant())
            .ShouldContain(field.ToUpperInvariant());
    }

    [Fact]
    public void UpsertValidator_AcceptsValidInput() =>
        new UpsertMyTutorProfileCommandValidator().Validate(ValidUpsert()).IsValid.ShouldBeTrue();

    [Fact]
    public async Task SetSubjects_UnknownOrInactiveSubject_Returns400()
    {
        _ctx.AddOwnProfile();
        var inactive = Subject.Create("Âm nhạc", "am-nhac");
        inactive.Deactivate();
        var grade = GradeLevel.Create("THPT", "thpt", 3);
        _ctx.Subjects.Add(inactive);
        _ctx.GradeLevels.Add(grade);

        var result = await SubjectsHandler()
            .Handle(new SetMyTutorSubjectsCommand([new(inactive.Id, grade.Id)]), Ct);

        result.Error!.Code.ShouldBe("tutor.invalid_subject");
    }

    [Fact]
    public async Task SetSubjects_UnknownGradeLevel_Returns400()
    {
        _ctx.AddOwnProfile();
        var math = Subject.Create("Toán", "toan");
        _ctx.Subjects.Add(math);

        var result = await SubjectsHandler()
            .Handle(new SetMyTutorSubjectsCommand([new(math.Id, Guid.CreateVersion7())]), Ct);

        result.Error!.Code.ShouldBe("tutor.invalid_grade_level");
    }

    [Fact]
    public async Task SetSubjects_Valid_ReplacesSetAndReturnsNames()
    {
        var profile = _ctx.AddOwnProfile(TutorStatus.Rejected);
        var (math, english) = (
            Subject.Create("Toán", "toan"),
            Subject.Create("Tiếng Anh", "tieng-anh")
        );
        var grade = GradeLevel.Create("THPT", "thpt", 3);
        _ctx.Subjects.AddRange([math, english]);
        _ctx.GradeLevels.Add(grade);
        profile.AddSubject(math.Id, grade.Id);

        var result = await SubjectsHandler()
            .Handle(new SetMyTutorSubjectsCommand([new(english.Id, grade.Id)]), Ct);

        result.Value.ShouldBe([new TutorSubjectDto(english.Id, "Tiếng Anh", grade.Id, "THPT")]);
        profile.Subjects.Single().SubjectId.ShouldBe(english.Id);
        profile.Status.ShouldBe(TutorStatus.Pending);
    }

    [Fact]
    public void SubjectsValidator_EmptyOrDuplicate_Invalid()
    {
        var validator = new SetMyTutorSubjectsCommandValidator();
        var pair = new TutorSubjectInput(Guid.CreateVersion7(), Guid.CreateVersion7());

        validator.Validate(new SetMyTutorSubjectsCommand([])).IsValid.ShouldBeFalse();
        validator.Validate(new SetMyTutorSubjectsCommand(null)).IsValid.ShouldBeFalse();
        validator.Validate(new SetMyTutorSubjectsCommand([pair, pair])).IsValid.ShouldBeFalse();
        validator.Validate(new SetMyTutorSubjectsCommand([pair])).IsValid.ShouldBeTrue();
    }

    private SetMyTutorSubjectsCommandHandler SubjectsHandler() =>
        new(_ctx.Repository, _ctx.Db, _ctx.Executor, _ctx.CurrentUser);

    private static AvailabilitySlotDto Slot(DayOfWeek day, int from, int to) =>
        new(day, new TimeOnly(from, 0), new TimeOnly(to, 0));

    [Fact]
    public void AvailabilityValidator_OverlapInSameDay_Invalid()
    {
        var result = new ReplaceMyAvailabilityCommandValidator().Validate(
            new ReplaceMyAvailabilityCommand([
                Slot(DayOfWeek.Monday, 8, 11),
                Slot(DayOfWeek.Monday, 10, 12),
            ])
        );

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void AvailabilityValidator_TouchingAndOtherDays_Valid() =>
        new ReplaceMyAvailabilityCommandValidator()
            .Validate(
                new ReplaceMyAvailabilityCommand([
                    Slot(DayOfWeek.Monday, 8, 10),
                    Slot(DayOfWeek.Monday, 10, 12),
                    Slot(DayOfWeek.Tuesday, 9, 11),
                ])
            )
            .IsValid.ShouldBeTrue();

    [Fact]
    public void AvailabilityValidator_OffStepOrReversed_Invalid()
    {
        var validator = new ReplaceMyAvailabilityCommandValidator();

        validator
            .Validate(
                new ReplaceMyAvailabilityCommand([
                    new(DayOfWeek.Monday, new TimeOnly(8, 15), new TimeOnly(9, 0)),
                ])
            )
            .IsValid.ShouldBeFalse();
        validator
            .Validate(new ReplaceMyAvailabilityCommand([Slot(DayOfWeek.Monday, 10, 9)]))
            .IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ReplaceAvailability_ReplacesSlots_AndDomainOverlapReturns400()
    {
        var profile = _ctx.AddOwnProfile();
        var handler = new ReplaceMyAvailabilityCommandHandler(
            _ctx.Repository,
            _ctx.Db,
            _ctx.CurrentUser
        );

        var ok = await handler.Handle(
            new ReplaceMyAvailabilityCommand([Slot(DayOfWeek.Friday, 18, 21)]),
            Ct
        );
        var overlap = await handler.Handle(
            new ReplaceMyAvailabilityCommand([
                Slot(DayOfWeek.Monday, 8, 11),
                Slot(DayOfWeek.Monday, 9, 10),
            ]),
            Ct
        );

        ok.Value.ShouldBe([Slot(DayOfWeek.Friday, 18, 21)]);
        overlap.Error!.Code.ShouldBe("tutor.overlapping_availability");
        profile.Availability.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ReplaceAvailability_ConcurrentWrite_Returns409TutorConcurrencyConflict()
    {
        _ctx.AddOwnProfile();
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns<int>(_ => throw new ConcurrencyConflictException());

        var result = await new ReplaceMyAvailabilityCommandHandler(
            _ctx.Repository,
            _ctx.Db,
            _ctx.CurrentUser
        ).Handle(new ReplaceMyAvailabilityCommand([Slot(DayOfWeek.Friday, 18, 21)]), Ct);

        result.Error!.Code.ShouldBe("tutor.concurrency_conflict");
        result.Error.Type.ShouldBe(TutorPlatform.Application.Common.Results.ErrorType.Conflict);
    }

    [Fact]
    public async Task Approve_ConcurrentWrite_Returns409TutorConcurrencyConflict()
    {
        var profile = _ctx.AddProfile(Guid.CreateVersion7());
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns<int>(_ => throw new ConcurrencyConflictException());

        var result = await new ApproveTutorProfileCommandHandler(
            _ctx.Repository,
            _ctx.Db,
            _notifications
        ).Handle(new ApproveTutorProfileCommand(profile.Id), Ct);

        result.Error!.Code.ShouldBe("tutor.concurrency_conflict");
    }

    [Fact]
    public async Task GetAvailability_ReturnsOwnSlotsOnly()
    {
        var own = _ctx.AddOwnProfile();
        own.ReplaceAvailability([(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(9, 0))]);
        var other = _ctx.AddProfile(Guid.CreateVersion7());
        other.ReplaceAvailability([(DayOfWeek.Sunday, new TimeOnly(8, 0), new TimeOnly(9, 0))]);

        var result = await new GetMyAvailabilityQueryHandler(
            _ctx.Db,
            _ctx.Executor,
            _ctx.CurrentUser
        ).Handle(new GetMyAvailabilityQuery(), Ct);

        result.Value.ShouldBe([Slot(DayOfWeek.Monday, 8, 9)]);
    }

    [Theory]
    [InlineData(TutorStatus.Approved)]
    [InlineData(TutorStatus.Rejected)]
    public async Task Approve_NotPending_ReturnsConflict(TutorStatus status)
    {
        var profile = _ctx.AddProfile(Guid.CreateVersion7(), status);

        var result = await new ApproveTutorProfileCommandHandler(
            _ctx.Repository,
            _ctx.Db,
            _notifications
        ).Handle(new ApproveTutorProfileCommand(profile.Id), Ct);

        result.Error!.Code.ShouldBe("tutor.invalid_status");
        result.Error.Type.ShouldBe(TutorPlatform.Application.Common.Results.ErrorType.Conflict);
    }

    [Fact]
    public async Task Approve_Pending_Approves()
    {
        var profile = _ctx.AddProfile(Guid.CreateVersion7());

        var result = await new ApproveTutorProfileCommandHandler(
            _ctx.Repository,
            _ctx.Db,
            _notifications
        ).Handle(new ApproveTutorProfileCommand(profile.Id), Ct);

        result.IsSuccess.ShouldBeTrue();
        profile.Status.ShouldBe(TutorStatus.Approved);
        var sent = _notifications.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(profile.UserId);
        sent.Type.ShouldBe(
            TutorPlatform.Domain.Notifications.NotificationType.TutorProfileApproved
        );
        sent.Args.TutorProfileId.ShouldBe(profile.Id);
    }

    [Fact]
    public async Task Approve_Unknown_ReturnsNotFound()
    {
        var result = await new ApproveTutorProfileCommandHandler(
            _ctx.Repository,
            _ctx.Db,
            _notifications
        ).Handle(new ApproveTutorProfileCommand(Guid.CreateVersion7()), Ct);

        result.Error!.Code.ShouldBe("tutor.not_found");
    }

    [Fact]
    public async Task Reject_Pending_StoresReason()
    {
        var profile = _ctx.AddProfile(Guid.CreateVersion7());

        var result = await new RejectTutorProfileCommandHandler(
            _ctx.Repository,
            _ctx.Db,
            _notifications
        ).Handle(new RejectTutorProfileCommand(profile.Id, "  Ảnh bằng mờ  "), Ct);

        result.IsSuccess.ShouldBeTrue();
        profile.Status.ShouldBe(TutorStatus.Rejected);
        profile.RejectionReason.ShouldBe("Ảnh bằng mờ");
        var sent = _notifications.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(profile.UserId);
        sent.Type.ShouldBe(
            TutorPlatform.Domain.Notifications.NotificationType.TutorProfileRejected
        );
        sent.Args.Reason.ShouldBe("  Ảnh bằng mờ  ");
    }

    [Fact]
    public void RejectValidator_ReasonRequired()
    {
        var validator = new RejectTutorProfileCommandValidator();

        validator
            .Validate(new RejectTutorProfileCommand(Guid.CreateVersion7(), " "))
            .IsValid.ShouldBeFalse();
        validator
            .Validate(new RejectTutorProfileCommand(Guid.CreateVersion7(), new string('a', 1001)))
            .IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task AdminList_FiltersByStatus_JoinsUserNames_OldestFirst()
    {
        var pending = _ctx.AddProfile(Guid.CreateVersion7());
        _ctx.AddProfile(Guid.CreateVersion7(), TutorStatus.Approved);
        var directory = Substitute.For<IUserDirectory>();
        directory.Users.Returns(
            _ctx.Profiles.Select(p => new DirectoryUser
                {
                    Id = p.UserId,
                    FullName = "GS " + p.Status,
                    Email = $"{p.Status}@example.com",
                })
                .AsQueryable()
        );

        var result = await new ListTutorProfilesQueryHandler(
            _ctx.Db,
            directory,
            _ctx.Executor
        ).Handle(new ListTutorProfilesQuery(TutorStatus.Pending), Ct);

        result.Value.TotalCount.ShouldBe(1);
        var item = result.Value.Items.ShouldHaveSingleItem();
        item.Id.ShouldBe(pending.Id);
        item.FullName.ShouldBe("GS Pending");
        item.Email.ShouldBe("Pending@example.com");
    }
}
