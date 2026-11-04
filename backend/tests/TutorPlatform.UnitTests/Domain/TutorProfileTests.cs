using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.UnitTests.Domain;

public class TutorProfileTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private static TutorProfile CreateValid(
        decimal hourlyRate = 200_000m,
        TeachingMode mode = TeachingMode.Online,
        string? area = null
    ) =>
        TutorProfile.Create(
            UserId,
            hourlyRate,
            mode,
            bio: "  Giáo viên Toán THPT  ",
            yearsOfExperience: 5,
            area: area
        );

    [Fact]
    public void Create_Valid_IsPending()
    {
        var profile = CreateValid();

        profile.Id.ShouldNotBe(Guid.Empty);
        profile.UserId.ShouldBe(UserId);
        profile.Status.ShouldBe(TutorStatus.Pending);
        profile.HourlyRate.ShouldBe(200_000m);
        profile.Bio.ShouldBe("Giáo viên Toán THPT");
        profile.YearsOfExperience.ShouldBe(5);
        profile.RejectionReason.ShouldBeNull();
        profile.Subjects.ShouldBeEmpty();
    }

    /// <summary>Tiền dùng decimal cả trong dữ liệu test (InlineData không nhận decimal → TheoryData).</summary>
    public static TheoryData<decimal> InvalidHourlyRates =>
        [0m, -1m, 150_000.5m, 0.1m, TutorProfile.MaxHourlyRate + 1m, 100_000_001m];

    [Theory]
    [MemberData(nameof(InvalidHourlyRates))]
    public void Create_InvalidHourlyRate_Throws(decimal rate)
    {
        var ex = Should.Throw<DomainException>(() => CreateValid(hourlyRate: rate));

        ex.Code.ShouldBe("tutor.invalid_hourly_rate");
    }

    [Fact]
    public void Create_AtMaxHourlyRate_Succeeds()
    {
        CreateValid(hourlyRate: TutorProfile.MaxHourlyRate).HourlyRate.ShouldBe(10_000_000m);
    }

    [Fact]
    public void Create_EmptyUserId_Throws()
    {
        Should.Throw<DomainException>(() =>
            TutorProfile.Create(Guid.Empty, 100_000m, TeachingMode.Online)
        );
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(81)]
    public void Create_InvalidExperience_Throws(int years)
    {
        Should.Throw<DomainException>(() =>
            TutorProfile.Create(UserId, 100_000m, TeachingMode.Online, yearsOfExperience: years)
        );
    }

    [Fact]
    public void Create_UndefinedTeachingMode_Throws()
    {
        Should.Throw<DomainException>(() => CreateValid(mode: (TeachingMode)99));
    }

    [Theory]
    [InlineData(TeachingMode.Offline)]
    [InlineData(TeachingMode.Both)]
    public void Create_OfflineWithoutArea_Throws(TeachingMode mode)
    {
        var ex = Should.Throw<DomainException>(() => CreateValid(mode: mode, area: "  "));

        ex.Code.ShouldBe("tutor.area_required");
    }

    [Fact]
    public void Create_OfflineWithArea_Succeeds()
    {
        var profile = CreateValid(mode: TeachingMode.Offline, area: "Quận 1, TP.HCM");

        profile.TeachingMode.ShouldBe(TeachingMode.Offline);
        profile.Area.ShouldBe("Quận 1, TP.HCM");
    }

    [Fact]
    public void Approve_FromPending_IsApproved()
    {
        var profile = CreateValid();

        profile.Approve();

        profile.Status.ShouldBe(TutorStatus.Approved);
    }

    [Fact]
    public void Reject_FromPending_StoresReason()
    {
        var profile = CreateValid();

        profile.Reject("  Thiếu bằng cấp  ");

        profile.Status.ShouldBe(TutorStatus.Rejected);
        profile.RejectionReason.ShouldBe("Thiếu bằng cấp");
    }

    [Fact]
    public void Reject_WithoutReason_Throws()
    {
        var profile = CreateValid();

        Should.Throw<DomainException>(() => profile.Reject(" "));
        profile.Status.ShouldBe(TutorStatus.Pending);
    }

    [Fact]
    public void Approve_WhenNotPending_Throws()
    {
        var approved = CreateValid();
        approved.Approve();
        var rejected = CreateValid();
        rejected.Reject("Không đạt");

        Should.Throw<DomainException>(approved.Approve).Code.ShouldBe("tutor.invalid_status");
        Should.Throw<DomainException>(rejected.Approve).Code.ShouldBe("tutor.invalid_status");
    }

    [Fact]
    public void Reject_WhenNotPending_Throws()
    {
        var profile = CreateValid();
        profile.Approve();

        Should
            .Throw<DomainException>(() => profile.Reject("x"))
            .Code.ShouldBe("tutor.invalid_status");
        profile.Status.ShouldBe(TutorStatus.Approved);
    }

    [Fact]
    public void ChangeHourlyRate_ValidatesAmount()
    {
        var profile = CreateValid();

        profile.ChangeHourlyRate(350_000m);
        profile.HourlyRate.ShouldBe(350_000m);

        Should.Throw<DomainException>(() => profile.ChangeHourlyRate(0m));
        profile.HourlyRate.ShouldBe(350_000m);
    }

    [Fact]
    public void AddSubject_AddsOnce_AndRejectsDuplicate()
    {
        var profile = CreateValid();
        var subjectId = Guid.NewGuid();
        var gradeId = Guid.NewGuid();

        profile.AddSubject(subjectId, gradeId);

        profile.Subjects.Count.ShouldBe(1);
        profile.Subjects.Single().TutorProfileId.ShouldBe(profile.Id);
        profile.Subjects.Single().SubjectId.ShouldBe(subjectId);
        profile.Subjects.Single().GradeLevelId.ShouldBe(gradeId);
        Should
            .Throw<DomainException>(() => profile.AddSubject(subjectId, gradeId))
            .Code.ShouldBe("tutor.duplicate_subject");
    }

    [Fact]
    public void AddSubject_SameSubjectOtherGrade_IsAllowed_AndRemoveWorks()
    {
        var profile = CreateValid();
        var subjectId = Guid.NewGuid();
        var grade1 = Guid.NewGuid();
        var grade2 = Guid.NewGuid();

        profile.AddSubject(subjectId, grade1);
        profile.AddSubject(subjectId, grade2);
        profile.RemoveSubject(subjectId, grade1);

        profile.Subjects.ShouldHaveSingleItem().GradeLevelId.ShouldBe(grade2);
    }

    [Fact]
    public void AddSubject_EmptyIds_Throws()
    {
        var profile = CreateValid();

        Should.Throw<DomainException>(() => profile.AddSubject(Guid.Empty, Guid.NewGuid()));
        Should.Throw<DomainException>(() => profile.AddSubject(Guid.NewGuid(), Guid.Empty));
    }
}
