using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.Common;
using TutorPlatform.UnitTests.Domain;

namespace TutorPlatform.UnitTests.Application.Classroom;

internal static class Strokes
{
    public static StrokeDto Pen(string id = "s1", int points = 2) =>
        new(id, "pen", "#1A2b3C", 3, [.. Enumerable.Range(0, points).Select(_ => Pt(0.5, 0.5))]);

    public static IReadOnlyList<double> Pt(double x, double y) => [x, y];
}

public class StrokeDtoValidatorTests
{
    private readonly StrokeDtoValidator _validator = new();

    [Fact]
    public void ValidPenAndText_Pass()
    {
        _validator.Validate(Strokes.Pen()).IsValid.ShouldBeTrue();
        _validator
            .Validate(
                new StrokeDto("t-1:a.b_c", "text", "#000000", 1, [Strokes.Pt(0, 1)], "Xin chào")
            )
            .IsValid.ShouldBeTrue();
        foreach (var tool in new[] { "highlighter", "eraser", "line", "rect", "ellipse" })
        {
            _validator.Validate(Strokes.Pen() with { Tool = tool }).IsValid.ShouldBeTrue(tool);
        }
    }

    public static TheoryData<string, StrokeDto> Invalid =>
        new()
        {
            { "id rỗng", Strokes.Pen() with { Id = "" } },
            { "id quá dài", Strokes.Pen() with { Id = new string('a', 65) } },
            { "id ký tự lạ", Strokes.Pen() with { Id = "<script>" } },
            { "tool lạ", Strokes.Pen() with { Tool = "laser" } },
            { "tool hoa", Strokes.Pen() with { Tool = "Pen" } },
            { "màu tên", Strokes.Pen() with { Color = "red" } },
            { "màu 3 số", Strokes.Pen() with { Color = "#fff" } },
            { "màu kèm css", Strokes.Pen() with { Color = "#ffffff;x" } },
            { "width < 1", Strokes.Pen() with { Width = 0.5 } },
            { "width > 50", Strokes.Pen() with { Width = 51 } },
            { "width NaN", Strokes.Pen() with { Width = double.NaN } },
            { "không điểm", Strokes.Pen() with { Points = [] } },
            { "quá 2000 điểm", Strokes.Pen(points: 2001) },
            { "x > 1", Strokes.Pen() with { Points = [Strokes.Pt(1.01, 0)] } },
            { "y < 0", Strokes.Pen() with { Points = [Strokes.Pt(0, -0.1)] } },
            {
                "điểm 3 số",
                Strokes.Pen() with
                {
                    Points =
                    [
                        [0.1, 0.2, 0.3],
                    ],
                }
            },
            {
                "điểm vô hạn",
                Strokes.Pen() with
                {
                    Points = [Strokes.Pt(double.PositiveInfinity, 0)],
                }
            },
            { "pen có chữ", Strokes.Pen() with { Text = "x" } },
            { "text thiếu chữ", Strokes.Pen() with { Tool = "text" } },
            { "text quá dài", Strokes.Pen() with { Tool = "text", Text = new string('a', 501) } },
        };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void InvalidStroke_Fails(string because, StrokeDto stroke) =>
        _validator.Validate(stroke).IsValid.ShouldBeFalse(because);

    [Fact]
    public void Exactly2000Points_AndText500_Pass()
    {
        _validator.Validate(Strokes.Pen(points: 2000)).IsValid.ShouldBeTrue();
        _validator
            .Validate(Strokes.Pen() with { Tool = "text", Text = new string('a', 500) })
            .IsValid.ShouldBeTrue();
    }

    [Fact]
    public void DrawCommand_NullStroke_Fails() =>
        new DrawStrokeCommandValidator()
            .Validate(new DrawStrokeCommand(Guid.NewGuid(), "c", null))
            .IsValid.ShouldBeFalse();

    [Theory]
    [InlineData("offer", true)]
    [InlineData("answer", true)]
    [InlineData("ice", true)]
    [InlineData("hangup", true)]
    [InlineData("media", true)] // Đợt 15: báo bật/tắt camera trong lớp nhóm
    [InlineData("OFFER", false)]
    [InlineData("bye", false)]
    [InlineData(null, false)]
    public void SignalType(string? type, bool valid) =>
        new SendSignalCommandValidator()
            .Validate(new SendSignalCommand(Guid.NewGuid(), "c", type, default))
            .IsValid.ShouldBe(valid);

