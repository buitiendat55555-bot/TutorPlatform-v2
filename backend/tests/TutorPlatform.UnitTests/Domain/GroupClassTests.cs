using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.GroupClasses;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

/// <summary>Bất biến lớp học nhóm (Đợt 3): tạo hợp lệ, đặt chỗ tới khi đủ, huỷ/đặt lại, đã bắt đầu, huỷ lớp; phòng 1-1/nhóm.</summary>
public class GroupClassTests
{
    private static readonly Guid TutorUser = Guid.CreateVersion7();
    private static readonly DateTimeOffset Start = Now.AddDays(2);

    private static GroupClass New(int capacity = 2, int minutes = 60) =>
        GroupClass.Create(
            Guid.CreateVersion7(),
            TutorUser,
            Guid.CreateVersion7(),
            "  Ôn tập  ",
            null,
            Start,
            minutes,
            capacity,
            100_000m,
            Now
        );

    [Fact]
    public void Create_TrimsTitle_ComputesEnd_IsOpen()
    {
        var g = New(minutes: 90);
        g.Title.ShouldBe("Ôn tập");
        g.EndsAt.ShouldBe(Start.AddMinutes(90));
        g.Status.ShouldBe(GroupClassStatus.Open);
        g.ActiveCount.ShouldBe(0);
    }

    [Theory]
    [InlineData(1, 60, 0)]
    [InlineData(5, 60, 0)]
    [InlineData(2, 20, 0)]
    [InlineData(2, 200, 0)]
    [InlineData(2, 60, -1)]
    [InlineData(2, 60, 10.5)]
    [InlineData(2, 60, 6_000_000)]
    public void Create_Invalid_Throws(int capacity, int minutes, double price) =>
        Should.Throw<DomainException>(() =>
            GroupClass.Create(
                Guid.CreateVersion7(),
                TutorUser,
                Guid.CreateVersion7(),
                "Lớp",
                null,
                Start,
                minutes,
                capacity,
                (decimal)price,
                Now
            )
        );

    [Fact]
    public void Create_InPast_Throws() =>
        Should.Throw<DomainException>(() =>
            GroupClass.Create(
                Guid.CreateVersion7(),
                TutorUser,
                Guid.CreateVersion7(),
                "Lớp",
                null,
                Now,
                60,
                2,
                0,
                Now
            )
        );

    [Fact]
    public void Enroll_UntilFull_Leave_Reenroll_ReusesRow()
    {
        var g = New(capacity: 2);
        var a = Guid.CreateVersion7();
        var b = Guid.CreateVersion7();
        g.Enroll(a, Now).ShouldBe(EnrollOutcome.Enrolled);
        g.Enroll(a, Now).ShouldBe(EnrollOutcome.AlreadyEnrolled);
        g.Enroll(b, Now).ShouldBe(EnrollOutcome.Enrolled);
        g.Enroll(Guid.CreateVersion7(), Now).ShouldBe(EnrollOutcome.Full);
        g.Enroll(TutorUser, Now).ShouldBe(EnrollOutcome.IsTutor);

        g.Leave(a, Now).ShouldBe(LeaveOutcome.Left);
        g.Leave(a, Now).ShouldBe(LeaveOutcome.NotEnrolled);
        g.IsMember(a).ShouldBeFalse();
        g.IsMember(TutorUser).ShouldBeTrue();
        g.Enroll(a, Now).ShouldBe(EnrollOutcome.Enrolled);
        g.Enrollments.Count.ShouldBe(2);
        g.ActiveStudentIds.ShouldBe([a, b], ignoreOrder: true);
    }

    [Fact]
    public void AfterStart_NoEnrollOrLeave_CancelUntilEnd()
    {
        var g = New();
        var a = Guid.CreateVersion7();
        g.Enroll(a, Now);
        g.Enroll(Guid.CreateVersion7(), Start).ShouldBe(EnrollOutcome.Started);
        g.Leave(a, Start).ShouldBe(LeaveOutcome.Started);

        g.Cancel(g.EndsAt).ShouldBeFalse();
        g.Cancel(Start).ShouldBeTrue();
        g.Status.ShouldBe(GroupClassStatus.Cancelled);
        g.Cancel(Start).ShouldBeFalse();
        g.Enroll(Guid.CreateVersion7(), Now).ShouldBe(EnrollOutcome.Closed);
    }

    [Fact]
    public void RoomRef_SnapshotAndLecture_BelongToExactlyOneRoom()
    {
        var group = Guid.CreateVersion7();
        var snapshot = WhiteboardSnapshot.Create(
            ClassroomRoomRef.Group(group),
            TutorUser,
            WhiteboardSnapshotReason.Manual,
            "{}",
            0,
            Now
        );
        snapshot.GroupClassId.ShouldBe(group);
        snapshot.BookingSessionId.ShouldBeNull();
        snapshot.RoomId.ShouldBe(group);

        var session = Guid.CreateVersion7();
        var lecture = LectureSegment.Create(
            session,
            TutorUser,
            Now,
            Now.AddSeconds(20),
            "Đạo hàm",
            Now
        );
        lecture.BookingSessionId.ShouldBe(session);
        lecture.GroupClassId.ShouldBeNull();
        lecture.RoomId.ShouldBe(session);
    }
}
