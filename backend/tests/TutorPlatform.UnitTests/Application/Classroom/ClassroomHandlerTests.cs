using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.UnitTests.Domain;

namespace TutorPlatform.UnitTests.Application.Classroom;

/// <summary>
/// Handler phòng học (R9–R10) với <see cref="WhiteboardStore"/> thật: kiểm phòng theo kết nối, cửa sổ giờ sau khi join,
/// tần suất; signal chỉ tới kết nối của đối phương; rời phòng (PeerLeft một lần, lưu ảnh chụp khi người cuối rời, lưu
/// lỗi thì giữ phòng); xoá bảng trống không lưu ảnh chụp.
/// </summary>
public class ClassroomHandlerTests
{
    private static readonly DateTimeOffset Until = DomainTestData.Now.AddHours(2);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _time = new(DomainTestData.Now);
    private readonly WhiteboardStore _store = new();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly IAppDbContext _db = Substitute.For<IAppDbContext>();
    private readonly ClassroomRateLimiter _limiter;
    private readonly Guid _session = Guid.NewGuid();
    private readonly ClassroomParticipantDto _student = new(Guid.NewGuid(), "Học viên");
    private readonly ClassroomParticipantDto _tutor = new(Guid.NewGuid(), "Gia sư");

    public ClassroomHandlerTests()
    {
        _limiter = new ClassroomRateLimiter(
            new ClassroomSettings(drawEventsPerSecond: 3, signalEventsPerSecond: 2),
            _time
        );
    }

    private void As(ClassroomParticipantDto who) => _currentUser.UserId.Returns(who.UserId);

    private void Join(string connection, ClassroomParticipantDto who, Guid? session = null) =>
        _store
            .Join(session ?? _session, Until, connection, who, null)
            .Status.ShouldBe(JoinRoomStatus.Joined);

    private ClassroomRoomGuard Guard() => new(_store, _limiter, _currentUser, _time);

    private WhiteboardSnapshots Snapshots() =>
        new(_db, new EfQueryExecutor(), _time, NullLogger<WhiteboardSnapshots>.Instance);

