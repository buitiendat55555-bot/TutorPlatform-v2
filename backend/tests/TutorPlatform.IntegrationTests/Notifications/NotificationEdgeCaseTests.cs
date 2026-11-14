using System.Net;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Notifications;

/// <summary>
/// Kịch bản bổ sung cho thông báo (GD4 Task 4): người thứ ba (gia sư khác, học viên khác) đang nối hub không nhận thông
/// báo của người khác; mọi kết nối của người nhận đều nhận; IDOR/không tồn tại ⇒ 404; hub thông báo không có phương thức
/// client gọi lên.
/// </summary>
public class NotificationEdgeCaseTests(ApiFactory factory) : DatabaseTest(factory)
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
    public async Task BookingPaid_GoesToAllConnectionsOfOwnerTutor_NotToOtherTutorOrStudents()
    {
        var student = await _s.StudentAsync("Học viên Lan");
        var bystanderStudent = await _s.StudentAsync("Người ngoài");
        var otherTutor = await _s.TutorAsync(150_000m);
        await using var tutorPhone = await ConnectAsync(_s.TutorToken());
        await using var tutorLaptop = await ConnectAsync(_s.TutorToken());
        await using var otherTutorHub = await ConnectAsync(_s.TutorToken(otherTutor));
        await using var bystanderHub = await ConnectAsync(_s.StudentToken(bystanderStudent));
        // Kết nối ChatHub của gia sư khác cũng không được nhận sự kiện thông báo.
        await using var otherTutorChat = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Chat,
            _s.TutorToken(otherTutor)
        );

        var booking = await _s.BookPaidAsync(student);

        var onPhone = await tutorPhone.WaitForAsync(RealtimeEventNames.NotificationReceived);
        var onLaptop = await tutorLaptop.WaitForAsync(RealtimeEventNames.NotificationReceived);
        onPhone.GetProperty("id").GetGuid().ShouldBe(onLaptop.GetProperty("id").GetGuid());
        onPhone.GetProperty("data").GetProperty("bookingId").GetGuid().ShouldBe(booking);
        await otherTutorHub.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);
        await otherTutorHub.ShouldNotReceiveAsync(RealtimeEventNames.UnreadCountChanged);
        await bystanderHub.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);
        await otherTutorChat.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);

        (await _s.SendOkAsync(HttpMethod.Get, Base, _s.TutorToken(otherTutor)))
            .GetProperty("totalCount")
            .GetInt32()
            .ShouldBe(0);
    }

    [Fact]
    public async Task MarkRead_UnknownId_Is404_AndOtherUsersReadAllDoesNotTouchMine()
    {
        var student = await _s.StudentAsync();
        await _s.BookPaidAsync(student);
        var tutorToken = _s.TutorToken();

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, $"{Base}/{Guid.CreateVersion7()}/read", tutorToken),
            HttpStatusCode.NotFound,
            "notification.not_found"
        );

        // Học viên "đọc hết" của mình không đụng tới thông báo của gia sư.
        await _s.SendOkAsync(HttpMethod.Post, $"{Base}/read-all", _s.StudentToken(student));
        (await _s.SendOkAsync(HttpMethod.Get, $"{Base}/unread-count", tutorToken))
            .GetProperty("count")
            .GetInt32()
            .ShouldBe(1);
    }

    [Fact]
    public async Task NotificationHub_HasNoClientCallableMethods()
    {
        var student = await _s.StudentAsync();
        await using var hub = await ConnectAsync(_s.StudentToken(student));

        await Should.ThrowAsync<HubException>(() =>
            hub.Connection.InvokeAsync("MarkRead", Guid.CreateVersion7(), Ct)
        );
        await Should.ThrowAsync<HubException>(() =>
            hub.Connection.InvokeAsync("SendMessage", Guid.CreateVersion7(), new { }, Ct)
        );
        hub.Connection.State.ShouldBe(HubConnectionState.Connected);
    }

    [Fact]
    public async Task ManyNotificationsInOneCommit_PushUnreadCountOncePerUser_WithFinalCount()
    {
        var student = await _s.StudentAsync("Học viên Lan");
        var other = await _s.StudentAsync("Người khác");
        await using var hub = await ConnectAsync(_s.StudentToken(student));
        await using var otherHub = await ConnectAsync(_s.StudentToken(other));

        await using (var scope = Factory.CreateScope())
        {
            var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var args = new NotificationArgs { ActorName = "Gia sư", SubjectName = "Toán" };
            for (var i = 0; i < 3; i++)
            {
                notifications.Notify(student, NotificationType.SessionReminder, args);
            }

            notifications.Notify(other, NotificationType.SessionReminder, args);
            await db.SaveChangesAsync(Ct);
        }

        (await hub.WaitForAsync(RealtimeEventNames.UnreadCountChanged)).GetInt32().ShouldBe(3);
        (await otherHub.WaitForAsync(RealtimeEventNames.UnreadCountChanged)).GetInt32().ShouldBe(1);
        await hub.ShouldNotReceiveAsync(RealtimeEventNames.UnreadCountChanged);
        await otherHub.ShouldNotReceiveAsync(RealtimeEventNames.UnreadCountChanged);
    }

    [Fact]
    public async Task SynchronousSaveChanges_StillDeliversPostCommitPush()
    {
        var student = await _s.StudentAsync("Học viên Lan");
        await using var hub = await ConnectAsync(_s.StudentToken(student));

        await using (var scope = Factory.CreateScope())
        {
            scope
                .ServiceProvider.GetRequiredService<INotificationService>()
                .Notify(
                    student,
                    NotificationType.SessionReminder,
                    new NotificationArgs { ActorName = "Gia sư", SubjectName = "Toán" }
                );
#pragma warning disable CA1849 // Cố ý dùng bản đồng bộ để kiểm nhánh sync của interceptor (L4).
            scope.ServiceProvider.GetRequiredService<AppDbContext>().SaveChanges();
#pragma warning restore CA1849
        }

        (await hub.WaitForAsync(RealtimeEventNames.UnreadCountChanged)).GetInt32().ShouldBe(1);
    }

    private Task<HubClient> ConnectAsync(string token) =>
        HubClient.ConnectAsync(Factory, RealtimeHubPaths.Notifications, token);
}