    [Fact]
    public void SignalPayload_Max16KB()
    {
        var validator = new SendSignalCommandValidator();
        // Chuỗi JSON: 2 dấu nháy + nội dung.
        var ok = JsonSerializer.SerializeToElement(new string('a', 16 * 1024 - 2));
        var tooBig = JsonSerializer.SerializeToElement(new string('a', 16 * 1024 - 1));
        validator
            .Validate(new SendSignalCommand(Guid.NewGuid(), "c", "offer", ok))
            .IsValid.ShouldBeTrue();
        validator
            .Validate(new SendSignalCommand(Guid.NewGuid(), "c", "offer", tooBig))
            .IsValid.ShouldBeFalse();
    }
}

public class WhiteboardStoreTests
{
    private static readonly DateTimeOffset Until = DomainTestData.Now.AddHours(2);
    private readonly WhiteboardStore _store = new();
    private readonly Guid _session = Guid.NewGuid();
    private readonly ClassroomParticipantDto _a = new(Guid.NewGuid(), "An");
    private readonly ClassroomParticipantDto _b = new(Guid.NewGuid(), "Bình");

    private JoinRoomResult Join(string connection, ClassroomParticipantDto who) =>
        _store.Join(_session, Until, connection, who, null);

    [Fact]
    public void Join_TracksMembershipByConnection_AndFirstConnectionPerUser()
    {
        // initialStrokes null ⇒ phòng chờ nạp ảnh chụp (NeedsSeed) tới khi Seed.
        Join("a1", _a).ShouldBe(new JoinRoomResult(JoinRoomStatus.Joined, true, NeedsSeed: true));
        Join("a2", _a).ShouldBe(new JoinRoomResult(JoinRoomStatus.Joined, false, NeedsSeed: true));
        Join("a1", _a).Status.ShouldBe(JoinRoomStatus.AlreadyJoined);
        Join("b1", _b).FirstConnectionOfUser.ShouldBeTrue();
        _store
            .Join(Guid.NewGuid(), Until, "a1", _a, null)
            .Status.ShouldBe(JoinRoomStatus.InAnotherRoom);

        _store.GetMembership("a1").ShouldBe(new ClassroomMembership(_session, _a.UserId, Until));
        _store.GetMembership("x").ShouldBeNull();
        _store
            .GetState(_session)!
            .Participants.Select(p => p.UserId)
            .ShouldBe([_a.UserId, _b.UserId], ignoreOrder: true);
        _store.PeerConnections(_session, _a.UserId).ShouldBe(["b1"]);
    }

    [Fact]
    public void TargetedSignals_Mesh_OnlyToLatestConnectionOfTarget()
    {
        var c = new ClassroomParticipantDto(Guid.NewGuid(), "Chi");
        Join("a1", _a);
        Join("b1", _b);
        _store.Join(_session, Until, "c1", c, null);

        _store.SignalRecipientsTo(_session, "a1", _b.UserId).ShouldBe(["b1"]);
        _store.SignalRecipientsTo(_session, "a1", c.UserId).ShouldBe(["c1"]);
        // Gửi cho chính mình, người ngoài phòng, hoặc từ kết nối lạ ⇒ không ai nhận.
        _store.SignalRecipientsTo(_session, "a1", _a.UserId).ShouldBeEmpty();
        _store.SignalRecipientsTo(_session, "a1", Guid.NewGuid()).ShouldBeEmpty();
        _store.SignalRecipientsTo(_session, "x", _b.UserId).ShouldBeEmpty();

        // Thiết bị mới của Bình giữ video: tín hiệu tới b2; thiết bị cũ không gửi được nữa.
        Join("b2", _b);
        _store.SignalRecipientsTo(_session, "a1", _b.UserId).ShouldBe(["b2"]);
        _store.SignalRecipientsTo(_session, "b1", c.UserId).ShouldBeEmpty();
        _store
            .MediaRouteOf(_session, "b2")!
            .CounterpartUserIds!.ShouldBe([_a.UserId, c.UserId], ignoreOrder: true);
    }