    [Fact]
    public void Guard_RequiresSameConnectionSameSessionSameUser()
    {
        Join("s1", _student);
        var otherSession = Guid.NewGuid();
        As(_student);

        Guard().Require(_session, "s1", ClassroomEventKind.Draw).IsSuccess.ShouldBeTrue();
        Guard()
            .Require(otherSession, "s1", ClassroomEventKind.Draw)
            .Error.ShouldBe(ClassroomErrors.NotJoined);
        Guard()
            .Require(_session, "khong-co", ClassroomEventKind.Draw)
            .Error.ShouldBe(ClassroomErrors.NotJoined);
        Guard()
            .Require(_session, string.Empty, ClassroomEventKind.Draw)
            .Error.ShouldBe(ClassroomErrors.NotJoined);

        // Người khác dùng connectionId của học viên (không thể qua hub, nhưng guard vẫn phải chặn).
        As(_tutor);
        Guard()
            .Require(_session, "s1", ClassroomEventKind.Draw)
            .Error.ShouldBe(ClassroomErrors.NotJoined);

        _currentUser.UserId.Returns((Guid?)null);
        Guard().Require(_session, "s1", ClassroomEventKind.Draw).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Guard_WindowEndIsInclusive_ThenOutsideWindow()
    {
        Join("s1", _student);
        As(_student);

        _time.SetUtcNow(Until);
        Guard().Require(_session, "s1", ClassroomEventKind.Signal).IsSuccess.ShouldBeTrue();

        _time.Advance(TimeSpan.FromMilliseconds(1));
        Guard()
            .Require(_session, "s1", ClassroomEventKind.Signal)
            .Error.ShouldBe(ClassroomErrors.OutsideWindow);
    }

    [Fact]
    public void Guard_RateLimitsPerConnection_NotPerUser()
    {
        Join("s1", _student);
        Join("s2", _student);
        As(_student);

        for (var i = 0; i < 3; i++)
        {
            Guard().Require(_session, "s1", ClassroomEventKind.Draw).IsSuccess.ShouldBeTrue();
        }

        Guard()
            .Require(_session, "s1", ClassroomEventKind.Draw)
            .Error.ShouldBe(ClassroomErrors.RateLimited);
        Guard().Require(_session, "s2", ClassroomEventKind.Draw).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task SendSignal_RecipientsAreOnlyCounterpartConnections()
    {
        Join("s1", _student);
        Join("s2", _student);
        Join("t1", _tutor);
        // Người của phòng khác không bao giờ là người nhận.
        var stranger = new ClassroomParticipantDto(Guid.NewGuid(), "Lạ");
        Join("x1", stranger, Guid.NewGuid());
        var handler = new SendSignalCommandHandler(Guard(), _store);

        As(_student);
        var fromStudent = await handler.Handle(
            new SendSignalCommand(
                _session,
                "s1",
                "offer",
                JsonSerializer.SerializeToElement(new { sdp = "o" })
            ),
            Ct
        );
        fromStudent.Value.RecipientConnectionIds.ShouldBe(["t1"]);
        fromStudent.Value.Signal.FromUserId.ShouldBe(_student.UserId);
        fromStudent.Value.Signal.Payload!.Value.GetProperty("sdp").GetString().ShouldBe("o");

        As(_tutor);
        var fromTutor = await handler.Handle(
            new SendSignalCommand(_session, "t1", "hangup", default),
            Ct
        );
        fromTutor.Value.RecipientConnectionIds.ShouldBe(["s1", "s2"], ignoreOrder: true);
        fromTutor.Value.Signal.Payload.ShouldBeNull();
    }

    [Fact]
    public async Task SendSignal_CounterpartNotInRoom_NoRecipients()
    {
        Join("s1", _student);
        As(_student);

        var result = await new SendSignalCommandHandler(Guard(), _store).Handle(
            new SendSignalCommand(_session, "s1", "offer", default),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
        result.Value.RecipientConnectionIds.ShouldBeEmpty();
    }

    [Fact]
    public async Task Leave_WithWrongSession_IsRejected_AndConnectionStaysInRoom()
    {
        Join("s1", _student);
        var handler = new LeaveClassroomCommandHandler(_store, _limiter, Snapshots());

        (await handler.Handle(new LeaveClassroomCommand("s1", Guid.NewGuid()), Ct)).Error.ShouldBe(
            ClassroomErrors.NotJoined
        );
        _store.GetMembership("s1")!.SessionId.ShouldBe(_session);

        // Ngắt kết nối khi không ở phòng nào: thành công, không có gì.
        var none = await handler.Handle(new LeaveClassroomCommand("khong-co"), Ct);
        none.Value.SessionId.ShouldBeNull();
        none.Value.PeerLeft.ShouldBeNull();
    }

    [Fact]
    public async Task Leave_PeerLeftOnlyWhenUsersLastConnectionLeaves_LastOneSavesSnapshot()
    {
        Join("s1", _student);
        Join("s2", _student);
        Join("t1", _tutor);
        _store.AddStroke("s1", _session, Strokes.Pen("a")).ShouldBe(AddStrokeStatus.Added);
        var handler = new LeaveClassroomCommandHandler(_store, _limiter, Snapshots());

        (
            await handler.Handle(new LeaveClassroomCommand("s1", _session), Ct)
        ).Value.PeerLeft.ShouldBeNull();
        (await handler.Handle(new LeaveClassroomCommand("s2"), Ct)).Value.PeerLeft.ShouldBe(
            new PeerLeftDto(_session, _student.UserId)
        );
        _db.DidNotReceive().Add(Arg.Any<WhiteboardSnapshot>());

        (await handler.Handle(new LeaveClassroomCommand("t1"), Ct)).Value.PeerLeft.ShouldBe(
            new PeerLeftDto(_session, _tutor.UserId)
        );
        _db.Received(1)
            .Add(
                Arg.Is<WhiteboardSnapshot>(s =>
                    s.Reason == WhiteboardSnapshotReason.RoomClosed
                    && s.StrokeCount == 1
                    && s.BookingSessionId == _session
                )
            );
        _store.HasRoom(_session).ShouldBeFalse();
    }

    [Fact]
    public async Task Leave_LastOne_SnapshotSaveFails_KeepsRoomWithStrokes()
    {
        Join("t1", _tutor);
        _store.AddStroke("t1", _session, Strokes.Pen("a")).ShouldBe(AddStrokeStatus.Added);
        _db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException("mất kết nối"));
        var handler = new LeaveClassroomCommandHandler(_store, _limiter, Snapshots());

        var left = await handler.Handle(new LeaveClassroomCommand("t1"), Ct);

        left.IsSuccess.ShouldBeTrue();
        _store.HasRoom(_session).ShouldBeTrue();
        Join("t2", _tutor);
        _store.GetState(_session)!.Strokes.Select(s => s.Id).ShouldBe(["a"]);
    }

    [Fact]
    public async Task ClearBoard_EmptyBoard_SavesNoSnapshot_NonEmptySavesCleared()
    {
        Join("t1", _tutor);
        As(_tutor);
        var handler = new ClearBoardCommandHandler(Guard(), _store, Snapshots());

        (await handler.Handle(new ClearBoardCommand(_session, "t1"), Ct)).IsSuccess.ShouldBeTrue();
        _db.DidNotReceive().Add(Arg.Any<WhiteboardSnapshot>());

        _store.AddStroke("t1", _session, Strokes.Pen("a"));
        (await handler.Handle(new ClearBoardCommand(_session, "t1"), Ct)).IsSuccess.ShouldBeTrue();
        _db.Received(1)
            .Add(Arg.Is<WhiteboardSnapshot>(s => s.Reason == WhiteboardSnapshotReason.Cleared));
        _store.GetState(_session)!.Strokes.ShouldBeEmpty();
    }

    [Fact]
    public async Task ClearBoard_SnapshotFails_BoardIsNotCleared()
    {
        Join("t1", _tutor);
        As(_tutor);
        _store.AddStroke("t1", _session, Strokes.Pen("a"));
        _db.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("lỗi"));
        var handler = new ClearBoardCommandHandler(Guard(), _store, Snapshots());

        await Should.ThrowAsync<IOException>(async () =>
            await handler.Handle(new ClearBoardCommand(_session, "t1"), Ct)
        );

        _store.GetState(_session)!.Strokes.Select(s => s.Id).ShouldBe(["a"]);
    }

    [Fact]
    public async Task DrawAndUndo_ResultsAndErrors()
    {
        Join("s1", _student);
        As(_student);
        var draw = new DrawStrokeCommandHandler(Guard(), _store);
        var undo = new UndoStrokeCommandHandler(Guard(), _store);

        var drawn = await draw.Handle(new DrawStrokeCommand(_session, "s1", Strokes.Pen("a")), Ct);
        drawn.Value.SessionId.ShouldBe(_session);
        drawn.Value.UserId.ShouldBe(_student.UserId);
        drawn.Value.Stroke.Id.ShouldBe("a");
        (
            await draw.Handle(new DrawStrokeCommand(_session, "s1", Strokes.Pen("a")), Ct)
        ).Error.ShouldBe(ClassroomErrors.DuplicateStroke);
        // Giới hạn 3 sự kiện/giây theo kết nối: sang giây mới.
        _time.Advance(TimeSpan.FromSeconds(1));
        (await undo.Handle(new UndoStrokeCommand(_session, "s1", "khong-co"), Ct)).Error.ShouldBe(
            ClassroomErrors.StrokeNotFound
        );
        (await undo.Handle(new UndoStrokeCommand(_session, "s1", "a"), Ct)).Value.StrokeId.ShouldBe(
            "a"
        );

        // Kết nối của phòng khác vẽ vào phòng này ⇒ NotJoined, bảng không đổi.
        Join("s9", _student, Guid.NewGuid());
        (
            await draw.Handle(new DrawStrokeCommand(_session, "s9", Strokes.Pen("b")), Ct)
        ).Error.ShouldBe(ClassroomErrors.NotJoined);
        _store.GetState(_session)!.Strokes.ShouldBeEmpty();
    }
}
