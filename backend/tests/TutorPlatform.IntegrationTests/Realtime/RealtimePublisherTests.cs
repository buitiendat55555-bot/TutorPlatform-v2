using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Realtime;

/// <summary>
/// "Lưu trước, phát sau" (R2): <see cref="IRealtimePublisher"/> chỉ đẩy sự kiện sau khi giao dịch commit / SaveChanges
/// thành công; rollback, kết quả lỗi, exception, lưu lỗi ⇒ không đẩy. Client là HubConnection thật.
/// </summary>
public class RealtimePublisherTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Event = RealtimeEventNames.NotificationReceived;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CommittedTransaction_PushesToRecipientOnly_AfterCommit()
    {
        var recipient = await Factory.CreateUserAsync("nhan@example.com", "Tutor");
        var bystander = Guid.CreateVersion7();
        await using var recipientClient = await ConnectAsync(recipient);
        await using var bystanderClient = await ConnectAsync(bystander);

        Guid notificationId;
        await using (var scope = Factory.CreateScope())
        {
            var (db, uow, publisher) = Services(scope);
            var result = await uow.ExecuteInTransactionAsync(
                async ct =>
                {
                    var notification = NewNotification(recipient);
                    db.Add(notification);
                    publisher.ToUser(
                        recipient,
                        RealtimeEvents.NotificationReceived,
                        new { id = notification.Id, title = notification.Title }
                    );
                    await db.SaveChangesAsync(ct);

                    // Đã lưu trong giao dịch nhưng chưa commit ⇒ chưa được đẩy.
                    await recipientClient.ShouldNotReceiveAsync(Event);
                    return Result<Guid>.Success(notification.Id);
                },
                Ct
            );
            notificationId = result.Value;
        }

        var payload = await recipientClient.WaitForAsync(Event);
        payload.GetProperty("id").GetGuid().ShouldBe(notificationId);
        payload.GetProperty("title").GetString().ShouldBe("Lịch đặt mới");
        await bystanderClient.ShouldNotReceiveAsync(Event);
    }

    [Fact]
    public async Task FailedResult_RollsBack_AndDiscardsEvents()
    {
        var recipient = await Factory.CreateUserAsync("nhan@example.com", "Tutor");
        await using var client = await ConnectAsync(recipient);

        await using (var scope = Factory.CreateScope())
        {
            var (db, uow, publisher) = Services(scope);
            var result = await uow.ExecuteInTransactionAsync(
                async ct =>
                {
                    db.Add(NewNotification(recipient));
                    publisher.ToUser(recipient, RealtimeEvents.NotificationReceived, new { n = 1 });
                    await db.SaveChangesAsync(ct);
                    return Result.Failure(Error.Conflict("test.rollback", "Lỗi giả lập"));
                },
                Ct
            );
            result.IsSuccess.ShouldBeFalse();

            // Lần lưu sau trên cùng scope không được "kéo theo" sự kiện của giao dịch đã rollback.
            await db.SaveChangesAsync(Ct);
        }

        await client.ShouldNotReceiveAsync(Event);
        await AssertNotificationCountAsync(0);
    }

    [Fact]
    public async Task ExceptionInTransaction_DiscardsEvents()
    {
        var recipient = await Factory.CreateUserAsync("nhan@example.com", "Tutor");
        await using var client = await ConnectAsync(recipient);

        await using (var scope = Factory.CreateScope())
        {
            var (db, uow, publisher) = Services(scope);
            await Should.ThrowAsync<InvalidOperationException>(() =>
                uow.ExecuteInTransactionAsync<Result>(
                    async ct =>
                    {
                        db.Add(NewNotification(recipient));
                        publisher.ToUser(
                            recipient,
                            RealtimeEvents.NotificationReceived,
                            new { n = 1 }
                        );
                        await db.SaveChangesAsync(ct);
                        throw new InvalidOperationException("Lỗi giả lập");
                    },
                    Ct
                )
            );

            await db.SaveChangesAsync(Ct);
        }

        await client.ShouldNotReceiveAsync(Event);
        await AssertNotificationCountAsync(0);
    }

    [Fact]
    public async Task NestedTransaction_InnerSuccess_OuterFailure_DiscardsEvents()
    {
        var recipient = await Factory.CreateUserAsync("nhan@example.com", "Tutor");
        await using var client = await ConnectAsync(recipient);

        await using (var scope = Factory.CreateScope())
        {
            var (db, uow, publisher) = Services(scope);
            await uow.ExecuteInTransactionAsync(
                async ct =>
                {
                    var inner = await uow.ExecuteInTransactionAsync(
                        async innerCt =>
                        {
                            db.Add(NewNotification(recipient));
                            publisher.ToUser(
                                recipient,
                                RealtimeEvents.NotificationReceived,
                                new { n = 1 }
                            );
                            await db.SaveChangesAsync(innerCt);
                            return Result.Success();
                        },
                        ct
                    );
                    inner.IsSuccess.ShouldBeTrue();
                    return Result.Failure(Error.Conflict("test.rollback", "Lỗi giả lập"));
                },
                Ct
            );
        }

        await client.ShouldNotReceiveAsync(Event);
        await AssertNotificationCountAsync(0);
    }

    [Fact]
    public async Task SaveChangesOutsideTransaction_PushesOnlyAfterSave()
    {
        var recipient = await Factory.CreateUserAsync("nhan@example.com", "Tutor");
        await using var client = await ConnectAsync(recipient);

        await using var scope = Factory.CreateScope();
        var (db, _, publisher) = Services(scope);
        var notification = NewNotification(recipient);
        db.Add(notification);
        publisher.ToUser(
            recipient,
            RealtimeEvents.NotificationReceived,
            new { id = notification.Id }
        );

        await client.ShouldNotReceiveAsync(Event);

        await db.SaveChangesAsync(Ct);
        (await client.WaitForAsync(Event)).GetProperty("id").GetGuid().ShouldBe(notification.Id);
    }

    [Fact]
    public async Task SaveChangesFailureOutsideTransaction_DiscardsEvents()
    {
        var student = await Factory.CreateUserAsync("hocvien@example.com", "Student");
        var tutor = await Factory.CreateUserAsync("giasu@example.com", "Tutor");
        await using var client = await ConnectAsync(student);
        await using (var seed = Factory.CreateScope())
        {
            var (seedDb, _, _) = Services(seed);
            seedDb.Add(Conversation.Start(student, tutor, Factory.Time.GetUtcNow()));
            await seedDb.SaveChangesAsync(Ct);
        }

        await using (var scope = Factory.CreateScope())
        {
            var (db, _, publisher) = Services(scope);
            db.Add(Conversation.Start(student, tutor, Factory.Time.GetUtcNow()));
            publisher.ToUser(student, RealtimeEvents.NotificationReceived, new { n = 1 });
            await Should.ThrowAsync<UniqueConstraintViolationException>(() =>
                db.SaveChangesAsync(Ct)
            );
        }

        await client.ShouldNotReceiveAsync(Event);
    }

    [Fact]
    public async Task AllConnectionsOfSameUser_Receive()
    {
        var recipient = await Factory.CreateUserAsync("nhan@example.com", "Tutor");
        var token = HubClient.TokenFor(Factory, recipient, "Tutor");
        await using var web = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Notifications,
            token
        );
        await using var mobile = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Notifications,
            token
        );
        // Kết nối của cùng người dùng ở hub khác không nhận sự kiện của hub thông báo.
        await using var chat = await HubClient.ConnectAsync(Factory, RealtimeHubPaths.Chat, token);

        await PublishCommittedAsync(
            recipient,
            p => p.ToUser(recipient, RealtimeEvents.NotificationReceived, new { n = 42 })
        );

        (await web.WaitForAsync(Event)).GetProperty("n").GetInt32().ShouldBe(42);
        (await mobile.WaitForAsync(Event)).GetProperty("n").GetInt32().ShouldBe(42);
        await chat.ShouldNotReceiveAsync(Event);
    }

    [Fact]
    public async Task ToGroup_PushesToGroupMembers_AfterCommit()
    {
        var recipient = await Factory.CreateUserAsync("nhan@example.com", "Tutor");
        var member = Guid.CreateVersion7();
        var outsider = Guid.CreateVersion7();
        await using var memberClient = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Chat,
            HubClient.TokenFor(Factory, member)
        );
        await using var outsiderClient = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Chat,
            HubClient.TokenFor(Factory, outsider)
        );
        var conversationId = Guid.CreateVersion7();
        var group = RealtimeGroups.Conversation(conversationId);
        // Join group bằng IHubContext (task chat sẽ join sau khi handler kiểm quyền).
        await Factory
            .Services.GetRequiredService<IHubContext<ChatHub>>()
            .Groups.AddToGroupAsync(memberClient.Connection.ConnectionId!, group, Ct);

        await PublishCommittedAsync(
            recipient,
            p => p.ToGroup(group, RealtimeEvents.MessageReceived, new { conversationId })
        );

        (await memberClient.WaitForAsync(RealtimeEventNames.MessageReceived))
            .GetProperty("conversationId")
            .GetGuid()
            .ShouldBe(conversationId);
        await outsiderClient.ShouldNotReceiveAsync(RealtimeEventNames.MessageReceived);
    }

    private async Task PublishCommittedAsync(Guid recipient, Action<IRealtimePublisher> publish)
    {
        await using var scope = Factory.CreateScope();
        var (db, uow, publisher) = Services(scope);
        var result = await uow.ExecuteInTransactionAsync(
            async ct =>
            {
                db.Add(NewNotification(recipient));
                publish(publisher);
                await db.SaveChangesAsync(ct);
                return Result.Success();
            },
            Ct
        );
        result.IsSuccess.ShouldBeTrue();
    }

    private Task<HubClient> ConnectAsync(Guid userId) =>
        HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Notifications,
            HubClient.TokenFor(Factory, userId, "Tutor")
        );

    private static (IAppDbContext Db, IUnitOfWork Uow, IRealtimePublisher Publisher) Services(
        AsyncServiceScope scope
    ) =>
        (
            scope.ServiceProvider.GetRequiredService<IAppDbContext>(),
            scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
            scope.ServiceProvider.GetRequiredService<IRealtimePublisher>()
        );

    private Notification NewNotification(Guid userId) =>
        Notification.Create(
            userId,
            NotificationType.BookingPaid,
            "Lịch đặt mới",
            "Học viên đã thanh toán.",
            null,
            Factory.Time.GetUtcNow()
        );

    private async Task AssertNotificationCountAsync(int expected)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var executor = scope.ServiceProvider.GetRequiredService<IQueryExecutor>();
        (await executor.CountAsync(db.Notifications, Ct)).ShouldBe(expected);
    }
}
