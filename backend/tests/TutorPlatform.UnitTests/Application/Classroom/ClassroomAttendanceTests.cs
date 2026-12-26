using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.UnitTests.Domain;

namespace TutorPlatform.UnitTests.Application.Classroom;

/// <summary>Nhắc treo máy (ADR 0030): quyền theo vai trò, ngưỡng, chỉ gia sư thấy báo cáo, vòng đời trạng thái.</summary>
public class ClassroomAttendanceTests
{
    private static readonly DateTimeOffset Until = DomainTestData.Now.AddHours(2);
    private static readonly AttendanceReport Fine = new(AttendanceCameraStates.Ok, 0, false, 0);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _time = new(DomainTestData.Now);
    private readonly WhiteboardStore _store = new();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ClassroomRateLimiter _limiter;
    private readonly Guid _session = Guid.NewGuid();
    private readonly ClassroomParticipantDto _student = new(Guid.NewGuid(), "Học viên");
    private readonly ClassroomParticipantDto _tutor = new(Guid.NewGuid(), "Gia sư");

    public ClassroomAttendanceTests()
    {
        _limiter = new ClassroomRateLimiter(ClassroomSettings.Default, _time);
        _store.Join(_session, Until, "s1", _student, []);
        _store.Join(_session, Until, "t1", _tutor, []);
        _store.RememberTutor(_session, _tutor.UserId);
    }

    private ClassroomRoomGuard Guard(ClassroomParticipantDto who)
    {
        _currentUser.UserId.Returns(who.UserId);
        return new(_store, _limiter, new FakeAvailability(), _currentUser, _time);
    }

    private Task<Result<AttendanceWatchDto>> Set(
        ClassroomParticipantDto who,
        string connection,
        int? camera,
        int? idle,
        bool appExit = false
    ) =>
        new SetAttendanceWatchCommandHandler(Guard(who), _store)
            .Handle(
                new SetAttendanceWatchCommand(
                    _session,
                    connection,
                    new AttendanceWatchRequest(camera, idle, appExit)
                ),
                Ct
            )
            .AsTask();

    private Task<Result<AttendanceDelivery>> Report(
        ClassroomParticipantDto who,
        string connection,
        AttendanceReport report
    ) =>
        new ReportAttendanceCommandHandler(Guard(who), _store, _time)
            .Handle(new ReportAttendanceCommand(_session, connection, report), Ct)
            .AsTask();

    private async Task<AttendanceStateDto> Get(ClassroomParticipantDto who, string connection) =>
        (
            await new GetAttendanceQueryHandler(Guard(who), _store, _time).Handle(
                new GetAttendanceQuery(_session, connection),
                Ct
            )
        ).Value;

    [Fact]
    public async Task Watch_OffByDefault_TutorSets_BothNullTurnsOff_RevisionGrows()
    {
        (await Get(_tutor, "t1")).Watch.ShouldBe(
            new AttendanceWatchDto(_session, false, null, null, false, 0)
        );
        (await Set(_tutor, "t1", 15, null)).Value.ShouldBe(
            new AttendanceWatchDto(_session, true, 15, null, false, 1)
        );
        (await Get(_student, "s1")).Watch.CameraMinutes.ShouldBe(15);
        (await Set(_tutor, "t1", null, null)).Value.ShouldBe(
            new AttendanceWatchDto(_session, false, null, null, false, 2)
        );
    }

    [Fact]
    public async Task Roles_StudentCannotSet_TutorCannotReport_OutsiderCannotDoEither()
    {
        (await Set(_student, "s1", 15, 10)).Error.ShouldBe(ClassroomErrors.AttendanceTutorOnly);
        (await Set(_tutor, "t1", 15, 10)).IsSuccess.ShouldBeTrue();
        (await Report(_tutor, "t1", Fine)).Error.ShouldBe(ClassroomErrors.AttendanceStudentsOnly);
        // Mượn kết nối của người khác cũng không được.
        (await Report(_tutor, "s1", Fine)).Error.ShouldBe(ClassroomErrors.NotJoined);
        (await Set(_tutor, "khong-co", 15, 10)).Error.ShouldBe(ClassroomErrors.NotJoined);
    }

    [Fact]
    public async Task Report_GoesToEveryTutorDevice_NotToOtherStudents_AgeGrows()
    {
        var other = new ClassroomParticipantDto(Guid.NewGuid(), "Học viên 2");
        _store.Join(_session, Until, "s2", other, []);
        _store.Join(_session, Until, "t2", _tutor, []);
        await Set(_tutor, "t1", 15, 10);

        var sent = await Report(
            _student,
            "s1",
            new AttendanceReport(AttendanceCameraStates.Away, 900, true, 600)
        );
        sent.Value.TutorConnectionIds.ShouldBe(["t1", "t2"], ignoreOrder: true);
        sent.Value.Student.ShouldBe(
            new StudentAttendanceDto(_session, _student.UserId, "away", 900, true, 600, false, 0, 0)
        );

        _time.Advance(TimeSpan.FromSeconds(40));
        (await Get(_tutor, "t1")).Students.ShouldHaveSingleItem().AgeSeconds.ShouldBe(40);
        (await Get(other, "s2")).Students.ShouldBeEmpty();
    }

