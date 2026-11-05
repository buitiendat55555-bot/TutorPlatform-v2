using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Classroom;

/// <summary>
/// Giới hạn phòng học (review GD4): lưu/xoá bảng 1 lần mỗi 10 giây mỗi người (không nhân theo kết nối), lưu khi bảng chưa
/// đổi không ghi CSDL, toạ độ làm tròn 4 chữ số, tối đa 3 kết nối mỗi người trong phòng, tối đa 5 kết nối mỗi người mỗi
/// hub, booking bị huỷ giữa giờ ⇒ thao tác bị chặn sau chu kỳ kiểm lại.
/// </summary>
public class ClassroomLimitsTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    private async Task<(Guid Session, Guid Booking, Guid Student)> LessonAsync()
    {
        var student = await _s.StudentAsync("Học viên Lan");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        var now = Factory.Time.GetUtcNow();
        if (session.StartsAt > now)
        {
            Factory.Time.Advance(session.StartsAt - now);
        }

        return (session.Id, booking, student);
    }

    private Task<HubClient> HubAsync(string token, string path = ClassroomHub.Path) =>
        HubClient.ConnectAsync(Factory, path, token);

    private static Task<JsonElement> JoinAsync(HubClient hub, Guid session) =>
        hub.Connection.InvokeAsync<JsonElement>("JoinSession", session, Ct);

    private static object Stroke(string id, double x = 0.5) =>
        new
        {
            id,
            tool = "pen",
            color = "#FF0000",
            width = 3,
            points = new[] { new[] { x, 0.1 }, new[] { x, 0.9 } },
        };

    private static async Task ShouldFailAsync(Func<Task> call, string code) =>
        (await Should.ThrowAsync<HubException>(call)).Message.ShouldContain(code);

    private async Task<int> SnapshotCountAsync(Guid session)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .WhiteboardSnapshots.CountAsync(s => s.BookingSessionId == session, Ct);
    }

    [Fact]
    public async Task SaveAndClear_OncePer10SecondsPerUser_UnchangedSaveDoesNotWrite()
    {
        var (id, _, student) = await LessonAsync();
        await using var phone = await HubAsync(_s.StudentToken(student));
        await using var laptop = await HubAsync(_s.StudentToken(student));
        await JoinAsync(phone, id);
        await JoinAsync(laptop, id);
        await phone.Connection.InvokeAsync("DrawStroke", id, Stroke("a", 0.123456789), Ct);

        var first = await phone.Connection.InvokeAsync<JsonElement>("SaveSnapshot", id, Ct);
        // Thiết bị khác của cùng người cũng bị chặn (hạn mức theo người + phòng, không theo kết nối).
        await ShouldFailAsync(
            () => laptop.Connection.InvokeAsync<JsonElement>("SaveSnapshot", id, Ct),
            "classroom.rate_limited"
        );
        await ShouldFailAsync(
            () => laptop.Connection.InvokeAsync("ClearBoard", id, Ct),
            "classroom.rate_limited"
        );

        Factory.Time.Advance(TimeSpan.FromSeconds(10));
        var again = await laptop.Connection.InvokeAsync<JsonElement>("SaveSnapshot", id, Ct);
        again.GetProperty("id").GetGuid().ShouldBe(first.GetProperty("id").GetGuid());
        (await SnapshotCountAsync(id)).ShouldBe(1);

        // Toạ độ được làm tròn 4 chữ số trong ảnh chụp.
        await using var scope = Factory.CreateScope();
        var data = await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .WhiteboardSnapshots.Where(s => s.BookingSessionId == id)
            .Select(s => s.Data)
            .SingleAsync(Ct);
        data.ShouldContain("0.1235");
        data.ShouldNotContain("0.123456789");
    }

    [Fact]
    public async Task FourthConnectionOfSameUserInRoom_IsRejected()
    {
        var (id, _, student) = await LessonAsync();
        var hubs = new List<HubClient>();
        try
        {
            for (var i = 0; i < 4; i++)
            {
                hubs.Add(await HubAsync(_s.StudentToken(student)));
            }

            for (var i = 0; i < 3; i++)
            {
                await JoinAsync(hubs[i], id);
            }

            await ShouldFailAsync(() => JoinAsync(hubs[3], id), "classroom.too_many_connections");

            // Rời một kết nối ⇒ kết nối thứ tư vào được.
            await hubs[0].Connection.InvokeAsync("LeaveSession", id, Ct);
            (await JoinAsync(hubs[3], id)).GetProperty("sessionId").GetGuid().ShouldBe(id);
        }
        finally
        {
            foreach (var hub in hubs)
            {
                await hub.DisposeAsync();
            }
        }
    }

    [Fact]
    public async Task SixthConnectionOfSameUserOnHub_IsAborted_OthersStayOpen()
    {
        var user = await _s.StudentAsync();
        var token = _s.StudentToken(user);
        var presence = Factory.Services.GetRequiredService<IPresenceTracker>();
        var hubs = new List<HubClient>();
        try
        {
            for (var i = 0; i < 5; i++)
            {
                hubs.Add(await HubAsync(token, NotificationHub.Path));
            }

            await HubClient.EventuallyAsync(
                () => presence.ConnectionCount(RealtimeHub.Notifications, user) == 5,
                "5 kết nối đầu phải được ghi nhận"
            );

            var closed = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            HubClient? sixth = null;
            try
            {
                sixth = await HubAsync(token, NotificationHub.Path);
                sixth.Connection.Closed += _ =>
                {
                    closed.TrySetResult();
                    return Task.CompletedTask;
                };
                if (sixth.Connection.State == HubConnectionState.Disconnected)
                {
                    closed.TrySetResult();
                }
            }
#pragma warning disable CA1031 // Kết nối có thể bị huỷ ngay ở StartAsync — cũng là bị từ chối.
            catch (Exception)
#pragma warning restore CA1031
            {
                closed.TrySetResult();
            }

            await closed.Task.WaitAsync(HubClient.DefaultTimeout, Ct);
            presence.ConnectionCount(RealtimeHub.Notifications, user).ShouldBe(5);
            hubs.ShouldAllBe(h => h.Connection.State == HubConnectionState.Connected);
            // Hub khác có trần riêng.
            await using var chat = await HubAsync(token, ChatHub.Path);
            chat.Connection.State.ShouldBe(HubConnectionState.Connected);
            if (sixth is not null)
            {
                await sixth.DisposeAsync();
            }
        }
        finally
        {
            foreach (var hub in hubs)
            {
                await hub.DisposeAsync();
            }
        }
    }

    [Fact]
    public async Task BookingCancelledMidSession_ActionsBlockedAfterRecheck()
    {
        var (id, booking, student) = await LessonAsync();
        await using var hub = await HubAsync(_s.StudentToken(student));
        await JoinAsync(hub, id);
        await hub.Connection.InvokeAsync("DrawStroke", id, Stroke("ok"), Ct);

        await using (var scope = Factory.CreateScope())
        {
            // Mô phỏng huỷ/hoàn tiền giữa giờ (vd. admin xử lý khiếu nại).
            await scope
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .Bookings.Where(b => b.Id == booking)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, BookingStatus.Cancelled), Ct);
        }

        // Trong chu kỳ kiểm lại (30 giây) vẫn dùng kết quả cũ; quá chu kỳ ⇒ bị chặn.
        Factory.Time.Advance(TimeSpan.FromSeconds(31));
        await ShouldFailAsync(
            () => hub.Connection.InvokeAsync("DrawStroke", id, Stroke("late"), Ct),
            "classroom.session_unavailable"
        );
        await ShouldFailAsync(
            () => hub.Connection.InvokeAsync("SendSignal", id, new { type = "hangup" }, Ct),
            "classroom.session_unavailable"
        );
        (await SnapshotCountAsync(id)).ShouldBe(0);
    }

    [Fact]
    public async Task Sweep_SavesExpiredRoom_WhenNobodyJoins()
    {
        var (id, _, student) = await LessonAsync();
        await using var hub = await HubAsync(_s.StudentToken(student));
        await JoinAsync(hub, id);
        await hub.Connection.InvokeAsync("DrawStroke", id, Stroke("a"), Ct);

        Factory.Time.Advance(TimeSpan.FromHours(4));
        await using var scope = Factory.CreateScope();
        var swept = await scope
            .ServiceProvider.GetRequiredService<Mediator.ISender>()
            .Send(new TutorPlatform.Application.Classroom.SweepExpiredClassroomsCommand(), Ct);

        swept.ShouldBeGreaterThanOrEqualTo(1);
        var snapshot = await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .WhiteboardSnapshots.SingleAsync(s => s.BookingSessionId == id, Ct);
        snapshot.Reason.ShouldBe(WhiteboardSnapshotReason.RoomClosed);
    }
}
