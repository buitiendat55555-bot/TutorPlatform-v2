using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Classroom;

/// <summary>
/// Kịch bản biên bổ sung cho phòng học (GD4 Task 5, R8–R10) qua HubConnection thật: biên đúng của cửa sổ vào lớp và thao
/// tác sau khi cửa sổ đóng trên kết nối đã join; một người nhiều kết nối (PeerJoined/PeerLeft một lần, signal chỉ tới
/// kết nối của đối phương — không tới thiết bị khác của chính mình); đối phương chưa vào ⇒ signal không tới ai; kết nối ở
/// phòng khác ⇒ <c>already_in_session</c>; biên nét vẽ/payload; message &gt; 64 KB đóng kết nối; rate limit signal.
/// </summary>
public class ClassroomEdgeCaseTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    private sealed record Lesson(Guid BookingId, BookingSession Session, Guid Student);

    private async Task<Lesson> LessonAsync(
        DateTimeOffset? start = null,
        TutorProfile? tutor = null,
        Guid? student = null
    )
    {
        var who = student ?? await _s.StudentAsync("Học viên Lan");
        var booking = await _s.BookPaidAsync(who, start, tutor: tutor);
        await _s.ConfirmAsync(booking, tutor);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        return new Lesson(booking, session, who);
    }

    /// <summary>Đặt đồng hồ đúng tại <paramref name="at"/> (chỉ tiến).</summary>
    private void MoveToInstant(DateTimeOffset at)
    {
        var now = Factory.Time.GetUtcNow();
        at.ShouldBeGreaterThanOrEqualTo(now, "Đồng hồ giả chỉ tiến.");
        if (at > now)
        {
            Factory.Time.Advance(at - now);
        }
    }

    private Task<HubClient> HubAsync(string token) =>
        HubClient.ConnectAsync(Factory, ClassroomHub.Path, token);

    private static Task<JsonElement> JoinAsync(HubClient hub, Guid session) =>
        hub.Connection.InvokeAsync<JsonElement>("JoinSession", session, Ct);

    private static object Stroke(
        string id,
        int points = 2,
        string tool = "pen",
        string? text = null
    ) =>
        new
        {
            id,
            tool,
            color = "#00AA00",
            width = 4,
            points = Enumerable.Range(0, points).Select(i => new[] { (i % 100) / 100.0, 0.5 }),
            text,
        };

    private static async Task ShouldFailAsync(Func<Task> call, string code) =>
        (await Should.ThrowAsync<HubException>(call)).Message.ShouldContain(code);

    // ---------- Cửa sổ vào lớp (R9) ----------

    /// <summary>Đúng <c>StartsAt − 15 phút</c> vào được; 1 giây trước đó thì không.</summary>
    [Fact]
    public async Task Window_LowerBound_IsInclusive()
    {
        var lesson = await LessonAsync();
        var from = lesson.Session.StartsAt.AddMinutes(-15);

        MoveToInstant(from.AddSeconds(-1));
        await using (var early = await HubAsync(_s.StudentToken(lesson.Student)))
        {
            await ShouldFailAsync(
                () => JoinAsync(early, lesson.Session.Id),
                "classroom.outside_window"
            );
        }

        MoveToInstant(from);
        await using var onTime = await HubAsync(_s.StudentToken(lesson.Student));
        (await JoinAsync(onTime, lesson.Session.Id))
            .GetProperty("sessionId")
            .GetGuid()
            .ShouldBe(lesson.Session.Id);
    }

    /// <summary>Đúng <c>EndsAt + 30 phút</c> vào được; 1 giây sau thì không.</summary>
    [Fact]
    public async Task Window_UpperBound_IsInclusive()
    {
        var lesson = await LessonAsync();
        var until = lesson.Session.EndsAt.AddMinutes(30);

        MoveToInstant(until);
        await using (var last = await HubAsync(_s.StudentToken(lesson.Student)))
        {
            await JoinAsync(last, lesson.Session.Id);
        }

        MoveToInstant(until.AddSeconds(1));
        await using var late = await HubAsync(_s.StudentToken(lesson.Student));
        await ShouldFailAsync(() => JoinAsync(late, lesson.Session.Id), "classroom.outside_window");
    }

    /// <summary>
    /// Kết nối đã join khi còn trong giờ: quá <c>EndsAt + 30 phút</c> thì mọi thao tác trong phòng bị từ chối
    /// <c>classroom.outside_window</c> và người kia không nhận gì.
    /// </summary>
    [Fact]
    public async Task JoinedConnection_AfterWindowCloses_IsRejected_AndNothingIsRelayed()
    {
        var lesson = await LessonAsync();
        var id = lesson.Session.Id;
        // Vào sát cuối cửa sổ để token (15 phút) còn hạn khi cửa sổ đóng.
        MoveToInstant(lesson.Session.EndsAt.AddMinutes(25));
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        await JoinAsync(tutor, id);
        await JoinAsync(student, id);
        await student.Connection.InvokeAsync("DrawStroke", id, Stroke("truoc"), Ct);
        await tutor.WaitForAsync(RealtimeEventNames.StrokeDrawn);

        MoveToInstant(lesson.Session.EndsAt.AddMinutes(30).AddSeconds(1));

        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("DrawStroke", id, Stroke("sau"), Ct),
            "classroom.outside_window"
        );
        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("UndoStroke", id, "truoc", Ct),
            "classroom.outside_window"
        );
        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("ClearBoard", id, Ct),
            "classroom.outside_window"
        );
        await ShouldFailAsync(
            () => student.Connection.InvokeAsync<JsonElement>("SaveSnapshot", id, Ct),
            "classroom.outside_window"
        );
        await ShouldFailAsync(
            () =>
                student.Connection.InvokeAsync(
                    "SendSignal",
                    id,
                    new { type = "offer", payload = new { sdp = "x" } },
                    Ct
                ),
            "classroom.outside_window"
        );
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.StrokeDrawn);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.StrokeUndone);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.BoardCleared);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
    }

    // ---------- Một người nhiều kết nối ----------

    [Fact]
    public async Task MultipleConnections_PeerEventsOnce_SignalsOnlyToLatestCounterpartConnection()
    {
        var lesson = await LessonAsync();
        var id = lesson.Session.Id;
        MoveToInstant(lesson.Session.StartsAt.AddMinutes(-5));
        await using var tutor = await HubAsync(_s.TutorToken());
        await JoinAsync(tutor, id);

        await using var phone = await HubAsync(_s.StudentToken(lesson.Student));
        await using var laptop = await HubAsync(_s.StudentToken(lesson.Student));
        await JoinAsync(phone, id);
        (await tutor.WaitForAsync(RealtimeEventNames.PeerJoined))
            .GetProperty("userId")
            .GetGuid()
            .ShouldBe(lesson.Student);
        var second = await JoinAsync(laptop, id);
        // Kết nối thứ hai của cùng người: không báo PeerJoined lần nữa; participants mỗi người một dòng.
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.PeerJoined);
        second.GetProperty("participants").GetArrayLength().ShouldBe(2);
        // Gọi lại JoinSession trên cùng kết nối: idempotent, không báo lại.
        await JoinAsync(laptop, id);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.PeerJoined);

        // Laptop vào sau giữ video: gia sư nhận hangup (bỏ phiên với điện thoại), điện thoại nhận hangup từ gia sư.
        (await tutor.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("type")
            .GetString()
            .ShouldBe("hangup");
        (await phone.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("fromUserId")
            .GetGuid()
            .ShouldBe(_s.Tutor.UserId);

        // Gia sư gửi signal ⇒ chỉ kết nối giữ video (laptop) của học viên nhận.
        await tutor.Connection.InvokeAsync(
            "SendSignal",
            id,
            new { type = "offer", payload = new { sdp = "o" } },
            Ct
        );
        (await laptop.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("fromUserId")
            .GetGuid()
            .ShouldBe(_s.Tutor.UserId);
        await phone.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);

        // Học viên gửi từ laptop ⇒ chỉ gia sư nhận, điện thoại của chính học viên KHÔNG nhận.
        await laptop.Connection.InvokeAsync(
            "SendSignal",
            id,
            new { type = "ice", payload = new { candidate = "c" } },
            Ct
        );
        (await tutor.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("type")
            .GetString()
            .ShouldBe("ice");
        await laptop.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
        await phone.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);

        // Nét vẽ: mọi kết nối KHÁC (kể cả thiết bị khác của người vẽ) nhận, người vẽ không nhận lại.
        await phone.Connection.InvokeAsync("DrawStroke", id, Stroke("p1"), Ct);
        await tutor.WaitForAsync(RealtimeEventNames.StrokeDrawn);
        await laptop.WaitForAsync(RealtimeEventNames.StrokeDrawn);
        await phone.ShouldNotReceiveAsync(RealtimeEventNames.StrokeDrawn);

        // Rời từ một kết nối: vẫn còn kết nối khác ⇒ không PeerLeft; rời nốt ⇒ PeerLeft đúng một lần.
        await phone.Connection.InvokeAsync("LeaveSession", id, Ct);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.PeerLeft);
        await laptop.Connection.StopAsync(Ct);
        (await tutor.WaitForAsync(RealtimeEventNames.PeerLeft))
            .GetProperty("userId")
            .GetGuid()
            .ShouldBe(lesson.Student);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.PeerLeft);

        // Đối phương đã rời hết ⇒ signal thành công nhưng không tới ai (kể cả kết nối đã LeaveSession).
        await tutor.Connection.InvokeAsync("SendSignal", id, new { type = "hangup" }, Ct);
        await phone.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
    }

    [Fact]
    public async Task Signal_BeforeCounterpartJoins_GoesToNobody_EvenIfCounterpartIsConnected()
    {
        var lesson = await LessonAsync();
        var id = lesson.Session.Id;
        MoveToInstant(lesson.Session.StartsAt);
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        await JoinAsync(tutor, id);

        // Học viên đã kết nối hub nhưng chưa JoinSession ⇒ không nhận gì của phòng.
        await tutor.Connection.InvokeAsync(
            "SendSignal",
            id,
            new { type = "offer", payload = new { sdp = "o" } },
            Ct
        );
        await tutor.Connection.InvokeAsync("DrawStroke", id, Stroke("t1"), Ct);
        await student.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
        await student.ShouldNotReceiveAsync(RealtimeEventNames.StrokeDrawn);

        // Vào sau thì nhận trạng thái bảng qua JoinSession (không phát lại signal cũ).
        var joined = await JoinAsync(student, id);
        joined
            .GetProperty("strokes")
            .EnumerateArray()
            .Select(s => s.GetProperty("id").GetString())
            .ShouldBe(["t1"]);
        await student.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
    }

    // ---------- Một kết nối ở tối đa một phòng ----------

    /// <summary>
    /// Gia sư có hai buổi liên tiếp (cửa sổ chồng nhau): kết nối đang ở phòng buổi 1 gọi <c>JoinSession</c> buổi 2 ⇒
    /// <c>classroom.already_in_session</c>; thao tác vào buổi 2 ⇒ <c>not_joined</c>; rời buổi 1 rồi vào buổi 2 được.
    /// </summary>
    [Fact]
    public async Task Connection_InOneRoom_CannotJoinOrActInAnother_UntilItLeaves()
    {
        var first = await LessonAsync(start: _s.Start());
        var second = await LessonAsync(start: _s.Start().AddHours(2));
        // 19:50 giờ VN: buổi 1 (18:00–19:30) còn trong cửa sổ tới 20:00; buổi 2 (20:00) mở từ 19:45.
        MoveToInstant(first.Session.StartsAt.AddMinutes(110));
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var secondStudent = await HubAsync(_s.StudentToken(second.Student));
        await JoinAsync(tutor, first.Session.Id);
        await JoinAsync(secondStudent, second.Session.Id);

        await ShouldFailAsync(
            () => JoinAsync(tutor, second.Session.Id),
            "classroom.already_in_session"
        );
        await ShouldFailAsync(
            () => tutor.Connection.InvokeAsync("DrawStroke", second.Session.Id, Stroke("x"), Ct),
            "classroom.not_joined"
        );
        await ShouldFailAsync(
            () => tutor.Connection.InvokeAsync("LeaveSession", second.Session.Id, Ct),
            "classroom.not_joined"
        );
        await secondStudent.ShouldNotReceiveAsync(RealtimeEventNames.PeerJoined);
        await secondStudent.ShouldNotReceiveAsync(RealtimeEventNames.StrokeDrawn);

        await tutor.Connection.InvokeAsync("LeaveSession", first.Session.Id, Ct);
        await JoinAsync(tutor, second.Session.Id);
        (await secondStudent.WaitForAsync(RealtimeEventNames.PeerJoined))
            .GetProperty("userId")
            .GetGuid()
            .ShouldBe(_s.Tutor.UserId);
    }

    // ---------- Biên nét vẽ / payload ----------

    [Fact]
    public async Task StrokeAndSignal_Boundaries_AtLimitAccepted_OverLimitRejected()
    {
        var lesson = await LessonAsync();
        var id = lesson.Session.Id;
        MoveToInstant(lesson.Session.StartsAt);
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        await JoinAsync(tutor, id);
        await JoinAsync(student, id);

        // Đúng 2000 điểm, chữ 500 ký tự: nhận.
        await student.Connection.InvokeAsync("DrawStroke", id, Stroke("max", points: 2000), Ct);
        (await tutor.WaitForAsync(RealtimeEventNames.StrokeDrawn))
            .GetProperty("stroke")
            .GetProperty("points")
            .GetArrayLength()
            .ShouldBe(2000);
        await student.Connection.InvokeAsync(
            "DrawStroke",
            id,
            Stroke("txt", points: 1, tool: "text", text: new string('a', 500)),
            Ct
        );
        await tutor.WaitForAsync(RealtimeEventNames.StrokeDrawn);

        var invalid = new object[]
        {
            Stroke("txt2", points: 1, tool: "text", text: new string('a', 501)),
            Stroke("pen-text", tool: "pen", text: "x"),
            Stroke("no-text", points: 1, tool: "text"),
            Stroke("no-points", points: 0),
            new
            {
                id = "bad-color",
                tool = "pen",
                color = "red",
                width = 3,
                points = new[] { new[] { 0.1, 0.1 } },
            },
            new
            {
                id = "thin",
                tool = "pen",
                color = "#000000",
                width = 0,
                points = new[] { new[] { 0.1, 0.1 } },
            },
            new
            {
                id = "fat",
                tool = "pen",
                color = "#000000",
                width = 51,
                points = new[] { new[] { 0.1, 0.1 } },
            },
            new
            {
                id = "neg",
                tool = "pen",
                color = "#000000",
                width = 3,
                points = new[] { new[] { -0.01, 0.1 } },
            },
            Stroke("<script>"),
            Stroke(new string('a', 65)),
        };
        foreach (var stroke in invalid)
        {
            await ShouldFailAsync(
                () => student.Connection.InvokeAsync("DrawStroke", id, stroke, Ct),
                "validation_failed"
            );
        }

        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("DrawStroke", id, (object?)null, Ct),
            "validation_failed"
        );
        await ShouldFailAsync(
            () => student.Connection.InvokeAsync("UndoStroke", id, "<x>", Ct),
            "validation_failed"
        );
        await ShouldFailAsync(
            () =>
                student.Connection.InvokeAsync(
                    "SendSignal",
                    id,
                    new { type = "OFFER", payload = new { } },
                    Ct
                ),
            "validation_failed"
        );
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.StrokeDrawn);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.StrokeUndone);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);

        // Payload signal ~15 KB (dưới 16 KB) được chuyển nguyên vẹn.
        var sdp = new string('s', 15 * 1024);
        await student.Connection.InvokeAsync(
            "SendSignal",
            id,
            new { type = "offer", payload = new { sdp } },
            Ct
        );
        (await tutor.WaitForAsync(RealtimeEventNames.SignalReceived))
            .GetProperty("payload")
            .GetProperty("sdp")
            .GetString()
            .ShouldBe(sdp);

        var state = await JoinAsync(student, id);
        state
            .GetProperty("strokes")
            .EnumerateArray()
            .Select(s => s.GetProperty("id").GetString())
            .ShouldBe(["max", "txt"]);
    }

    [Fact]
    public async Task SignalRateLimit_51stInSameSecondRejected_NotRelayed()
    {
        var lesson = await LessonAsync();
        var id = lesson.Session.Id;
        MoveToInstant(lesson.Session.StartsAt);
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        await JoinAsync(tutor, id);
        await JoinAsync(student, id);

        for (var i = 0; i < 50; i++)
        {
            await student.Connection.InvokeAsync(
                "SendSignal",
                id,
                new { type = "ice", payload = new { n = i } },
                Ct
            );
        }

        await ShouldFailAsync(
            () =>
                student.Connection.InvokeAsync(
                    "SendSignal",
                    id,
                    new { type = "ice", payload = new { n = 50 } },
                    Ct
                ),
            "classroom.rate_limited"
        );
        for (var i = 0; i < 50; i++)
        {
            (await tutor.WaitForAsync(RealtimeEventNames.SignalReceived))
                .GetProperty("payload")
                .GetProperty("n")
                .GetInt32()
                .ShouldBe(i);
        }

        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
        // Giới hạn signal tách biệt với vẽ.
        await student.Connection.InvokeAsync("DrawStroke", id, Stroke("ok"), Ct);
    }

    /// <summary>Message hub &gt; 64 KB (nét vẽ khổng lồ) ⇒ server đóng kết nối, không lưu nét, người kia không nhận.</summary>
    [Fact]
    public async Task HubMessage_Over64KB_ClosesConnection()
    {
        var lesson = await LessonAsync();
        var id = lesson.Session.Id;
        MoveToInstant(lesson.Session.StartsAt);
        await using var tutor = await HubAsync(_s.TutorToken());
        await using var student = await HubAsync(_s.StudentToken(lesson.Student));
        await JoinAsync(tutor, id);
        await JoinAsync(student, id);
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        student.Connection.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };

        Exception? error = null;
        try
        {
            await student.Connection.InvokeAsync(
                "DrawStroke",
                id,
                Stroke("huge", points: 1, tool: "text", text: new string('x', 80 * 1024)),
                Ct
            );
        }
#pragma warning disable CA1031 // Kiểu lỗi phụ thuộc thời điểm đóng kết nối — chỉ cần có lỗi.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            error = ex;
        }

        error.ShouldNotBeNull();
        await closed.Task.WaitAsync(HubClient.DefaultTimeout, Ct);
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.StrokeDrawn);
        // Kết nối bị đóng ⇒ tự rời phòng.
        (await tutor.WaitForAsync(RealtimeEventNames.PeerLeft))
            .GetProperty("userId")
            .GetGuid()
            .ShouldBe(lesson.Student);
        await using var scope = Factory.CreateScope();
        (
            await scope
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .WhiteboardSnapshots.CountAsync(Ct)
        ).ShouldBe(0);
    }
}