    [Fact]
    public void Signals_RouteOnlyBetweenLatestConnectionOfEachUser()
    {
        Join("a1", _a);
        Join("b1", _b);
        _store.SignalRecipients(_session, "a1").ShouldBe(["b1"]);
        _store.SignalRecipients(_session, "b1").ShouldBe(["a1"]);

        // Học viên mở thêm thiết bị: thiết bị mới giữ video, thiết bị cũ không gửi/nhận tín hiệu nữa.
        Join("a2", _a);
        _store.MediaConnection(_session, _a.UserId).ShouldBe("a2");
        _store.MediaConnection(_session, _a.UserId, "a2").ShouldBe("a1");
        _store.SignalRecipients(_session, "b1").ShouldBe(["a2"]);
        _store.SignalRecipients(_session, "a2").ShouldBe(["b1"]);
        _store.SignalRecipients(_session, "a1").ShouldBeEmpty();
        _store.SignalRecipients(_session, "x").ShouldBeEmpty();

        // Thiết bị cũ rời: video không đổi chủ.
        _store.Leave("a1")!.MediaMovedFor.ShouldBeNull();
        Join("a3", _a);
        // Thiết bị giữ video rời mà còn thiết bị khác ⇒ video chuyển về thiết bị vào gần nhất còn lại.
        var left = _store.Leave("a3")!;
        left.UserStillPresent.ShouldBeTrue();
        left.MediaMovedFor.ShouldBe(_a);
        _store.SignalRecipients(_session, "b1").ShouldBe(["a2"]);
        // Rời hẳn ⇒ không có chuyển video.
        _store.Leave("a2")!.MediaMovedFor.ShouldBeNull();
        _store.SignalRecipients(_session, "b1").ShouldBeEmpty();
    }

    [Fact]
    public void MediaRoute_ComputedAtomically_OnlyLatestDeviceHandsOff()
    {
        Join("a1", _a);
        Join("b1", _b);
        // Hai thiết bị mới của học viên vào gần như đồng thời: handoff của a2 tính sau khi a3 đã vào.
        Join("a2", _a);
        Join("a3", _a);
        _store.MediaRouteOf(_session, "a2").ShouldBeNull();
        var route = _store.MediaRouteOf(_session, "a3")!;
        route.CounterpartConnections.ShouldBe(["b1"]);
        route.PreviousConnection.ShouldBe("a2");
        _store.MediaRouteOf(_session, "x").ShouldBeNull();
        _store.MediaRouteOfUser(_session, _a.UserId)!.MediaConnection.ShouldBe("a3");
        _store.MediaRouteOfUser(_session, Guid.NewGuid()).ShouldBeNull();
    }

    [Fact]
    public void Strokes_AddUndoClear_OnlyForJoinedConnectionOfThatRoom()
    {
        Join("a1", _a);
        _store.AddStroke("x", _session, Strokes.Pen()).ShouldBe(AddStrokeStatus.NotJoined);
        _store.AddStroke("a1", Guid.NewGuid(), Strokes.Pen()).ShouldBe(AddStrokeStatus.NotJoined);
        _store.AddStroke("a1", _session, Strokes.Pen("s1")).ShouldBe(AddStrokeStatus.Added);
        _store.AddStroke("a1", _session, Strokes.Pen("s1")).ShouldBe(AddStrokeStatus.Duplicate);
        _store.AddStroke("a1", _session, Strokes.Pen("s2")).ShouldBe(AddStrokeStatus.Added);
        _store.AddStroke("a1", _session, Strokes.Pen("s3")).ShouldBe(AddStrokeStatus.Added);

        _store.RemoveStroke("a1", _session, "s2").ShouldBeTrue();
        _store.RemoveStroke("a1", _session, "s2").ShouldBeFalse();
        _store.GetState(_session)!.Strokes.Select(s => s.Id).ShouldBe(["s1", "s3"]);

        _store.Clear("x", _session).ShouldBeNull();
        _store.Clear("a1", _session)!.Strokes.Select(s => s.Id).ShouldBe(["s1", "s3"]);
        _store.GetState(_session)!.Strokes.ShouldBeEmpty();
    }

