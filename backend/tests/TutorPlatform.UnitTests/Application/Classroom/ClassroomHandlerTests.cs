using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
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
    private readonly FakeAvailability _availability = new();
    private readonly List<WhiteboardSnapshot> _snapshots = [];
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
        _db.WhiteboardSnapshots.Returns(_ => _snapshots.AsQueryable());
        _db.When(d => d.Add(Arg.Any<WhiteboardSnapshot>()))
            .Do(ci => _snapshots.Add(ci.Arg<WhiteboardSnapshot>()));
        _db.When(d => d.Remove(Arg.Any<WhiteboardSnapshot>()))
            .Do(ci => _snapshots.Remove(ci.Arg<WhiteboardSnapshot>()));
    }

    private void As(ClassroomParticipantDto who) => _currentUser.UserId.Returns(who.UserId);

    private void Join(string connection, ClassroomParticipantDto who, Guid? session = null) =>
        _store
            .Join(session ?? _session, Until, connection, who, null)
            .Status.ShouldBe(JoinRoomStatus.Joined);

    private ClassroomRoomGuard Guard() => new(_store, _limiter, _availability, _currentUser, _time);

    private Task<Result<ClassroomMembership>> Require(
        string connection,
        ClassroomEventKind kind = ClassroomEventKind.Draw,
        Guid? session = null
    ) => Guard().RequireAsync(session ?? _session, connection, kind, Ct).AsTask();

    private WhiteboardSnapshots Snapshots(ClassroomSettings? settings = null) =>
        new(_db, new EfQueryExecutor(), _time, NullLogger<WhiteboardSnapshots>.Instance, settings);

    [Fact]
    public void RateLimit_ReactionsDoNotConsumeLiveQuizAnswers()
    {
        // Đợt 9: trả lời kiểm tra nhanh từng chung giới hạn với thả cảm xúc ⇒ bấm cảm xúc xong trả lời bị 429.
        var user = _student.UserId;
        for (var i = 0; i < ClassroomRateLimiter.ReactionEventsPerSecond; i++)
        {
            _limiter.TryAcquire(user, _session, ClassroomEventKind.Reaction).ShouldBeTrue();
        }

        _limiter.TryAcquire(user, _session, ClassroomEventKind.Reaction).ShouldBeFalse();
        _limiter.TryAcquire(user, _session, ClassroomEventKind.LiveQuiz).ShouldBeTrue();
    }

    [Fact]
    public async Task Guard_RequiresSameConnectionSameSessionSameUser()
    {
        Join("s1", _student);
        var otherSession = Guid.NewGuid();
        As(_student);

        (await Require("s1")).IsSuccess.ShouldBeTrue();
        (await Require("s1", session: otherSession)).Error.ShouldBe(ClassroomErrors.NotJoined);
        (await Require("khong-co")).Error.ShouldBe(ClassroomErrors.NotJoined);
        (await Require(string.Empty)).Error.ShouldBe(ClassroomErrors.NotJoined);

        // Người khác dùng connectionId của học viên (không thể qua hub, nhưng guard vẫn phải chặn).
        As(_tutor);
        (await Require("s1")).Error.ShouldBe(ClassroomErrors.NotJoined);

        _currentUser.UserId.Returns((Guid?)null);
        (await Require("s1")).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public async Task Guard_WindowEndIsInclusive_ThenOutsideWindow()
    {
        Join("s1", _student);
        As(_student);

        _time.SetUtcNow(Until);
        (await Require("s1", ClassroomEventKind.Signal)).IsSuccess.ShouldBeTrue();

        _time.Advance(TimeSpan.FromMilliseconds(1));
        (await Require("s1", ClassroomEventKind.Signal)).Error.ShouldBe(
            ClassroomErrors.OutsideWindow
        );
    }

    [Fact]
    public async Task Guard_RateLimitsPerUserAndSession_SharedAcrossConnections()
    {
        Join("s1", _student);
        Join("s2", _student);
        Join("t1", _tutor);
        As(_student);

        for (var i = 0; i < 3; i++)
        {
            (await Require("s1")).IsSuccess.ShouldBeTrue();
        }

        // Kết nối thứ hai của cùng người không có hạn mức riêng.
        (await Require("s1")).Error.ShouldBe(ClassroomErrors.RateLimited);
        (await Require("s2")).Error.ShouldBe(ClassroomErrors.RateLimited);

        // Người khác trong phòng có hạn mức riêng.
        As(_tutor);
        (await Require("t1")).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Guard_BookingNoLongerAvailable_IsRejected()
    {
        Join("s1", _student);
        As(_student);
        _availability.Unavailable.Add(_session);

        (await Require("s1")).Error.ShouldBe(ClassroomErrors.SessionUnavailable);
    }

    [Fact]
    public async Task SendSignal_RecipientsAreOnlyCounterpartMediaConnection()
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
                "s2",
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
        // Hai thiết bị của học viên: chỉ thiết bị vào sau (s2) giữ video.
        fromTutor.Value.RecipientConnectionIds.ShouldBe(["s2"]);

        As(_student);
        var fromOldDevice = await handler.Handle(
            new SendSignalCommand(_session, "s1", "answer", default),
            Ct
        );
        fromOldDevice.Value.RecipientConnectionIds.ShouldBeEmpty();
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

        // Lưu/xoá bảng: 1 lần mỗi 10 giây mỗi người mỗi phòng.
        _time.Advance(TimeSpan.FromSeconds(10));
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

    private SaveWhiteboardSnapshotCommandHandler SaveHandler(ClassroomSettings? settings = null) =>
        new(Guard(), _store, Snapshots(settings));

    [Fact]
    public async Task SaveSnapshot_Unchanged_ReturnsLatestWithoutWriting_RateLimitedPerUser()
    {
        Join("s1", _student);
        Join("s2", _student);
        As(_student);
        _store.AddStroke("s1", _session, Strokes.Pen("a"));

        var first = await SaveHandler()
            .Handle(new SaveWhiteboardSnapshotCommand(_session, "s1"), Ct);
        first.Value.StrokeCount.ShouldBe(1);

        // Kết nối khác của cùng người trong 10 giây ⇒ bị chặn (không nhân hạn mức theo kết nối).
        (
            await SaveHandler().Handle(new SaveWhiteboardSnapshotCommand(_session, "s2"), Ct)
        ).Error.ShouldBe(ClassroomErrors.RateLimited);

        _time.Advance(TimeSpan.FromSeconds(10));
        var again = await SaveHandler()
            .Handle(new SaveWhiteboardSnapshotCommand(_session, "s2"), Ct);
        again.Value.ShouldBe(first.Value);
        _snapshots.ShouldHaveSingleItem();
        await _db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        _time.Advance(TimeSpan.FromSeconds(10));
        _store.AddStroke("s1", _session, Strokes.Pen("b"));
        var changed = await SaveHandler()
            .Handle(new SaveWhiteboardSnapshotCommand(_session, "s1"), Ct);
        changed.Value.Id.ShouldNotBe(first.Value.Id);
        changed.Value.StrokeCount.ShouldBe(2);
        _snapshots.Count.ShouldBe(2);
    }

    [Fact]
    public async Task SaveSnapshot_AtCap_DeletesOldestManualFirst()
    {
        var settings = new ClassroomSettings(maxSnapshotsPerSession: 3, persistIntervalSeconds: 1);
        Join("s1", _student);
        As(_student);
        var snapshots = Snapshots(settings);
        var cleared = (
            await snapshots.SaveAsync(
                _session,
                _student.UserId,
                WhiteboardSnapshotReason.Cleared,
                [Strokes.Pen("c")],
                Ct
            )
        ).Value;
        _time.Advance(TimeSpan.FromSeconds(1));
        var manualOld = (
            await snapshots.SaveAsync(
                _session,
                _student.UserId,
                WhiteboardSnapshotReason.Manual,
                [Strokes.Pen("m1")],
                Ct
            )
        ).Value;
        _time.Advance(TimeSpan.FromSeconds(1));
        var manualNew = (
            await snapshots.SaveAsync(
                _session,
                _student.UserId,
                WhiteboardSnapshotReason.Manual,
                [Strokes.Pen("m2")],
                Ct
            )
        ).Value;
        _time.Advance(TimeSpan.FromSeconds(1));

        _store.AddStroke("s1", _session, Strokes.Pen("x"));
        var saved = await SaveHandler(settings)
            .Handle(new SaveWhiteboardSnapshotCommand(_session, "s1"), Ct);

        saved.IsSuccess.ShouldBeTrue();
        _snapshots
            .Select(s => s.Id)
            .ShouldBe([cleared.Id, manualNew.Id, saved.Value.Id], ignoreOrder: true);
        _snapshots.ShouldNotContain(manualOld);
    }

    [Fact]
    public async Task SaveSnapshot_OverByteCap_IsRejected_WithoutWriting()
    {
        var settings = new ClassroomSettings(
            maxSnapshotKilobytes: ClassroomSettings.MinSnapshotKilobytes
        );
        var result = await Snapshots(settings)
            .SaveAsync(
                _session,
                _student.UserId,
                WhiteboardSnapshotReason.Manual,
                [.. Enumerable.Range(0, 10).Select(i => Strokes.Pen($"p{i}", 2000))],
                Ct
            );

        result.Error.ShouldBe(ClassroomErrors.SnapshotTooLarge);
        _snapshots.ShouldBeEmpty();
        await _db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DrawStroke_RoundsCoordinatesTo4Decimals_BeforeStoringAndBroadcasting()
    {
        Join("s1", _student);
        As(_student);
        var stroke = Strokes.Pen("r") with
        {
            Points = [Strokes.Pt(0.123456789, 0.99995), Strokes.Pt(1, 0)],
        };

        var drawn = await new DrawStrokeCommandHandler(Guard(), _store).Handle(
            new DrawStrokeCommand(_session, "s1", stroke),
            Ct
        );

        drawn.Value.Stroke.Points[0].ShouldBe([0.1235, 1.0]);
        drawn.Value.Stroke.Points[1].ShouldBe([1.0, 0.0]);
        _store.GetState(_session)!.Strokes.Single().Points[0].ShouldBe([0.1235, 1.0]);
    }

    [Fact]
    public async Task ClearBoard_SavesExactlyTheStrokesTaken_AndMarksBoardSaved()
    {
        Join("t1", _tutor);
        As(_tutor);
        _store.AddStroke("t1", _session, Strokes.Pen("a"));
        _store.AddStroke("t1", _session, Strokes.Pen("b"));

        (
            await new ClearBoardCommandHandler(Guard(), _store, Snapshots()).Handle(
                new ClearBoardCommand(_session, "t1"),
                Ct
            )
        ).IsSuccess.ShouldBeTrue();

        var snapshot = _snapshots.ShouldHaveSingleItem();
        snapshot.Reason.ShouldBe(WhiteboardSnapshotReason.Cleared);
        snapshot.StrokeCount.ShouldBe(2);
        // Bảng trống tương đương ảnh chụp Cleared ⇒ người cuối rời không lưu thêm RoomClosed.
        var left = _store.Leave("t1")!;
        left.UnsavedStrokes.ShouldBeNull();
    }

    [Fact]
    public async Task Sweep_SavesUnsavedExpiredRooms_WithoutAnyJoin()
    {
        Join("t1", _tutor);
        _store.AddStroke("t1", _session, Strokes.Pen("a"));
        var other = Guid.NewGuid();
        _store.Join(other, Until.AddHours(5), "s1", _student, null);

        _time.SetUtcNow(Until.AddSeconds(1));
        var swept = await new SweepExpiredClassroomsCommandHandler(
            new ClassroomSweeper(_store, Snapshots(), _time)
        ).Handle(new SweepExpiredClassroomsCommand(), Ct);

        swept.ShouldBe(1);
        _snapshots.ShouldHaveSingleItem().Reason.ShouldBe(WhiteboardSnapshotReason.RoomClosed);
        _store.HasRoom(_session).ShouldBeFalse();
        _store.HasRoom(other).ShouldBeTrue();
    }

    [Fact]
    public async Task Leave_LastConnectionOfUser_ForgetsRateLimit()
    {
        Join("s1", _student);
        Join("t1", _tutor);
        As(_student);
        for (var i = 0; i < 3; i++)
        {
            (await Require("s1")).IsSuccess.ShouldBeTrue();
        }

        (await Require("s1")).Error.ShouldBe(ClassroomErrors.RateLimited);
        await new LeaveClassroomCommandHandler(_store, _limiter, Snapshots()).Handle(
            new LeaveClassroomCommand("s1"),
            Ct
        );
        Join("s3", _student);
        (await Require("s3")).IsSuccess.ShouldBeTrue();
    }
}

/// <summary>Buổi học còn hiệu lực trừ các id trong <see cref="Unavailable"/>.</summary>
internal sealed class FakeAvailability : IClassroomAvailability
{
    public HashSet<Guid> Unavailable { get; } = [];

    public ValueTask<bool> IsAvailableAsync(Guid sessionId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(!Unavailable.Contains(sessionId));

    public void Remember(Guid sessionId, bool available) { }
}