    [Fact]
    public async Task AppExit_AloneKeepsWatchOn_AndLeftAppReachesTutor()
    {
        (await Set(_tutor, "t1", null, null, appExit: true)).Value.ShouldBe(
            new AttendanceWatchDto(_session, true, null, null, true, 1)
        );
        var sent = await Report(_student, "s1", Fine with { LeftApp = true, LeftSeconds = 3 });
        sent.Value.Student.ShouldNotBeNull();
        sent.Value.Student.LeftApp.ShouldBeTrue();
        sent.Value.Student.LeftSeconds.ShouldBe(3);
        new ReportAttendanceCommandValidator()
            .Validate(
                new ReportAttendanceCommand(_session, "s1", Fine with { LeftSeconds = 86_401 })
            )
            .IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task LeftApp_KeptWhenConnectionDrops_ClearedWhenStudentComesBack()
    {
        await Set(_tutor, "t1", null, null, appExit: true);
        await Report(_student, "s1", Fine with { LeftApp = true });
        _store.Leave("s1");
        (await Get(_tutor, "t1")).Students.ShouldHaveSingleItem().LeftApp.ShouldBeTrue();
        _store.Join(_session, Until, "s2", _student, []);
        (await Get(_tutor, "t1")).Students.ShouldBeEmpty();
    }

    [Fact]
    public async Task Report_IgnoredWhenWatchOff_OrFromReplacedDevice()
    {
        (await Report(_student, "s1", Fine)).Value.Student.ShouldBeNull();

        await Set(_tutor, "t1", 15, 10);
        // Máy vào sau giữ video; máy cũ để không trên bàn không được báo là treo máy.
        _store.Join(_session, Until, "s1b", _student, []);
        (await Report(_student, "s1", Fine)).Value.Student.ShouldBeNull();
        (await Report(_student, "s1b", Fine)).Value.Student.ShouldNotBeNull();
    }

    [Fact]
    public async Task Reports_ClearedWhenThresholdChanges_AndWhenStudentLeaves()
    {
        await Set(_tutor, "t1", 15, 10);
        await Report(_student, "s1", Fine);
        await Set(_tutor, "t1", 5, 10);
        (await Get(_tutor, "t1")).Students.ShouldBeEmpty();

        await Report(_student, "s1", Fine);
        (await Get(_tutor, "t1")).Students.Count.ShouldBe(1);
        _store.Leave("s1");
        (await Get(_tutor, "t1")).Students.ShouldBeEmpty();
    }

    [Fact]
    public async Task Report_RateLimited()
    {
        await Set(_tutor, "t1", 15, 10);
        for (var i = 0; i < ClassroomRateLimiter.AttendanceEventsPerSecond; i++)
        {
            (await Report(_student, "s1", Fine)).IsSuccess.ShouldBeTrue();
        }

        (await Report(_student, "s1", Fine)).Error.ShouldBe(ClassroomErrors.RateLimited);
    }

    [Theory]
    [InlineData(1, 60, true)]
    [InlineData(null, 10, true)]
    [InlineData(null, null, true)]
    [InlineData(0, 10, false)]
    [InlineData(15, 61, false)]
    public void Watch_Validator_Ranges(int? camera, int? idle, bool valid) =>
        new SetAttendanceWatchCommandValidator()
            .Validate(
                new SetAttendanceWatchCommand(
                    _session,
                    "t1",
                    new AttendanceWatchRequest(camera, idle)
                )
            )
            .IsValid.ShouldBe(valid);

    [Theory]
    [InlineData("ok", 0, 0, true)]
    [InlineData("unavailable", 0, 0, true)]
    [InlineData("AWAY", 0, 0, false)]
    [InlineData(null, 0, 0, false)]
    [InlineData("away", -1, 0, false)]
    [InlineData("away", 0, 86_401, false)]
    public void Report_Validator(string? camera, int cameraSeconds, int idleSeconds, bool valid) =>
        new ReportAttendanceCommandValidator()
            .Validate(
                new ReportAttendanceCommand(
                    _session,
                    "s1",
                    new AttendanceReport(camera, cameraSeconds, true, idleSeconds)
                )
            )
            .IsValid.ShouldBe(valid);
}