    [Fact]
    public void Full_At5000Strokes_OrTotalPoints()
    {
        Join("a1", _a);
        for (var i = 0; i < WhiteboardSnapshot.MaxStrokes; i++)
        {
            _store
                .AddStroke("a1", _session, Strokes.Pen($"s{i}", 1))
                .ShouldBe(AddStrokeStatus.Added);
        }

        _store.AddStroke("a1", _session, Strokes.Pen("over", 1)).ShouldBe(AddStrokeStatus.Full);

        var other = Guid.NewGuid();
        _store.Join(other, Until, "b1", _b, null);
        for (var i = 0; i < WhiteboardStore.MaxTotalPoints / 2000; i++)
        {
            _store
                .AddStroke("b1", other, Strokes.Pen($"p{i}", 2000))
                .ShouldBe(AddStrokeStatus.Added);
        }

        _store.AddStroke("b1", other, Strokes.Pen("over", 1)).ShouldBe(AddStrokeStatus.Full);
    }

    [Fact]
    public void Leave_LastOne_ReturnsUnsavedStrokes_RemoveAfterMarkSaved()
    {
        Join("a1", _a);
        Join("b1", _b);
        Join("b2", _b);
        _store.AddStroke("a1", _session, Strokes.Pen()).ShouldBe(AddStrokeStatus.Added);

        var b1 = _store.Leave("b1")!;
        b1.UserStillPresent.ShouldBeTrue();
        b1.RoomEmpty.ShouldBeFalse();
        _store.Leave("b2")!.UserStillPresent.ShouldBeFalse();
        _store.Leave("b2").ShouldBeNull();

        var last = _store.Leave("a1")!;
        last.RoomEmpty.ShouldBeTrue();
        last.UnsavedStrokes!.Select(s => s.Id).ShouldBe(["s1"]);
        _store.TryRemoveIdle(_session).ShouldBeFalse();
        _store.MarkSaved(_session, last.Version);
        _store.TryRemoveIdle(_session).ShouldBeTrue();
        _store.HasRoom(_session).ShouldBeFalse();
    }

    [Fact]
    public void Leave_NothingChanged_NoUnsavedStrokes()
    {
        _store.Join(_session, Until, "a1", _a, [Strokes.Pen("old")]);
        var left = _store.Leave("a1")!;
        left.UnsavedStrokes.ShouldBeNull();
        _store.TryRemoveIdle(_session).ShouldBeTrue();
    }

    [Fact]
    public void InitialStrokes_UsedOnlyWhenRoomCreated()
    {
        _store.Join(_session, Until, "a1", _a, [Strokes.Pen("old")]);
        _store.Join(_session, Until, "b1", _b, [Strokes.Pen("ignored")]);
        _store.GetState(_session)!.Strokes.Select(s => s.Id).ShouldBe(["old"]);
    }

    [Fact]
    public void TakeExpired_RemovesRoomsPastWindow_AndUnbindsConnections()
    {
        Join("a1", _a);
        _store.AddStroke("a1", _session, Strokes.Pen()).ShouldBe(AddStrokeStatus.Added);
        _store.TakeExpired(Until).ShouldBeEmpty();

        var expired = _store.TakeExpired(Until.AddSeconds(1)).ShouldHaveSingleItem();
        expired.SessionId.ShouldBe(_session);
        expired.LastUserId.ShouldBe(_a.UserId);
        expired.UnsavedStrokes.ShouldNotBeNull().Count.ShouldBe(1);
        _store.HasRoom(_session).ShouldBeFalse();
        _store.GetMembership("a1").ShouldBeNull();
        _store.AddStroke("a1", _session, Strokes.Pen("s2")).ShouldBe(AddStrokeStatus.NotJoined);
    }

    [Fact]
    public void Join_RejectsBeyondMaxConnectionsPerUserInRoom()
    {
        var store = new WhiteboardStore(new ClassroomSettings(maxConnectionsPerUserInRoom: 2));
        store.Join(_session, Until, "a1", _a, []).Status.ShouldBe(JoinRoomStatus.Joined);
        store.Join(_session, Until, "a2", _a, []).Status.ShouldBe(JoinRoomStatus.Joined);
        store
            .Join(_session, Until, "a3", _a, [])
            .Status.ShouldBe(JoinRoomStatus.TooManyConnections);
        store.GetMembership("a3").ShouldBeNull();
        // Gọi lại trên kết nối đã vào vẫn idempotent; người khác không bị ảnh hưởng.
        store.Join(_session, Until, "a1", _a, []).Status.ShouldBe(JoinRoomStatus.AlreadyJoined);
        store.Join(_session, Until, "b1", _b, []).Status.ShouldBe(JoinRoomStatus.Joined);

        store.Leave("a2");
        store.Join(_session, Until, "a3", _a, []).Status.ShouldBe(JoinRoomStatus.Joined);
    }

