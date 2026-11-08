using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Flows;

/// <summary>
/// Tiêu chí xong giai đoạn 4 (ROADMAP): một luồng realtime trọn vẹn qua HTTP API + 3 hub thật — học viên mở hội thoại
/// và hỏi gia sư qua <c>/hubs/chat</c>, gia sư trả lời → học viên đặt lịch và trả qua IPN VNPay tự ký → gia sư đang nối
/// <c>/hubs/notifications</c> nhận <c>BookingPaid</c> → gia sư xác nhận → học viên nhận <c>BookingConfirmed</c> → tiến
/// đồng hồ giả vào cửa sổ giờ học → REST phòng học trả iceServers → cả hai <c>JoinSession</c>, vẽ nét và trao đổi
/// offer/answer/ice qua <c>/hubs/classroom</c>.
/// </summary>
public class Phase4FlowTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static readonly double[][] StrokePoints =
    [
        [0.2, 0.2],
        [0.8, 0.6],
    ];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Fact]
    public async Task Chat_Book_Pay_NotifyRealtime_Confirm_JoinClassroom_Draw_Signal()
    {
        var student = await _s.StudentAsync("Học viên Minh");
        var tutorUser = _s.Tutor.UserId;

        // 1. Học viên mở hội thoại với gia sư (REST) rồi hỏi qua ChatHub; gia sư trả lời.
        var conversation = (
            await _s.SendOkAsync(
                HttpMethod.Post,
                "/api/conversations",
                _s.StudentToken(student),
                new { tutorId = _s.Tutor.Id },
                HttpStatusCode.Created
            )
        )
            .GetProperty("id")
            .GetGuid();

        await using (var studentChat = await ConnectAsync(RealtimeHubPaths.Chat, StudentToken()))
        await using (var tutorChat = await ConnectAsync(RealtimeHubPaths.Chat, TutorToken()))
        {
            var question = await studentChat.Connection.InvokeAsync<JsonElement>(
                "SendMessage",
                conversation,
                new
                {
                    type = "Text",
                    content = "Chào thầy, tối thứ Năm thầy có dạy Toán lớp 10 không ạ?",
                    clientMessageId = "q-1",
                },
                Ct
            );
            var asked = await tutorChat.WaitForAsync(RealtimeEventNames.MessageReceived);
            asked.GetProperty("id").GetGuid().ShouldBe(question.GetProperty("id").GetGuid());
            asked.GetProperty("senderId").GetGuid().ShouldBe(student);
            asked.GetProperty("conversationId").GetGuid().ShouldBe(conversation);

            await tutorChat.Connection.InvokeAsync<JsonElement>(
                "SendMessage",
                conversation,
                new { type = "Text", content = "Có em, em đặt lịch 18:00 nhé." },
                Ct
            );
            var answer = await studentChat.WaitForAsync(
                RealtimeEventNames.MessageReceived,
                p => p.GetProperty("senderId").GetGuid() == tutorUser
            );
            answer.GetProperty("content").GetString().ShouldBe("Có em, em đặt lịch 18:00 nhé.");
        }

        // Lịch sử hội thoại lưu đủ 2 tin (REST).
        var history = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/conversations/{conversation}/messages",
            StudentToken()
        );
        history.GetProperty("items").GetArrayLength().ShouldBe(2);

        // 2. Đặt lịch + trả qua IPN ⇒ gia sư đang nối NotificationHub nhận BookingPaid realtime.
        await using var tutorNotifications = await ConnectAsync(
            RealtimeHubPaths.Notifications,
            TutorToken()
        );
        await using var studentNotifications = await ConnectAsync(
            RealtimeHubPaths.Notifications,
            StudentToken()
        );

        var booking = await _s.BookAsync(student);
        await Factory.MarkBookingPaidAsync(booking);

        var paid = await tutorNotifications.WaitForAsync(
            RealtimeEventNames.NotificationReceived,
            p => p.GetProperty("type").GetString() == "BookingPaid"
        );
        paid.GetProperty("data").GetProperty("bookingId").GetGuid().ShouldBe(booking);
        paid.GetProperty("body").GetString()!.ShouldContain("Học viên Minh");

        // 3. Gia sư xác nhận ⇒ học viên nhận BookingConfirmed.
        await _s.ConfirmAsync(booking);
        var confirmed = await studentNotifications.WaitForAsync(
            RealtimeEventNames.NotificationReceived,
            p => p.GetProperty("type").GetString() == "BookingConfirmed"
        );
        confirmed.GetProperty("data").GetProperty("bookingId").GetGuid().ShouldBe(booking);

        // 4. Tiến đồng hồ giả vào cửa sổ giờ học (5 phút trước giờ bắt đầu).
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        Factory.Time.Advance(session.StartsAt.AddMinutes(-5) - Factory.Time.GetUtcNow());

        // REST phòng học: iceServers + vào được ngay.
        var info = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/classroom/sessions/{session.Id}",
            StudentToken()
        );
        info.GetProperty("canJoinNow").GetBoolean().ShouldBeTrue();
        info.GetProperty("iceServers").GetArrayLength().ShouldBeGreaterThan(0);
        info.GetProperty("iceServers")[0]
            .GetProperty("urls")[0]
            .GetString()!
            .ShouldStartWith("stun:");

        // 5. Cả hai vào phòng (token phát lại theo đồng hồ đã tiến).
        await using var a = await ConnectAsync(ClassroomHub.Path, StudentToken());
        await using var b = await ConnectAsync(ClassroomHub.Path, TutorToken());
        await a.Connection.InvokeAsync<JsonElement>("JoinSession", session.Id, Ct);
        var joinedB = await b.Connection.InvokeAsync<JsonElement>("JoinSession", session.Id, Ct);
        joinedB
            .GetProperty("participants")
            .EnumerateArray()
            .Select(p => p.GetProperty("userId").GetGuid())
            .ShouldBe([student, tutorUser], ignoreOrder: true);
        (await a.WaitForAsync(RealtimeEventNames.PeerJoined))
            .GetProperty("userId")
            .GetGuid()
            .ShouldBe(tutorUser);

        // A vẽ nét ⇒ B nhận, A không nhận vọng lại.
        await a.Connection.InvokeAsync(
            "DrawStroke",
            session.Id,
            new
            {
                id = "flow-1",
                tool = "pen",
                color = "#1D4ED8",
                width = 3,
                points = StrokePoints,
            },
            Ct
        );
        var drawn = await b.WaitForAsync(RealtimeEventNames.StrokeDrawn);
        drawn.GetProperty("userId").GetGuid().ShouldBe(student);
        drawn.GetProperty("stroke").GetProperty("id").GetString().ShouldBe("flow-1");
        await a.ShouldNotReceiveAsync(RealtimeEventNames.StrokeDrawn);

        // Trao đổi offer → answer → ice; mỗi bên nhận đúng tín hiệu của đối phương.
        await SignalAsync(a, session.Id, "offer", new { sdp = "v=0 offer" });
        var offer = await b.WaitForAsync(RealtimeEventNames.SignalReceived);
        offer.GetProperty("fromUserId").GetGuid().ShouldBe(student);
        offer.GetProperty("type").GetString().ShouldBe("offer");
        offer.GetProperty("payload").GetProperty("sdp").GetString().ShouldBe("v=0 offer");

        await SignalAsync(b, session.Id, "answer", new { sdp = "v=0 answer" });
        var answerSignal = await a.WaitForAsync(RealtimeEventNames.SignalReceived);
        answerSignal.GetProperty("fromUserId").GetGuid().ShouldBe(tutorUser);
        answerSignal.GetProperty("type").GetString().ShouldBe("answer");
        answerSignal.GetProperty("payload").GetProperty("sdp").GetString().ShouldBe("v=0 answer");

        await SignalAsync(
            a,
            session.Id,
            "ice",
            new { candidate = "candidate:1 1 udp 2122260223 10.0.0.2 54400 typ host" }
        );
        var ice = await b.WaitForAsync(RealtimeEventNames.SignalReceived);
        ice.GetProperty("type").GetString().ShouldBe("ice");
        ice.GetProperty("payload")
            .GetProperty("candidate")
            .GetString()!
            .ShouldStartWith("candidate:1");

        await a.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);
        await b.ShouldNotReceiveAsync(RealtimeEventNames.SignalReceived);

        string StudentToken() => _s.StudentToken(student);
        string TutorToken() => _s.TutorToken();
    }

    private Task<HubClient> ConnectAsync(string path, string token) =>
        HubClient.ConnectAsync(Factory, path, token);

    private static Task SignalAsync(HubClient hub, Guid session, string type, object payload) =>
        hub.Connection.InvokeAsync("SendSignal", session, new { type, payload }, Ct);
}
