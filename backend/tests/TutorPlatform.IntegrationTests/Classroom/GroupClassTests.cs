using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.GroupClasses;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Classroom;

/// <summary>
/// Buổi học nhóm (Đợt 3, ADR 0023) qua API + hub thật: gia sư mở lớp, học viên đặt chỗ (đủ chỗ, trùng giờ, tự đặt lớp mình),
/// huỷ chỗ/huỷ lớp + thông báo, chống IDOR; phòng học 1 gia sư + 2 học viên: thông tin phòng có đủ thành viên, tín hiệu
/// WebRTC có đích (mesh) chỉ tới đúng người, cảm xúc tới mọi người, gia sư hạ tay một học viên, người ngoài không vào được.
/// </summary>
public class GroupClassTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Api = "/api/group-classes";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    private object Body(
        DateTimeOffset? start = null,
        int capacity = 2,
        int minutes = 60,
        string title = "Ôn tập phương trình bậc hai"
    ) =>
        new
        {
            title,
            description = "Lớp nhóm nhỏ",
            subjectId = _s.MathId,
            startsAt = start ?? _s.Start(),
            durationMinutes = minutes,
            capacity,
            pricePerStudent = 100_000m,
        };

    private async Task<JsonElement> CreateAsync(DateTimeOffset? start = null, int capacity = 2) =>
        await _s.SendOkAsync(
            HttpMethod.Post,
            Api,
            _s.TutorToken(),
            Body(start, capacity),
            HttpStatusCode.Created
        );

    private Task<HttpResponseMessage> EnrollRawAsync(Guid id, Guid student) =>
        _s.SendAsync(HttpMethod.Post, $"{Api}/{id}/enroll", _s.StudentToken(student));

    private async Task EnrollAsync(Guid id, Guid student) =>
        await PaymentScenario.ShouldSucceedAsync(await EnrollRawAsync(id, student));

    private void MoveTo(DateTimeOffset target)
    {
        var now = Factory.Time.GetUtcNow();
        if (target > now)
        {
            Factory.Time.Advance(target - now);
        }
    }

    private Task<HubClient> HubAsync(string token) =>
        HubClient.ConnectAsync(Factory, ClassroomHub.Path, token);

    private static Task<JsonElement> JoinAsync(HubClient hub, Guid room) =>
        hub.Connection.InvokeAsync<JsonElement>("JoinSession", room, Ct);

    [Fact]
    public async Task Create_Enroll_UntilFull_ThenList_Mine_Detail()
    {
        var created = await CreateAsync(capacity: 2);
        var id = created.GetProperty("id").GetGuid();
        created.GetProperty("seatsLeft").GetInt32().ShouldBe(2);
        created.GetProperty("myRole").GetString().ShouldBe("Tutor");
        created.GetProperty("subjectName").GetString().ShouldBe("Toán");
        created.GetProperty("pricePerStudent").GetDecimal().ShouldBe(100_000m);

        var lan = await _s.StudentAsync("Lan");
        var minh = await _s.StudentAsync("Minh");
        var third = await _s.StudentAsync("Hà");
        await EnrollAsync(id, lan);
        await PaymentScenario.ShouldBeProblemAsync(
            await EnrollRawAsync(id, lan),
            HttpStatusCode.Conflict,
            "group_class.already_enrolled"
        );
        await EnrollAsync(id, minh);
        await PaymentScenario.ShouldBeProblemAsync(
            await EnrollRawAsync(id, third),
            HttpStatusCode.Conflict,
            "group_class.full"
        );

        // Học viên thấy số chỗ nhưng không thấy danh sách bạn cùng lớp; gia sư thấy cả hai tên.
        var studentView = await _s.SendOkAsync(HttpMethod.Get, $"{Api}/{id}", _s.StudentToken(lan));
        studentView.GetProperty("myRole").GetString().ShouldBe("Student");
        studentView.GetProperty("enrolledCount").GetInt32().ShouldBe(2);
        studentView.GetProperty("seatsLeft").GetInt32().ShouldBe(0);
        studentView.GetProperty("students").GetArrayLength().ShouldBe(0);
        var tutorView = await _s.SendOkAsync(HttpMethod.Get, $"{Api}/{id}", _s.TutorToken());
        tutorView
            .GetProperty("students")
            .EnumerateArray()
            .Select(s => s.GetProperty("fullName").GetString())
            .ShouldBe(["Lan", "Minh"], ignoreOrder: true);

        var list = await _s.SendOkAsync(HttpMethod.Get, Api, _s.StudentToken(third));
        list.GetProperty("totalCount").GetInt32().ShouldBe(1);
        list.GetProperty("items")[0].GetProperty("myRole").ValueKind.ShouldBe(JsonValueKind.Null);

        (await _s.SendOkAsync(HttpMethod.Get, $"{Api}/mine", _s.StudentToken(minh)))
            .GetArrayLength()
            .ShouldBe(1);
        (await _s.SendOkAsync(HttpMethod.Get, $"{Api}/mine", _s.StudentToken(third)))
            .GetArrayLength()
            .ShouldBe(0);
    }

    [Fact]
    public async Task Create_Validation_Roles_And_TutorOverlap()
    {
        var student = await _s.StudentAsync();
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, Api, _s.StudentToken(student), Body()),
            HttpStatusCode.Forbidden
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, Api, _s.TutorToken(), Body(capacity: 5)),
            HttpStatusCode.BadRequest,
            "validation_failed"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                Api,
                _s.TutorToken(),
                Body(start: Factory.Time.GetUtcNow().AddMinutes(-5))
            ),
            HttpStatusCode.BadRequest,
            "group_class.start_in_past"
        );

        // Trùng giờ với lớp nhóm khác của mình.
        var start = _s.Start(days: 1);
        await CreateAsync(start);
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                Api,
                _s.TutorToken(),
                Body(start: start.AddMinutes(30))
            ),
            HttpStatusCode.Conflict,
            "group_class.slot_taken"
        );

        // Trùng giờ với buổi 1-1 đã đặt (và ngược lại: đặt 1-1 vào giờ lớp nhóm bị chặn).
        var oneToOne = _s.Start(days: 3);
        await _s.BookPaidAsync(student, oneToOne);
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, Api, _s.TutorToken(), Body(start: oneToOne)),
            HttpStatusCode.Conflict,
            "group_class.slot_taken"
        );
        using var booking = await _s.PostBookingAsync(await _s.StudentAsync(), start);
        booking.StatusCode.ShouldBe(
            HttpStatusCode.Conflict,
            await PaymentScenario.TextAsync(booking)
        );
    }

    [Fact]
    public async Task Enroll_StudentConflict_OwnClass_Leave_Reenroll_Started()
    {
        var start = _s.Start();
        var id = (await CreateAsync(start, capacity: 3)).GetProperty("id").GetGuid();
        var student = await _s.StudentAsync("Lan");

        // Học viên đã có buổi 1-1 (gia sư khác) chồng giờ ⇒ không đặt chỗ được.
        var otherTutor = await _s.TutorAsync(150_000m);
        var busy = await _s.StudentAsync("Bận");
        await _s.BookPaidAsync(busy, start, tutor: otherTutor);
        await PaymentScenario.ShouldBeProblemAsync(
            await EnrollRawAsync(id, busy),
            HttpStatusCode.Conflict,
            "group_class.student_conflict"
        );

        // Gia sư không đặt chỗ lớp của mình (policy Student chặn từ ngoài cửa).
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, $"{Api}/{id}/enroll", _s.TutorToken()),
            HttpStatusCode.Forbidden
        );

        await EnrollAsync(id, student);
        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(HttpMethod.Delete, $"{Api}/{id}/enroll", _s.StudentToken(student))
        );
        await EnrollAsync(id, student);

        // Người không có chỗ huỷ ⇒ 404 (không lộ lớp có ai).
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Delete,
                $"{Api}/{id}/enroll",
                _s.StudentToken(await _s.StudentAsync())
            ),
            HttpStatusCode.NotFound,
            "group_class.not_found"
        );

        MoveTo(start.AddMinutes(1));
        await PaymentScenario.ShouldBeProblemAsync(
            await EnrollRawAsync(id, await _s.StudentAsync()),
            HttpStatusCode.Conflict,
            "group_class.started"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Delete, $"{Api}/{id}/enroll", _s.StudentToken(student)),
            HttpStatusCode.Conflict,
            "group_class.started"
        );
    }

    [Fact]
    public async Task Enroll_TwoOverlappingClasses_Concurrently_OnlyOneSucceeds()
    {
        // Đợt 9 (code-review): kiểm trùng lịch học viên không khoá ⇒ hai lần đặt chỗ song song ở hai lớp trùng giờ (hai gia
        // sư khác nhau, xmin khác dòng) cùng lọt. Giờ khoá lịch học viên như đặt lịch 1-1.
        var start = _s.Start();
        var first = (await CreateAsync(start, capacity: 3)).GetProperty("id").GetGuid();
        var otherTutor = await _s.TutorAsync(150_000m);
        var second = (
            await _s.SendOkAsync(
                HttpMethod.Post,
                Api,
                _s.TutorToken(otherTutor),
                Body(start.AddMinutes(30), capacity: 3, title: "Lớp trùng giờ"),
                HttpStatusCode.Created
            )
        )
            .GetProperty("id")
            .GetGuid();
        var student = await _s.StudentAsync("Đặt hai nơi");

        for (var round = 0; round < 5; round++)
        {
            var responses = await Task.WhenAll(
                EnrollRawAsync(first, student),
                EnrollRawAsync(second, student)
            );
            try
            {
                responses.Count(r => r.IsSuccessStatusCode).ShouldBeLessThanOrEqualTo(1);
            }
            finally
            {
                foreach (var response in responses)
                {
                    response.Dispose();
                }
            }

            await using var scope = Factory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (
                await db.Set<GroupClassEnrollment>()
                    .CountAsync(
                        e => e.StudentId == student && e.Status == GroupEnrollmentStatus.Active,
                        Ct
                    )
            ).ShouldBe(1);
        }
    }

    [Fact]
    public async Task Enroll_LastSeat_Concurrently_NeverOverbooks()
    {
        var id = (await CreateAsync(capacity: 2)).GetProperty("id").GetGuid();
        await EnrollAsync(id, await _s.StudentAsync("Đầu tiên"));
        var racers = await Task.WhenAll(
            Enumerable.Range(0, 4).Select(i => _s.StudentAsync($"Đua {i}"))
        );

        var responses = await Task.WhenAll(racers.Select(r => EnrollRawAsync(id, r)));
        try
        {
            responses.Count(r => r.IsSuccessStatusCode).ShouldBe(1);
            responses
                .Where(r => !r.IsSuccessStatusCode)
                .ShouldAllBe(r => r.StatusCode == HttpStatusCode.Conflict);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (
            await db.Set<GroupClassEnrollment>()
                .CountAsync(
                    e => e.GroupClassId == id && e.Status == GroupEnrollmentStatus.Active,
                    Ct
                )
        ).ShouldBe(2);
    }

    [Fact]
    public async Task Cancel_OnlyOwnTutor_NotifiesStudents_ClosesRoom()
    {
        var id = (await CreateAsync()).GetProperty("id").GetGuid();
        var lan = await _s.StudentAsync("Lan");
        await EnrollAsync(id, lan);

        var other = await _s.TutorAsync(150_000m);
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, $"{Api}/{id}/cancel", _s.TutorToken(other)),
            HttpStatusCode.NotFound,
            "group_class.not_found"
        );
        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(HttpMethod.Post, $"{Api}/{id}/cancel", _s.TutorToken())
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, $"{Api}/{id}/cancel", _s.TutorToken()),
            HttpStatusCode.Conflict,
            "group_class.closed"
        );

        var notes = (
            await _s.SendOkAsync(HttpMethod.Get, "/api/notifications", _s.StudentToken(lan))
        )
            .GetProperty("items")
            .EnumerateArray()
            .Where(n =>
                n.GetProperty("type").GetString() == nameof(NotificationType.GroupClassCancelled)
            )
            .ToList();
        notes.ShouldHaveSingleItem();

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Get,
                $"/api/classroom/sessions/{id}",
                _s.StudentToken(lan)
            ),
            HttpStatusCode.BadRequest,
            "classroom.session_unavailable"
        );
        (await _s.SendOkAsync(HttpMethod.Get, Api, _s.StudentToken(lan)))
            .GetProperty("totalCount")
            .GetInt32()
            .ShouldBe(0);
    }

    [Fact]
    public async Task Leave_WhileInRoom_Is409_SeatNotFreed_NoFifthStudent_AfterLeavingRoom_Ok()
    {
        // Đợt 9: trước đây học viên vào phòng (mở 15 phút trước giờ) rồi huỷ chỗ vẫn ở lại phòng; chỗ trống được người
        // khác đặt ⇒ phòng có nhiều học viên hơn sức chứa.
        var start = _s.Start();
        var id = (await CreateAsync(start, capacity: 2)).GetProperty("id").GetGuid();
        var lan = await _s.StudentAsync("Lan");
        var minh = await _s.StudentAsync("Minh");
        var third = await _s.StudentAsync("Người thứ ba");
        await EnrollAsync(id, lan);
        await EnrollAsync(id, minh);
        MoveTo(start.AddMinutes(-5));

        await using (var hub = await HubAsync(_s.StudentToken(lan)))
        {
            await JoinAsync(hub, id);
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(HttpMethod.Delete, $"{Api}/{id}/enroll", _s.StudentToken(lan)),
                HttpStatusCode.Conflict,
                "group_class.in_room"
            );
            await PaymentScenario.ShouldBeProblemAsync(
                await EnrollRawAsync(id, third),
                HttpStatusCode.Conflict,
                "group_class.full"
            );
        }

        // Rời phòng (ngắt kết nối) rồi huỷ chỗ: được; người thứ ba mới đặt được chỗ.
        // Ngắt kết nối được xử lý bất đồng bộ phía máy chủ ⇒ thử lại tới khi phòng ghi nhận đã rời.
        var deadline = DateTime.UtcNow.AddSeconds(10);
        HttpResponseMessage left;
        while (true)
        {
            left = await _s.SendAsync(
                HttpMethod.Delete,
                $"{Api}/{id}/enroll",
                _s.StudentToken(lan)
            );
            if (left.IsSuccessStatusCode || DateTime.UtcNow > deadline)
            {
                break;
            }

            await Task.Delay(50, Ct);
        }

        await PaymentScenario.ShouldSucceedAsync(left);
        await EnrollAsync(id, third);
    }

    [Fact]
    public async Task Room_OneTutorTwoStudents_Members_MeshSignals_Reactions_LowerHand()
    {
        var start = _s.Start();
        var id = (await CreateAsync(start)).GetProperty("id").GetGuid();
        var lan = await _s.StudentAsync("Lan");
        var minh = await _s.StudentAsync("Minh");
        var outsider = await _s.StudentAsync("Người lạ");
        await EnrollAsync(id, lan);
        await EnrollAsync(id, minh);
        MoveTo(start.AddMinutes(-5));

        var info = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/classroom/sessions/{id}",
            _s.StudentToken(lan)
        );
        info.GetProperty("isGroup").GetBoolean().ShouldBeTrue();
        info.GetProperty("canJoinNow").GetBoolean().ShouldBeTrue();
        info.GetProperty("myRole").GetString().ShouldBe("Student");
        info.GetProperty("counterpart").GetProperty("id").GetGuid().ShouldBe(_s.Tutor.UserId);
        info.GetProperty("fallbackMeetingUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        info.GetProperty("members")
            .EnumerateArray()
            .Select(m => m.GetProperty("userId").GetGuid())
            .ShouldBe([_s.Tutor.UserId, lan, minh], ignoreOrder: true);
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Get,
                $"/api/classroom/sessions/{id}",
                _s.StudentToken(outsider)
            ),
            HttpStatusCode.NotFound,
            "classroom.session_not_found"
        );

        await using var tutor = await HubAsync(_s.TutorToken());
        await using var hubLan = await HubAsync(_s.StudentToken(lan));
        await using var hubMinh = await HubAsync(_s.StudentToken(minh));
        await using var hubOut = await HubAsync(_s.StudentToken(outsider));
        await JoinAsync(tutor, id);
        await JoinAsync(hubLan, id);
        var joined = await JoinAsync(hubMinh, id);
        joined.GetProperty("participants").GetArrayLength().ShouldBe(3);
        (await Should.ThrowAsync<HubException>(() => JoinAsync(hubOut, id))).Message.ShouldContain(
            "classroom.session_not_found"
        );

        // Mesh: offer có đích chỉ tới đúng người nhận.
        await hubLan.Connection.InvokeAsync(
            "SendSignal",
            id,
            new
            {
                type = "offer",
                payload = new { sdp = "lan->minh" },
                toUserId = minh,
            },
            Ct
        );
        var offer = await hubMinh.WaitForAsync(RealtimeEventNames.SignalReceived);
        offer.GetProperty("fromUserId").GetGuid().ShouldBe(lan);
        offer.GetProperty("payload").GetProperty("sdp").GetString().ShouldBe("lan->minh");
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);

        // Đợt 15: báo tắt camera (tín hiệu media) chuyển tới đúng người nhận, giữ nguyên payload.
        await hubLan.Connection.InvokeAsync(
            "SendSignal",
            id,
            new
            {
                type = "media",
                payload = new { video = false },
                toUserId = minh,
            },
            Ct
        );
        var media = await hubMinh.WaitForAsync(RealtimeEventNames.SignalReceived);
        media.GetProperty("type").GetString().ShouldBe("media");
        media.GetProperty("fromUserId").GetGuid().ShouldBe(lan);
        media.GetProperty("payload").GetProperty("video").GetBoolean().ShouldBeFalse();
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);

        // Không đích (kiểu 1-1) ⇒ tới mọi người khác.
        await tutor.Connection.InvokeAsync(
            "SendSignal",
            id,
            new { type = "ice", payload = new { candidate = "x" } },
            Ct
        );
        await hubLan.WaitForAsync(RealtimeEventNames.SignalReceived);
        await hubMinh.WaitForAsync(RealtimeEventNames.SignalReceived);

        // Đích là người ngoài phòng ⇒ không ai nhận.
        await hubLan.Connection.InvokeAsync(
            "SendSignal",
            id,
            new
            {
                type = "offer",
                payload = new { sdp = "x" },
                toUserId = outsider,
            },
            Ct
        );
        await hubOut.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
        await hubMinh.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);

        // Cảm xúc của một học viên tới gia sư và bạn cùng lớp.
        await hubLan.Connection.InvokeAsync("SendReaction", id, "raise_hand", Ct);
        (await tutor.WaitForAsync(RealtimeEventNames.ReactionReceived))
            .GetProperty("fromUserId")
            .GetGuid()
            .ShouldBe(lan);
        await hubMinh.WaitForAsync(RealtimeEventNames.ReactionReceived);

        // Gia sư hạ tay đúng Lan; học viên không được hạ tay người khác.
        await tutor.Connection.InvokeAsync("LowerHandOf", id, lan, Ct);
        var lowered = await hubLan.WaitForAsync(RealtimeEventNames.ReactionReceived);
        lowered.GetProperty("kind").GetString().ShouldBe("lower_hand");
        lowered.GetProperty("targetUserId").GetGuid().ShouldBe(lan);
        (
            await Should.ThrowAsync<HubException>(() =>
                hubMinh.Connection.InvokeAsync("LowerHandOf", id, lan, Ct)
            )
        ).Message.ShouldContain("classroom.reaction_not_allowed");
    }
}