    [Fact]
    public void RoomCreatedWithoutInitial_NeedsSeed_SeedPrependsOnce_ClearCancelsSeed()
    {
        Join("a1", _a).NeedsSeed.ShouldBeTrue();
        _store.AddStroke("a1", _session, Strokes.Pen("new")).ShouldBe(AddStrokeStatus.Added);

        _store.Seed(_session, [Strokes.Pen("old"), Strokes.Pen("new")]).ShouldBeTrue();
        _store.GetState(_session)!.Strokes.Select(s => s.Id).ShouldBe(["old", "new"]);
        _store.Seed(_session, [Strokes.Pen("again")]).ShouldBeFalse();
        Join("b1", _b).NeedsSeed.ShouldBeFalse();

        var other = Guid.NewGuid();
        _store.Join(other, Until, "a9", _a, null).NeedsSeed.ShouldBeTrue();
        _store.Clear("a9", other).ShouldNotBeNull();
        _store.Seed(other, [Strokes.Pen("old")]).ShouldBeFalse();
        _store.GetState(other)!.Strokes.ShouldBeEmpty();

        // Phòng tạo kèm ảnh chụp đã nạp ⇒ không chờ nạp.
        _store.Join(Guid.NewGuid(), Until, "a8", _a, []).NeedsSeed.ShouldBeFalse();
    }

    [Fact]
    public void Clear_TakesAllStrokesAtomically_RestorePutsThemBeforeNewOnes()
    {
        Join("a1", _a);
        _store.AddStroke("a1", _session, Strokes.Pen("s1"));
        _store.AddStroke("a1", _session, Strokes.Pen("s2"));

        var taken = _store.Clear("a1", _session)!;
        taken.Strokes.Select(s => s.Id).ShouldBe(["s1", "s2"]);
        _store.AddStroke("a1", _session, Strokes.Pen("s3"));

        _store.Restore(_session, taken.Strokes);
        _store.GetState(_session)!.Strokes.Select(s => s.Id).ShouldBe(["s1", "s2", "s3"]);
        _store.Snapshot("a1", _session)!.HasUnsavedChanges.ShouldBeTrue();
    }

    [Fact]
    public void Full_WhenBoardJsonWouldExceedSnapshotCap()
    {
        var store = new WhiteboardStore(
            new ClassroomSettings(maxSnapshotKilobytes: ClassroomSettings.MinSnapshotKilobytes)
        );
        store.Join(_session, Until, "a1", _a, []);
        var added = 0;
        while (
            store.AddStroke("a1", _session, Strokes.Pen($"p{added}", 500)) == AddStrokeStatus.Added
        )
        {
            added++;
        }

        added.ShouldBeGreaterThan(0);
        var total = store.GetState(_session)!.Strokes.Sum(WhiteboardLimits.StrokeBytes);
        total.ShouldBeLessThanOrEqualTo(store.MaxBoardBytes);
        total.ShouldBeGreaterThan(
            store.MaxBoardBytes - WhiteboardLimits.StrokeBytes(Strokes.Pen($"p{added}", 500))
        );
        // Gỡ một nét ⇒ trả lại dung lượng.
        store.RemoveStroke("a1", _session, "p0").ShouldBeTrue();
        store.AddStroke("a1", _session, Strokes.Pen("again", 500)).ShouldBe(AddStrokeStatus.Added);
    }
}

public class ClassroomSettingsTests
{
    [Fact]
    public void Defaults()
    {
        var settings = new ClassroomSettings();
        settings.JoinBefore.ShouldBe(TimeSpan.FromMinutes(15));
        settings.JoinAfter.ShouldBe(TimeSpan.FromMinutes(30));
        settings
            .IceServers.ShouldHaveSingleItem()
            .Urls.ShouldBe([ClassroomSettings.DefaultStunUrl]);
        settings.FallbackMeetingBaseUrl.ShouldBeNull();
    }

    [Fact]
    public void FallbackUrl_NormalisedWithTrailingSlash_AndRoomNameIs128BitHex()
    {
        var settings = new ClassroomSettings(fallbackMeetingBaseUrl: "https://meet.jit.si");
        settings.FallbackMeetingBaseUrl.ShouldBe("https://meet.jit.si/");
        var url = MeetingRoomName.NewUrl(settings.FallbackMeetingBaseUrl!);
        url.ShouldMatch("^https://meet\\.jit\\.si/tp-[0-9a-f]{32}$");
        MeetingRoomName.NewUrl(settings.FallbackMeetingBaseUrl!).ShouldNotBe(url);
    }

