using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Notifications;

/// <summary>
/// Thông báo (GD4 Task 4 — tiêu chí xong): gia sư nối <c>/hubs/notifications</c> nhận <c>BookingPaid</c> khi học viên trả
/// qua IPN; học viên nhận <c>BookingConfirmed</c>; REST danh sách/đếm/đánh dấu đã đọc (IDOR 404); giao dịch lỗi ⇒ không
/// lưu, không đẩy; <c>NewMessage</c> chỉ khi người nhận không mở <c>ChatHub</c>, gộp theo hội thoại.
/// </summary>
public class NotificationTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Base = "/api/notifications";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Fact]
    public async Task TutorOnHub_ReceivesBookingPaidAfterIpn_StudentReceivesBookingConfirmed()
    {
        var student = await _s.StudentAsync("Học viên Lan");
        await using var tutorHub = await NotificationClientAsync(_s.TutorToken());
        await using var studentHub = await NotificationClientAsync(_s.StudentToken(student));

        var booking = await _s.BookAsync(student);
        // Chưa trả ⇒ gia sư chưa được báo gì.
        await tutorHub.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);

        await Factory.MarkBookingPaidAsync(booking);

        var paid = await tutorHub.WaitForAsync(RealtimeEventNames.NotificationReceived);
        paid.GetProperty("type").GetString().ShouldBe("BookingPaid");
        paid.GetProperty("data").GetProperty("bookingId").GetGuid().ShouldBe(booking);
        paid.GetProperty("title").GetString().ShouldBe("Lịch đặt mới chờ xác nhận");
        paid.GetProperty("body").GetString()!.ShouldContain("Học viên Lan");
        paid.GetProperty("body").GetString()!.ShouldContain("Toán");
        paid.GetProperty("isRead").GetBoolean().ShouldBeFalse();
        (await tutorHub.WaitForAsync(RealtimeEventNames.UnreadCountChanged)).GetInt32().ShouldBe(1);
        await studentHub.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);

        // Bản ghi lưu DB khớp sự kiện (offline vẫn xem lại được).
        var list = await _s.SendOkAsync(HttpMethod.Get, Base, _s.TutorToken());
        list.GetProperty("totalCount").GetInt32().ShouldBe(1);
        list.GetProperty("items")[0]
            .GetProperty("id")
            .GetGuid()
            .ShouldBe(paid.GetProperty("id").GetGuid());

        await _s.ConfirmAsync(booking);

        var confirmed = await studentHub.WaitForAsync(RealtimeEventNames.NotificationReceived);
        confirmed.GetProperty("type").GetString().ShouldBe("BookingConfirmed");
        confirmed.GetProperty("data").GetProperty("bookingId").GetGuid().ShouldBe(booking);
        confirmed.GetProperty("body").GetString()!.ShouldContain("Gia sư Toán");
        await tutorHub.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);
    }

    [Fact]
    public async Task RestEndpoints_ListCountReadReadAll_OwnOnly_PushUnreadCount()
    {
        var student = await _s.StudentAsync();
        var other = await _s.StudentAsync("Người khác");
        var first = await _s.BookPaidAsync(student);
        await _s.BookPaidAsync(student, _s.Start(days: 1));
        await _s.RejectAsync(first);
        var tutorToken = _s.TutorToken();
        var studentToken = _s.StudentToken(student);

        (await UnreadAsync(tutorToken)).ShouldBe(2);
        (await UnreadAsync(studentToken)).ShouldBe(1);
        (await UnreadAsync(_s.StudentToken(other))).ShouldBe(0);

        var list = await _s.SendOkAsync(HttpMethod.Get, $"{Base}?page=1&pageSize=1", tutorToken);
        list.GetProperty("totalCount").GetInt32().ShouldBe(2);
        list.GetProperty("items").GetArrayLength().ShouldBe(1);

        using (var response = await _s.SendAsync(HttpMethod.Get, Base, tutorToken))
        {
            response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        }

        var studentItem = (
            await _s.SendOkAsync(HttpMethod.Get, $"{Base}?unreadOnly=true", studentToken)
        ).GetProperty("items")[0];
        studentItem.GetProperty("type").GetString().ShouldBe("BookingRejected");
        studentItem.GetProperty("body").GetString()!.ShouldContain("300.000 đ");
        var studentNotification = studentItem.GetProperty("id").GetGuid();

        // IDOR: thông báo của người khác ⇒ 404, không đổi gì.
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, $"{Base}/{studentNotification}/read", tutorToken),
            HttpStatusCode.NotFound,
            "notification.not_found"
        );
        (await UnreadAsync(studentToken)).ShouldBe(1);

        await using var studentHub = await NotificationClientAsync(studentToken);
        var read = await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{studentNotification}/read",
            studentToken
        );
        read.GetProperty("isRead").GetBoolean().ShouldBeTrue();
        (await studentHub.WaitForAsync(RealtimeEventNames.UnreadCountChanged))
            .GetInt32()
            .ShouldBe(0);
        // Idempotent: đọc lại không đổi mốc, không đẩy lại.
        var again = await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{studentNotification}/read",
            studentToken
        );
        again
            .GetProperty("readAt")
            .GetDateTimeOffset()
            .ShouldBe(read.GetProperty("readAt").GetDateTimeOffset());
        await studentHub.ShouldNotReceiveAsync(RealtimeEventNames.UnreadCountChanged);
        (await _s.SendOkAsync(HttpMethod.Get, $"{Base}?unreadOnly=true", studentToken))
            .GetProperty("totalCount")
            .GetInt32()
            .ShouldBe(0);

        await using var tutorHub = await NotificationClientAsync(tutorToken);
        (await _s.SendOkAsync(HttpMethod.Post, $"{Base}/read-all", tutorToken))
            .GetProperty("count")
            .GetInt32()
            .ShouldBe(0);
        (await tutorHub.WaitForAsync(RealtimeEventNames.UnreadCountChanged)).GetInt32().ShouldBe(0);
        (await UnreadAsync(tutorToken)).ShouldBe(0);
        (await UnreadAsync(studentToken)).ShouldBe(0);
    }

    [Fact]
    public async Task Anonymous_Gets401()
    {
        using var client = Factory.CreateClient();
        using var response = await client.GetAsync(Base, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task FailedBusinessTransaction_LeavesNoNotification_AndPushesNothing()
    {
        // Ví trống: trả bằng ví thất bại sau khi thông báo đã được thêm vào DbContext ⇒ rollback cả thông báo.
        var student = await _s.StudentAsync();
        var booking = await _s.BookAsync(student);
        await using var tutorHub = await NotificationClientAsync(_s.TutorToken());

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/pay-with-wallet",
                _s.StudentToken(student),
                new { }
            ),
            HttpStatusCode.BadRequest,
            "wallet.insufficient_funds"
        );

        await tutorHub.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);
        await tutorHub.ShouldNotReceiveAsync(RealtimeEventNames.UnreadCountChanged);
        (await CountAsync(_s.Tutor.UserId)).ShouldBe(0);
    }

    [Fact]
    public async Task NewMessage_OnlyWhenRecipientHasNoOpenChat_MergedPerConversation()
    {
        var student = await _s.StudentAsync("Học viên An");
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
        await using var tutorNotifications = await NotificationClientAsync(_s.TutorToken());

        // Gia sư không mở ChatHub (chỉ NotificationHub) ⇒ có thông báo.
        await SendTextAsync(student, conversation, "Thầy ơi");
        var first = await tutorNotifications.WaitForAsync(RealtimeEventNames.NotificationReceived);
        first.GetProperty("type").GetString().ShouldBe("NewMessage");
        first.GetProperty("title").GetString().ShouldBe("Tin nhắn mới từ Học viên An");
        first.GetProperty("body").GetString().ShouldBe("Thầy ơi");
        first.GetProperty("data").GetProperty("conversationId").GetGuid().ShouldBe(conversation);

        first
            .GetProperty("updatedAt")
            .GetDateTimeOffset()
            .ShouldBe(first.GetProperty("createdAt").GetDateTimeOffset());
        Factory.Time.Advance(TimeSpan.FromSeconds(5));

        // Tin thứ hai: gộp vào cùng bản ghi.
        await SendTextAsync(student, conversation, "Em hỏi bài");
        var merged = await tutorNotifications.WaitForAsync(RealtimeEventNames.NotificationReceived);
        merged.GetProperty("id").GetGuid().ShouldBe(first.GetProperty("id").GetGuid());
        // Cùng id ⇒ client thay thế khi updatedAt mới hơn.
        merged
            .GetProperty("updatedAt")
            .GetDateTimeOffset()
            .ShouldBeGreaterThan(first.GetProperty("updatedAt").GetDateTimeOffset());
        merged.GetProperty("data").GetProperty("count").GetInt32().ShouldBe(2);
        merged.GetProperty("body").GetString().ShouldBe("2 tin nhắn mới. Mới nhất: Em hỏi bài");
        (await CountAsync(_s.Tutor.UserId)).ShouldBe(1);

        // Gia sư mở ChatHub ⇒ đã nhận MessageReceived, không tạo/đẩy thông báo.
        await using var tutorChat = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Chat,
            _s.TutorToken()
        );
        await SendTextAsync(student, conversation, "Thầy có đó không");
        await tutorChat.WaitForAsync(RealtimeEventNames.MessageReceived);
        await tutorNotifications.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);
        (await CountAsync(_s.Tutor.UserId)).ShouldBe(1);
        await using (var scope = Factory.CreateScope())
        {
            var stored = await scope
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .Notifications.AsNoTracking()
                .SingleAsync(Ct);
            stored.Body.ShouldBe("2 tin nhắn mới. Mới nhất: Em hỏi bài");
        }
    }

    [Fact]
    public async Task AdminRejectsWithdrawal_OwnerNotified()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.RejectAsync(booking); // hoàn 300.000 đ về ví học viên
        var withdrawal = (
            await _s.SendOkAsync(
                HttpMethod.Post,
                "/api/withdrawals",
                _s.StudentToken(student),
                new
                {
                    amount = 100_000m,
                    bankName = "Vietcombank",
                    bankAccount = "0123456789",
                    accountHolder = "NGUYEN VAN A",
                },
                HttpStatusCode.Created
            )
        ).GetProperty("id").GetGuid();
        var admin = await _s.AdminAsync();
        await using var studentHub = await NotificationClientAsync(_s.StudentToken(student));

        await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/admin/withdrawals/{withdrawal}/reject",
            _s.AdminToken(admin),
            new { reason = "Sai tên chủ tài khoản" }
        );

        var received = await studentHub.WaitForAsync(RealtimeEventNames.NotificationReceived);
        received.GetProperty("type").GetString().ShouldBe("WithdrawalRejected");
        received.GetProperty("data").GetProperty("withdrawalId").GetGuid().ShouldBe(withdrawal);
        received.GetProperty("body").GetString()!.ShouldContain("100.000 đ");
        received.GetProperty("body").GetString()!.ShouldContain("Sai tên chủ tài khoản");
    }

    [Fact]
    public async Task OpenDispute_NotifiesTutorAndAdmins_InSameTransaction()
    {
        var student = await _s.StudentAsync();
        var admin = await _s.AdminAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();

        await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/sessions/{session.Id}/dispute",
            _s.StudentToken(student),
            new { reason = "Gia sư vào muộn 30 phút" },
            HttpStatusCode.Created
        );

        await using var scope = Factory.CreateScope();
        var opened = await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Notifications.AsNoTracking()
            .Where(n => n.Type == NotificationType.DisputeOpened)
            .Select(n => n.UserId)
            .ToListAsync(Ct);
        opened.ShouldBe([_s.Tutor.UserId, admin], ignoreOrder: true);
    }

    private Task<HubClient> NotificationClientAsync(string token) =>
        HubClient.ConnectAsync(Factory, RealtimeHubPaths.Notifications, token);

    private async Task<int> UnreadAsync(string token) =>
        (await _s.SendOkAsync(HttpMethod.Get, $"{Base}/unread-count", token))
            .GetProperty("count")
            .GetInt32();

    private async Task<int> CountAsync(Guid userId)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Notifications.CountAsync(n => n.UserId == userId, Ct);
    }

    private Task<JsonElement> SendTextAsync(Guid student, Guid conversation, string content) =>
        _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/conversations/{conversation}/messages",
            _s.StudentToken(student),
            new { type = "Text", content },
            HttpStatusCode.Created
        );
}
