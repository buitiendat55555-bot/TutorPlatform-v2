using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Classroom;

/// <summary>
/// Phòng học (GD4 Task 5): REST thông tin vào phòng (IDOR 404, chưa xác nhận 400, iceServers, link dự phòng ổn định,
/// no-store); <c>/hubs/classroom</c>: cửa sổ giờ, thành viên, booking Confirmed; nét vẽ tới người kia (không vọng lại),
/// người vào sau nhận trạng thái, undo/clear, ảnh chụp lưu DB (clear/save/người cuối rời) và nạp lại; signal chỉ tới đối
/// phương; kiểm hợp lệ; gọi khi chưa join; rate limit.
/// </summary>
public class ClassroomTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Rest = "/api/classroom/sessions";

    private static readonly double[][] TextPoint =
    [
        [0.3, 0.3],
    ];

    private static readonly double[] Corner = [0.1, 0.1];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    private sealed record Lesson(
        Guid BookingId,
        BookingSession Session,
        Guid Student,
        TutorProfile Tutor
    );

    /// <summary>Đặt + trả + (tuỳ chọn) gia sư xác nhận một buổi 90 phút.</summary>
    private async Task<Lesson> LessonAsync(
        bool confirm = true,
        TutorProfile? tutor = null,
        DateTimeOffset? start = null
    )
    {
        var student = await _s.StudentAsync("Học viên Lan");
        var booking = await _s.BookPaidAsync(student, start, tutor: tutor);
        if (confirm)
        {
            await _s.ConfirmAsync(booking, tutor);
        }

        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        return new Lesson(booking, session, student, tutor ?? _s.Tutor);
    }

    /// <summary>Tiến đồng hồ tới <paramref name="offset"/> so với giờ bắt đầu buổi (chỉ tiến, không lùi).</summary>
    private void MoveTo(BookingSession session, TimeSpan offset)
    {
        var target = session.StartsAt + offset;
        var now = Factory.Time.GetUtcNow();
        if (target > now)
        {
            Factory.Time.Advance(target - now);
        }
    }

    private Task<HubClient> HubAsync(string token) =>
        HubClient.ConnectAsync(Factory, ClassroomHub.Path, token);

    private static object Stroke(string id, double x = 0.5, string tool = "pen") =>
        new
        {
            id,
            tool,
            color = "#FF0000",
            width = 3,
            points = new[] { new[] { x, 0.1 }, new[] { x, 0.9 } },
        };

    private static async Task ShouldFailAsync(Func<Task> call, string code) =>
        (await Should.ThrowAsync<HubException>(call)).Message.ShouldContain(code);

    private static Task<JsonElement> JoinAsync(HubClient hub, Guid session) =>
        hub.Connection.InvokeAsync<JsonElement>("JoinSession", session, Ct);

    private async Task<List<WhiteboardSnapshot>> SnapshotsAsync(Guid session)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .WhiteboardSnapshots.AsNoTracking()
            .Where(s => s.BookingSessionId == session)
            .OrderBy(s => s.CreatedAt)
            .ThenBy(s => s.Id)
            .ToListAsync(Ct);
    }

    [Fact]
    public async Task Rest_Member_GetsInfo_IceServers_StableFallbackUrl_NoStore()
    {
        var lesson = await LessonAsync();
        var studentToken = _s.StudentToken(lesson.Student);
        var url = $"{Rest}/{lesson.Session.Id}";

        JsonElement first;
        using (var response = await _s.SendAsync(HttpMethod.Get, url, studentToken))
        {
            response.StatusCode.ShouldBe(
                HttpStatusCode.OK,
                await PaymentScenario.TextAsync(response)
            );
            response.Headers.CacheControl!.NoStore.ShouldBeTrue();
            first = JsonDocument
                .Parse(await response.Content.ReadAsStringAsync(Ct))
                .RootElement.Clone();
        }

        first.GetProperty("sessionId").GetGuid().ShouldBe(lesson.Session.Id);
        first.GetProperty("bookingId").GetGuid().ShouldBe(lesson.BookingId);
        first.GetProperty("subjectName").GetString().ShouldBe("Toán");
        first.GetProperty("myRole").GetString().ShouldBe("Student");
        first.GetProperty("counterpart").GetProperty("id").GetGuid().ShouldBe(lesson.Tutor.UserId);
        first
            .GetProperty("counterpart")
            .GetProperty("fullName")
            .GetString()
            .ShouldBe("Gia sư Toán");
        var ice = first.GetProperty("iceServers").EnumerateArray().ShouldHaveSingleItem();
        ice.GetProperty("urls")[0].GetString().ShouldBe("stun:stun.l.google.com:19302");
        first.GetProperty("canJoinNow").GetBoolean().ShouldBeFalse();
        first
            .GetProperty("canJoinFrom")
            .GetDateTimeOffset()
            .ShouldBe(lesson.Session.StartsAt.AddMinutes(-15));
        first
            .GetProperty("canJoinUntil")
            .GetDateTimeOffset()
            .ShouldBe(lesson.Session.EndsAt.AddMinutes(30));
        var meeting = first.GetProperty("fallbackMeetingUrl").GetString()!;
        meeting.ShouldMatch("^https://meet\\.jit\\.si/tp-[0-9a-f]{32}$");

        MoveTo(lesson.Session, TimeSpan.FromMinutes(-5));
        var again = await _s.SendOkAsync(HttpMethod.Get, url, _s.StudentToken(lesson.Student));
        again.GetProperty("canJoinNow").GetBoolean().ShouldBeTrue();
        again.GetProperty("fallbackMeetingUrl").GetString().ShouldBe(meeting);
        var tutorView = await _s.SendOkAsync(HttpMethod.Get, url, _s.TutorToken());
        tutorView.GetProperty("fallbackMeetingUrl").GetString().ShouldBe(meeting);
        tutorView.GetProperty("myRole").GetString().ShouldBe("Tutor");
        tutorView.GetProperty("counterpart").GetProperty("id").GetGuid().ShouldBe(lesson.Student);
        (await _s.BookingAsync(lesson.BookingId)).Sessions.Single().MeetingUrl.ShouldBe(meeting);
    }

    [Fact]
    public async Task Rest_OfflineBooking_HasNoRoom_400()
    {
        var lesson = await LessonAsync();
        await using (var scope = Factory.CreateScope())
        {
            await scope
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .Bookings.Where(b => b.Id == lesson.BookingId)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Mode, BookingMode.Offline), Ct);
        }

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Get,
                $"{Rest}/{lesson.Session.Id}",
                _s.StudentToken(lesson.Student)
            ),
            HttpStatusCode.BadRequest,
            "classroom.session_unavailable"
        );
    }

    [Fact]
    public async Task Rest_NonMember_Or_Unknown_404_NotConfirmed_400()
    {
        var lesson = await LessonAsync();
        var outsider = _s.StudentToken(await _s.StudentAsync("Người lạ"));

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Get, $"{Rest}/{lesson.Session.Id}", outsider),
            HttpStatusCode.NotFound,
            "classroom.session_not_found"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Get, $"{Rest}/{Guid.NewGuid()}", _s.TutorToken()),
            HttpStatusCode.NotFound,
            "classroom.session_not_found"
        );

        var pending = await LessonAsync(confirm: false, start: _s.Start(days: 1));
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Get,
                $"{Rest}/{pending.Session.Id}",
                _s.StudentToken(pending.Student)
            ),
            HttpStatusCode.BadRequest,
            "classroom.session_unavailable"
        );
        (await _s.BookingAsync(pending.BookingId)).Sessions.Single().MeetingUrl.ShouldBeNull();
    }

    [Fact]
    public async Task Join_Rejected_OutsideWindow_NonMember_NotConfirmed_NotJoined()
    {
        var lesson = await LessonAsync();
        var pending = await LessonAsync(confirm: false, start: _s.Start(days: 1));

        // Trước cửa sổ (còn > 15 phút).
        MoveTo(lesson.Session, TimeSpan.FromMinutes(-16));
        await using (var early = await HubAsync(_s.StudentToken(lesson.Student)))
        {
            await ShouldFailAsync(
                () => JoinAsync(early, lesson.Session.Id),
                "classroom.outside_window"
            );
            // Chưa join ⇒ mọi phương thức trong phòng bị từ chối.
            await ShouldFailAsync(
                () =>
                    early.Connection.InvokeAsync("DrawStroke", lesson.Session.Id, Stroke("s1"), Ct),
                "classroom.not_joined"
            );
            await ShouldFailAsync(
                () =>
                    early.Connection.InvokeAsync(
                        "SendSignal",
                        lesson.Session.Id,
                        new { type = "offer", payload = new { sdp = "x" } },
                        Ct
                    ),
                "classroom.not_joined"
            );
            await ShouldFailAsync(
                () =>
                    early.Connection.InvokeAsync<JsonElement>(
                        "SaveSnapshot",
                        lesson.Session.Id,
                        Ct
                    ),
                "classroom.not_joined"
            );
        }

        MoveTo(lesson.Session, TimeSpan.FromMinutes(-14));
        await using (var outsider = await HubAsync(_s.StudentToken(await _s.StudentAsync())))
        {
            await ShouldFailAsync(
                () => JoinAsync(outsider, lesson.Session.Id),
                "classroom.session_not_found"
            );
            await ShouldFailAsync(
                () => JoinAsync(outsider, Guid.NewGuid()),
                "classroom.session_not_found"
            );
        }

        // Token tạo sau khi tiến đồng hồ (token cũ hết hạn theo đồng hồ giả).
        MoveTo(pending.Session, TimeSpan.FromMinutes(-5));
        await using (var pendingHub = await HubAsync(_s.StudentToken(pending.Student)))
        {
            await ShouldFailAsync(
                () => JoinAsync(pendingHub, pending.Session.Id),
                "classroom.session_unavailable"
            );
        }

        // Sau cửa sổ (quá EndsAt + 30 phút).
        var late = lesson.Session.EndsAt.AddMinutes(31) - Factory.Time.GetUtcNow();
        if (late > TimeSpan.Zero)
        {
            Factory.Time.Advance(late);
        }

        await using var lateHub = await HubAsync(_s.StudentToken(lesson.Student));
        await ShouldFailAsync(
            () => JoinAsync(lateHub, lesson.Session.Id),
            "classroom.outside_window"
        );
    }

    [Fact]
    public async Task TwoClients_Whiteboard_Sync_Undo_Clear_LateJoiner_Snapshots()
    {
        var lesson = await LessonAsync();
        MoveTo(lesson.Session, TimeSpan.FromMinutes(-5));
        var id = lesson.Session.Id;
        await using var tutor = await HubAsync(_s.TutorToken());
        var tutorJoined = await JoinAsync(tutor, id);
        tutorJoined.GetProperty("strokes").GetArrayLength().ShouldBe(0);
        tutorJoined.GetProperty("participants").GetArrayLength().ShouldBe(1);

        await tutor.Connection.InvokeAsync("DrawStroke", id, Stroke("t1", 0.2), Ct);
        await tutor.Connection.InvokeAsync(
            "DrawStroke",
            id,
            new
            {
                id = "t2",
                tool = "text",
                color = "#000000",
                width = 2,
                points = TextPoint,
                text = "x² + 1",
            },
            Ct
        );

        // Người vào sau nhận đủ trạng thái; gia sư nhận PeerJoined.
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        var joined = await JoinAsync(student, id);
        joined.GetProperty("sessionId").GetGuid().ShouldBe(id);
        joined
            .GetProperty("strokes")
            .EnumerateArray()
            .Select(s => s.GetProperty("id").GetString())
            .ShouldBe(["t1", "t2"]);
        joined.GetProperty("strokes")[1].GetProperty("text").GetString().ShouldBe("x² + 1");
        joined
            .GetProperty("participants")
            .EnumerateArray()
            .Select(p => p.GetProperty("userId").GetGuid())
            .ShouldBe([lesson.Tutor.UserId, lesson.Student], ignoreOrder: true);
        var peer = await tutor.WaitForAsync(RealtimeEventNames.PeerJoined);
        peer.GetProperty("userId").GetGuid().ShouldBe(lesson.Student);
        peer.GetProperty("fullName").GetString().ShouldBe("Học viên Lan");
        await student.ShouldNotReceiveAsync(RealtimeEventNames.PeerJoined);

        // Nét của học viên tới gia sư, không vọng lại học viên.
        await student.Connection.InvokeAsync("DrawStroke", id, Stroke("s1", 0.7), Ct);
        var drawn = await tutor.WaitForAsync(RealtimeEventNames.StrokeDrawn);
        drawn.GetProperty("sessionId").GetGuid().ShouldBe(id);
        drawn.GetProperty("userId").GetGuid().ShouldBe(lesson.Student);
        drawn.GetProperty("stroke").GetProperty("id").GetString().ShouldBe("s1");
        drawn.GetProperty("stroke").GetProperty("points")[0][0].GetDouble().ShouldBe(0.7);
        await student.ShouldNotReceiveAsync(RealtimeEventNames.StrokeDrawn);

        // Trùng id ⇒ từ chối.
        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("DrawStroke", id, Stroke("s1"), Ct),
            "classroom.duplicate_stroke"
        );

        // Undo tới người kia.
        await tutor.Connection.InvokeAsync("UndoStroke", id, "t1", Ct);
        (await student.WaitForAsync(RealtimeEventNames.StrokeUndone))
            .GetProperty("strokeId")
            .GetString()
            .ShouldBe("t1");
        await ShouldFailAsync(
            () => tutor.Connection.InvokeAsync("UndoStroke", id, "t1", Ct),
            "classroom.stroke_not_found"
        );

        // Lưu thủ công ⇒ ảnh chụp Manual.
        var saved = await student.Connection.InvokeAsync<JsonElement>("SaveSnapshot", id, Ct);
        saved.GetProperty("strokeCount").GetInt32().ShouldBe(2);

        // Xoá bảng ⇒ ảnh chụp Cleared (nét trước khi xoá) rồi BoardCleared tới người kia.
        await tutor.Connection.InvokeAsync("ClearBoard", id, Ct);
        (await student.WaitForAsync(RealtimeEventNames.BoardCleared))
            .GetProperty("userId")
            .GetGuid()
            .ShouldBe(lesson.Tutor.UserId);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.BoardCleared);

        var snapshots = await SnapshotsAsync(id);
        snapshots
            .Select(s => s.Reason)
            .ShouldBe([WhiteboardSnapshotReason.Manual, WhiteboardSnapshotReason.Cleared]);
        snapshots[0].Id.ShouldBe(saved.GetProperty("id").GetGuid());
        snapshots[1].StrokeCount.ShouldBe(2);
        snapshots[1].CreatedBy.ShouldBe(lesson.Tutor.UserId);
        snapshots[1].Data.ShouldContain("\"s1\"");

        // Vẽ tiếp, học viên rời (LeaveSession) ⇒ gia sư nhận PeerLeft; gia sư rời cuối ⇒ ảnh chụp RoomClosed.
        await tutor.Connection.InvokeAsync("DrawStroke", id, Stroke("t3", 0.4), Ct);
        await student.Connection.InvokeAsync("LeaveSession", id, Ct);
        (await tutor.WaitForAsync(RealtimeEventNames.PeerLeft))
            .GetProperty("userId")
            .GetGuid()
            .ShouldBe(lesson.Student);
        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("DrawStroke", id, Stroke("s9"), Ct),
            "classroom.not_joined"
        );
        await tutor.Connection.InvokeAsync("LeaveSession", id, Ct);

        var closed = (await SnapshotsAsync(id)).Last();
        closed.Reason.ShouldBe(WhiteboardSnapshotReason.RoomClosed);
        closed.StrokeCount.ShouldBe(1);

        // Phòng trống ⇒ vào lại nạp từ ảnh chụp mới nhất.
        var rejoined = await JoinAsync(student, id);
        rejoined
            .GetProperty("strokes")
            .EnumerateArray()
            .Select(s => s.GetProperty("id").GetString())
            .ShouldBe(["t3"]);
    }

    [Fact]
    public async Task Disconnect_OfLastParticipant_SavesSnapshot_AndNotifiesPeer()
    {
        var lesson = await LessonAsync();
        MoveTo(lesson.Session, TimeSpan.FromMinutes(1));
        var id = lesson.Session.Id;
        var tutor = await HubAsync(_s.TutorToken());
        await JoinAsync(tutor, id);
        await using (var student = await HubAsync(_s.StudentToken(lesson.Student)))
        {
            await JoinAsync(student, id);
            await student.Connection.InvokeAsync("DrawStroke", id, Stroke("s1"), Ct);
            await tutor.WaitForAsync(RealtimeEventNames.StrokeDrawn);
        }

        (await tutor.WaitForAsync(RealtimeEventNames.PeerLeft))
            .GetProperty("userId")
            .GetGuid()
            .ShouldBe(lesson.Student);
        (await SnapshotsAsync(id)).ShouldBeEmpty();

        await tutor.DisposeAsync();
        var deadline = DateTime.UtcNow + HubClient.DefaultTimeout;
        List<WhiteboardSnapshot> snapshots;
        while ((snapshots = await SnapshotsAsync(id)).Count == 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50, Ct);
        }

        var snapshot = snapshots.ShouldHaveSingleItem();
        snapshot.Reason.ShouldBe(WhiteboardSnapshotReason.RoomClosed);
        snapshot.StrokeCount.ShouldBe(1);
    }

    [Fact]
    public async Task Signal_OnlyToCounterpart_ThirdPartyInAnotherRoomGetsNothing()
    {
        var lesson = await LessonAsync();
        var otherTutor = await _s.TutorAsync(250_000m);
        var other = await LessonAsync(tutor: otherTutor, start: lesson.Session.StartsAt);
        MoveTo(lesson.Session, TimeSpan.FromMinutes(-1));

        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var third = await HubAsync(_s.StudentToken(other.Student));
        await JoinAsync(student, lesson.Session.Id);
        await JoinAsync(tutor, lesson.Session.Id);
        await JoinAsync(third, other.Session.Id);

        // Người thứ ba không vào/không gửi được vào phòng khác (theo kết nối, không tin sessionId).
        await ShouldFailAsync(
            () =>
                third.Connection.InvokeAsync(
                    "SendSignal",
                    lesson.Session.Id,
                    new { type = "offer", payload = new { sdp = "evil" } },
                    Ct
                ),
            "classroom.not_joined"
        );
        await ShouldFailAsync(
            () => third.Connection.InvokeAsync("DrawStroke", lesson.Session.Id, Stroke("x"), Ct),
            "classroom.not_joined"
        );
        await ShouldFailAsync(
            () => JoinAsync(third, lesson.Session.Id),
            "classroom.session_not_found"
        );

        await student.Connection.InvokeAsync(
            "SendSignal",
            lesson.Session.Id,
            new { type = "offer", payload = new { sdp = "v=0 offer" } },
            Ct
        );
        var offer = await tutor.WaitForAsync(RealtimeEventNames.SignalReceived);
        offer.GetProperty("fromUserId").GetGuid().ShouldBe(lesson.Student);
        offer.GetProperty("type").GetString().ShouldBe("offer");
        offer.GetProperty("payload").GetProperty("sdp").GetString().ShouldBe("v=0 offer");

        await tutor.Connection.InvokeAsync(
            "SendSignal",
            lesson.Session.Id,
            new { type = "answer", payload = new { sdp = "v=0 answer" } },
            Ct
        );
        (await student.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("type")
            .GetString()
            .ShouldBe("answer");
        await tutor.Connection.InvokeAsync(
            "SendSignal",
            lesson.Session.Id,
            new { type = "hangup" },
            Ct
        );
        (await student.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("type")
            .GetString()
            .ShouldBe("hangup");

        await student.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
        await third.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
        await third.ShouldNotReceiveAsync(RealtimeEventNames.PeerJoined);
    }

    [Fact]
    public async Task SecondDevice_TakesOverVideo_OldDeviceHungUp_TutorResets()
    {
        var lesson = await LessonAsync();
        MoveTo(lesson.Session, TimeSpan.FromMinutes(1));
        var id = lesson.Session.Id;
        var studentToken = _s.StudentToken(lesson.Student);
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var phone1 = await HubAsync(studentToken);
        await JoinAsync(tutor, id);
        await JoinAsync(phone1, id);
        await tutor.WaitForAsync(RealtimeEventNames.PeerJoined);

        await using var phone2 = await HubAsync(studentToken);
        await JoinAsync(phone2, id);

        // Gia sư bỏ phiên WebRTC cũ (hangup "từ" học viên) để nhận offer của thiết bị mới; không báo rời/vào.
        var reset = await tutor.WaitForAsync(RealtimeEventNames.SignalReceived);
        reset.GetProperty("type").GetString().ShouldBe("hangup");
        reset.GetProperty("fromUserId").GetGuid().ShouldBe(lesson.Student);
        reset.GetProperty("payload").GetProperty("reason").GetString().ShouldBe("moved");
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.PeerLeft);
        // Thiết bị cũ nhận hangup "từ" gia sư để đóng phiên cũ.
        var hangup = await phone1.WaitForAsync(RealtimeEventNames.SignalReceived);
        hangup.GetProperty("type").GetString().ShouldBe("hangup");
        hangup.GetProperty("fromUserId").GetGuid().ShouldBe(_s.Tutor.UserId);
        // Máy cũ biết mình bị thay (hiện "Video đang mở ở thiết bị khác").
        hangup.GetProperty("payload").GetProperty("reason").GetString().ShouldBe("displaced");

        // Tín hiệu của gia sư chỉ tới thiết bị mới; tín hiệu từ thiết bị cũ bị bỏ.
        await tutor.Connection.InvokeAsync(
            "SendSignal",
            id,
            new { type = "offer", payload = new { sdp = "v=0 offer" } },
            Ct
        );
        (await phone2.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("type")
            .GetString()
            .ShouldBe("offer");
        await phone1.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
        await phone1.Connection.InvokeAsync(
            "SendSignal",
            id,
            new { type = "answer", payload = new { sdp = "v=0 stale" } },
            Ct
        );
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);

        // Thiết bị mới rời ⇒ video trả về thiết bị cũ: gia sư bỏ phiên cũ rồi được báo PeerJoined để gọi lại.
        await phone2.Connection.InvokeAsync("LeaveSession", id, Ct);
        (await tutor.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("type")
            .GetString()
            .ShouldBe("hangup");
        (await tutor.WaitForAsync(RealtimeEventNames.PeerJoined))
            .GetProperty("userId")
            .GetGuid()
            .ShouldBe(lesson.Student);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.PeerLeft);
        await tutor.Connection.InvokeAsync(
            "SendSignal",
            id,
            new { type = "offer", payload = new { sdp = "v=0 again" } },
            Ct
        );
        (await phone1.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("payload")
            .GetProperty("sdp")
            .GetString()
            .ShouldBe("v=0 again");
    }

    [Fact]
    public async Task BreakTimer_TutorSets_WholeRoomSynced_LateJoinerGetsIt_StudentForbidden()
    {
        var lesson = await LessonAsync();
        MoveTo(lesson.Session, TimeSpan.FromMinutes(1));
        var id = lesson.Session.Id;
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        var joined = await JoinAsync(tutor, id);
        joined.GetProperty("breakTimer").GetProperty("running").GetBoolean().ShouldBeFalse();
        await JoinAsync(student, id);

        var set = await tutor.Connection.InvokeAsync<JsonElement>(
            "SetBreakTimer",
            id,
            new { studyMinutes = 25, breakMinutes = 5 },
            Ct
        );
        set.GetProperty("running").GetBoolean().ShouldBeTrue();
        set.GetProperty("revision").GetInt64().ShouldBe(1);
        var pushed = await student.WaitForAsync(RealtimeEventNames.BreakTimerChanged);
        pushed.GetProperty("studyMinutes").GetInt32().ShouldBe(25);
        pushed.GetProperty("breakMinutes").GetInt32().ShouldBe(5);
        pushed.GetProperty("setByUserId").GetGuid().ShouldBe(_s.Tutor.UserId);
        pushed.TryGetProperty("serverNow", out _).ShouldBeTrue();
        // Người gọi cũng nhận (mọi thiết bị của gia sư đồng bộ).
        await tutor.WaitForAsync(RealtimeEventNames.BreakTimerChanged);

        // Thiết bị vào sau nhận trạng thái đồng hồ trong JoinSession.
        await using var laptop = await HubAsync(_s.StudentToken(lesson.Student));
        (await JoinAsync(laptop, id))
            .GetProperty("breakTimer")
            .GetProperty("running")
            .GetBoolean()
            .ShouldBeTrue();

        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("StopBreakTimer", id, Ct),
            "classroom.tutor_only"
        );
        await ShouldFailAsync(
            () =>
                tutor.Connection.InvokeAsync(
                    "SetBreakTimer",
                    id,
                    new { studyMinutes = 0, breakMinutes = 5 },
                    Ct
                ),
            "validation_failed"
        );

        // Thiếu tham số không được hiểu thành "dừng".
        await ShouldFailAsync(
            () => tutor.Connection.InvokeAsync("SetBreakTimer", id, (object?)null, Ct),
            "validation_failed"
        );

        await tutor.Connection.InvokeAsync<JsonElement>("StopBreakTimer", id, Ct);
        (await student.WaitForAsync(RealtimeEventNames.BreakTimerChanged))
            .GetProperty("running")
            .GetBoolean()
            .ShouldBeFalse();
    }

    [Fact]
    public async Task Attendance_TutorSets_StudentReports_OnlyTutorReceives_LateJoinerGetsState()
    {
        var lesson = await LessonAsync();
        MoveTo(lesson.Session, TimeSpan.FromMinutes(1));
        var id = lesson.Session.Id;
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        await JoinAsync(tutor, id);
        await JoinAsync(student, id);

        await tutor.Connection.InvokeAsync<JsonElement>(
            "SetAttendanceWatch",
            id,
            new
            {
                cameraMinutes = 15,
                idleMinutes = (int?)null,
                appExit = true,
            },
            Ct
        );
        var watch = await student.WaitForAsync(RealtimeEventNames.AttendanceWatchChanged);
        watch.GetProperty("enabled").GetBoolean().ShouldBeTrue();
        watch.GetProperty("cameraMinutes").GetInt32().ShouldBe(15);
        watch.GetProperty("idleMinutes").ValueKind.ShouldBe(JsonValueKind.Null);
        watch.GetProperty("appExit").GetBoolean().ShouldBeTrue();

        await student.Connection.InvokeAsync(
            "ReportAttendance",
            id,
            new
            {
                camera = "away",
                cameraSeconds = 900,
                idle = false,
                idleSeconds = 0,
                leftApp = true,
                leftSeconds = 2,
            },
            Ct
        );
        var report = await tutor.WaitForAsync(RealtimeEventNames.StudentAttendanceChanged);
        report.GetProperty("userId").GetGuid().ShouldBe(lesson.Student);
        report.GetProperty("camera").GetString().ShouldBe("away");
        report.GetProperty("leftApp").GetBoolean().ShouldBeTrue();
        await student.ShouldNotReceiveAsync(RealtimeEventNames.StudentAttendanceChanged);

        // Gia sư nối lại lấy được trạng thái; học viên chỉ thấy ngưỡng.
        (await tutor.Connection.InvokeAsync<JsonElement>("GetAttendance", id, Ct))
            .GetProperty("students")
            .GetArrayLength()
            .ShouldBe(1);
        (await student.Connection.InvokeAsync<JsonElement>("GetAttendance", id, Ct))
            .GetProperty("students")
            .GetArrayLength()
            .ShouldBe(0);

        await ShouldFailAsync(
            () =>
                student.Connection.InvokeAsync(
                    "SetAttendanceWatch",
                    id,
                    new { cameraMinutes = 1, idleMinutes = 1 },
                    Ct
                ),
            "classroom.attendance_tutor_only"
        );
        await ShouldFailAsync(
            () => tutor.Connection.InvokeAsync("SetAttendanceWatch", id, (object?)null, Ct),
            "validation_failed"
        );
        await ShouldFailAsync(
            () =>
                tutor.Connection.InvokeAsync(
                    "SetAttendanceWatch",
                    id,
                    new { cameraMinutes = 0, idleMinutes = 5 },
                    Ct
                ),
            "validation_failed"
        );
    }

    [Fact]
    public async Task Reaction_StudentToTutor_NotEchoed_TutorOnlyLowersHand()
    {
        var lesson = await LessonAsync();
        MoveTo(lesson.Session, TimeSpan.FromMinutes(1));
        var id = lesson.Session.Id;
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        await JoinAsync(tutor, id);
        await JoinAsync(student, id);

        await student.Connection.InvokeAsync("SendReaction", id, "raise_hand", Ct);
        var got = await tutor.WaitForAsync(RealtimeEventNames.ReactionReceived);
        got.GetProperty("kind").GetString().ShouldBe("raise_hand");
        got.GetProperty("fromUserId").GetGuid().ShouldBe(lesson.Student);
        await student.ShouldNotReceiveAsync(RealtimeEventNames.ReactionReceived);

        await tutor.Connection.InvokeAsync("SendReaction", id, "lower_hand", Ct);
        (await student.WaitForAsync(RealtimeEventNames.ReactionReceived))
            .GetProperty("kind")
            .GetString()
            .ShouldBe("lower_hand");
        await ShouldFailAsync(
            () => tutor.Connection.InvokeAsync("SendReaction", id, "understood", Ct),
            "classroom.reaction_not_allowed"
        );
        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("SendReaction", id, "bomb", Ct),
            "validation_failed"
        );
    }

    [Fact]
    public async Task InvalidStrokesAndSignals_Rejected_RateLimited()
    {
        var lesson = await LessonAsync();
        MoveTo(lesson.Session, TimeSpan.FromMinutes(-5));
        var id = lesson.Session.Id;
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        await JoinAsync(tutor, id);
        await JoinAsync(student, id);

        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("DrawStroke", id, Stroke("bad", x: 1.5), Ct),
            "validation_failed"
        );
        await ShouldFailAsync(
            () =>
                student.Connection.InvokeAsync(
                    "DrawStroke",
                    id,
                    new
                    {
                        id = "big",
                        tool = "pen",
                        color = "#FF0000",
                        width = 3,
                        points = Enumerable.Range(0, 2001).Select(_ => Corner),
                    },
                    Ct
                ),
            "validation_failed"
        );
        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("DrawStroke", id, Stroke("c", tool: "laser"), Ct),
            "validation_failed"
        );
        await ShouldFailAsync(
            () =>
                student.Connection.InvokeAsync(
                    "SendSignal",
                    id,
                    new { type = "offer", payload = new { sdp = new string('a', 17 * 1024) } },
                    Ct
                ),
            "validation_failed"
        );
        await ShouldFailAsync(
            () =>
                student.Connection.InvokeAsync(
                    "SendSignal",
                    id,
                    new { type = "bye", payload = new { } },
                    Ct
                ),
            "validation_failed"
        );
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.StrokeDrawn);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);

        // Đồng hồ giả đứng yên ⇒ cùng một giây: 60 sự kiện vẽ được, cái thứ 61 bị chặn.
        for (var i = 0; i < 60; i++)
        {
            await tutor.Connection.InvokeAsync("DrawStroke", id, Stroke($"r{i}", 0.01 * i), Ct);
        }

        await ShouldFailAsync(
            () => tutor.Connection.InvokeAsync("DrawStroke", id, Stroke("r60"), Ct),
            "classroom.rate_limited"
        );
        Factory.Time.Advance(TimeSpan.FromSeconds(1));
        await tutor.Connection.InvokeAsync("DrawStroke", id, Stroke("r61"), Ct);
    }
}