    [Theory]
    [InlineData("ftp://x")]
    [InlineData("not a url")]
    [InlineData("https://x/?a=1")]
    public void InvalidFallback_Throws(string url) =>
        Should.Throw<ArgumentException>(() => new ClassroomSettings(fallbackMeetingBaseUrl: url));

    [Fact]
    public void InvalidIceServer_Throws() =>
        Should.Throw<ArgumentException>(() =>
            new ClassroomSettings(iceServers: [new IceServerDto(["http://x"])])
        );

    [Fact]
    public void TurnServer_KeepsCredential()
    {
        var settings = new ClassroomSettings(
            iceServers:
            [
                new IceServerDto(["stun:a:3478"]),
                new IceServerDto(["turn:b:3478"], "u", "secret"),
            ]
        );
        settings.IceServers[1].Credential.ShouldBe("secret");
    }
}

public class ClassroomRateLimiterTests
{
    [Fact]
    public void PerUserPerSessionPerKind_FixedWindows_PersistOncePerInterval()
    {
        var time = new FakeTimeProvider(DomainTestData.Now);
        var limiter = new ClassroomRateLimiter(
            new ClassroomSettings(
                drawEventsPerSecond: 2,
                signalEventsPerSecond: 1,
                persistIntervalSeconds: 10
            ),
            time
        );
        var u1 = Guid.NewGuid();
        var u2 = Guid.NewGuid();
        var room = Guid.NewGuid();
        var otherRoom = Guid.NewGuid();
        limiter.TryAcquire(u1, room, ClassroomEventKind.Draw).ShouldBeTrue();
        limiter.TryAcquire(u1, room, ClassroomEventKind.Draw).ShouldBeTrue();
        limiter.TryAcquire(u1, room, ClassroomEventKind.Draw).ShouldBeFalse();
        limiter.TryAcquire(u2, room, ClassroomEventKind.Draw).ShouldBeTrue();
        limiter.TryAcquire(u1, otherRoom, ClassroomEventKind.Draw).ShouldBeTrue();
        limiter.TryAcquire(u1, room, ClassroomEventKind.Signal).ShouldBeTrue();
        limiter.TryAcquire(u1, room, ClassroomEventKind.Signal).ShouldBeFalse();
        limiter.TryAcquire(u1, room, ClassroomEventKind.Persist).ShouldBeTrue();
        limiter.TryAcquire(u1, room, ClassroomEventKind.Persist).ShouldBeFalse();

        time.Advance(TimeSpan.FromSeconds(1));
        limiter.TryAcquire(u1, room, ClassroomEventKind.Draw).ShouldBeTrue();
        limiter.TryAcquire(u1, room, ClassroomEventKind.Persist).ShouldBeFalse();
        time.Advance(TimeSpan.FromSeconds(9));
        limiter.TryAcquire(u1, room, ClassroomEventKind.Persist).ShouldBeTrue();

        limiter.Forget(u1, room);
        limiter.TryAcquire(u1, room, ClassroomEventKind.Signal).ShouldBeTrue();
        limiter.TryAcquire(u1, room, ClassroomEventKind.Persist).ShouldBeTrue();
    }
}

public class BookingMeetingUrlTests
{
    [Fact]
    public void AssignMeetingUrl_FirstWins_Stable()
    {
        var booking = DomainTestData.NewPaidBooking();
        var session = booking.Sessions.Single();

        booking
            .AssignMeetingUrl(session.Id, "https://meet.jit.si/tp-1")
            .ShouldBe("https://meet.jit.si/tp-1");
        booking
            .AssignMeetingUrl(session.Id, "https://meet.jit.si/tp-2")
            .ShouldBe("https://meet.jit.si/tp-1");
        session.MeetingUrl.ShouldBe("https://meet.jit.si/tp-1");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("/relative")]
    [InlineData("")]
    public void AssignMeetingUrl_RejectsNonHttp(string url)
    {
        var booking = DomainTestData.NewPaidBooking();
        Should
            .Throw<DomainException>(() =>
                booking.AssignMeetingUrl(booking.Sessions.Single().Id, url)
            )
            .Code.ShouldBe("booking.invalid_meeting_url");
    }
}
