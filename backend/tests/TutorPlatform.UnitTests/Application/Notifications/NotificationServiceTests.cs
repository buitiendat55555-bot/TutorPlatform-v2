using System.Globalization;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Notifications.Abstractions;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Persistence;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Notifications;

/// <summary>Nội dung tiếng Việt theo loại: giờ Việt Nam, tiền VND, lý do/hoàn tiền, cắt độ dài.</summary>
public class NotificationContentTests
{
    private static readonly TimeZoneInfo Vn = BookingSettings.CreateDefault().TimeZone;

    [Theory]
    [InlineData("en-US")]
    [InlineData("vi-VN")]
    public void BookingPaid_ShowsStudentSubjectAndVietnamTime_RegardlessOfCulture(string culture)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

            var (title, body) = NotificationContent.Build(
                NotificationType.BookingPaid,
                new NotificationArgs
                {
                    ActorName = "Học viên Lan",
                    SubjectName = "Toán",
                    StartsAt = NextMonday18.ToUniversalTime(),
                },
                Vn
            );

            title.ShouldBe("Lịch đặt mới chờ xác nhận");
            body.ShouldBe(
                "Học viên Lan đã đặt và thanh toán lịch học Toán bắt đầu lúc 18:00 09/11/2026. Hãy xác nhận hoặc từ chối."
            );
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Rejected_AppendsRefundInVnd_AndReason()
    {
        var (_, body) = NotificationContent.Build(
            NotificationType.BookingRejected,
            new NotificationArgs
            {
                ActorName = "Gia sư Minh",
                SubjectName = "Toán",
                StartsAt = NextMonday18,
                RefundAmount = 1_350_000m,
                Reason = "  Bận đột xuất ",
            },
            Vn
        );

        body.ShouldBe(
            "Gia sư Minh đã từ chối lịch học Toán bắt đầu lúc 18:00 09/11/2026. Đã hoàn 1.350.000 đ về ví của bạn. Lý do: Bận đột xuất"
        );
    }

    [Fact]
    public void Payout_And_Withdrawal_FormatMoney()
    {
        NotificationContent
            .Build(
                NotificationType.PayoutReleased,
                new NotificationArgs
                {
                    Amount = 270_000m,
                    SubjectName = "Toán",
                    StartsAt = NextMonday18,
                },
                Vn
            )
            .Body.ShouldBe("Bạn đã nhận 270.000 đ vào ví cho buổi học Toán lúc 18:00 09/11/2026.");
        NotificationContent
            .Build(
                NotificationType.WithdrawalRejected,
                new NotificationArgs { Amount = 50_000m, Reason = "Sai tên" },
                Vn
            )
            .Body.ShouldBe(
                "Yêu cầu rút 50.000 đ đã bị từ chối, số tiền đã được trả lại ví của bạn. Lý do: Sai tên"
            );
    }

    [Fact]
    public void DisputeResolved_DependsOnResolution()
    {
        var args = new NotificationArgs
        {
            SubjectName = "Toán",
            StartsAt = NextMonday18,
            Amount = 300_000m,
        };

        NotificationContent
            .Build(
                NotificationType.DisputeResolved,
                args with
                {
                    Resolution = DisputeResolution.Refund,
                },
                Vn
            )
            .Body.ShouldContain("hoàn 300.000 đ về ví học viên");
        NotificationContent
            .Build(
                NotificationType.DisputeResolved,
                args with
                {
                    Resolution = DisputeResolution.Release,
                },
                Vn
            )
            .Body.ShouldContain("giải ngân cho gia sư");
    }

    [Fact]
    public void EveryType_BuildsNonEmptyTitleAndBody_WithFallbacks()
    {
        foreach (var type in Enum.GetValues<NotificationType>())
        {
            var (title, body) = NotificationContent.Build(type, new NotificationArgs(), Vn);
            title.ShouldNotBeNullOrWhiteSpace(type.ToString());
            body.ShouldNotBeNullOrWhiteSpace(type.ToString());
            title.Length.ShouldBeLessThanOrEqualTo(Notification.TitleMaxLength);
        }
    }

    [Fact]
    public void LongReason_IsTruncatedToColumnLimit()
    {
        var (_, body) = NotificationContent.Build(
            NotificationType.TutorProfileRejected,
            new NotificationArgs { Reason = new string('x', 3000) },
            Vn
        );

        body.Length.ShouldBe(Notification.BodyMaxLength);
        body.ShouldEndWith("…");
    }

    [Fact]
    public void NewMessage_PreviewAndMergedCount()
    {
        NotificationContent.Preview(MessageType.Image, null, null).ShouldBe("[Hình ảnh]");
        NotificationContent.Preview(MessageType.File, null, "de.pdf").ShouldBe("[Tệp] de.pdf");
        NotificationContent
            .Preview(MessageType.Text, new string('a', 500), null)
            .Length.ShouldBe(NotificationContent.PreviewMaxLength);

        var (title, body) = NotificationContent.Build(
            NotificationType.NewMessage,
            new NotificationArgs
            {
                ActorName = "Học viên Lan",
                Preview = "Thầy ơi",
                Count = 3,
            },
            Vn
        );
        title.ShouldBe("Tin nhắn mới từ Học viên Lan");
        body.ShouldBe("3 tin nhắn mới. Mới nhất: Thầy ơi");
    }
}

/// <summary><see cref="NotificationService"/>: thêm vào DbContext (không tự lưu), xếp hàng realtime/push, gộp tin nhắn.</summary>
public class NotificationServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly List<Notification> _notifications = [];
    private readonly IAppDbContext _db = Substitute.For<IAppDbContext>();
    private readonly IRealtimePublisher _realtime = Substitute.For<IRealtimePublisher>();
    private readonly INotificationDelivery _delivery = Substitute.For<INotificationDelivery>();
    private readonly INotificationRepository _repository =
        Substitute.For<INotificationRepository>();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly NotificationService _service;
    private readonly Guid _user = Guid.CreateVersion7();

    public NotificationServiceTests()
    {
        _db.Notifications.Returns(_ => _notifications.AsQueryable());
        _db.When(d => d.Add(Arg.Any<Notification>()))
            .Do(ci => _notifications.Add(ci.Arg<Notification>()));
        _service = new NotificationService(
            _db,
            new EfQueryExecutor(),
            _realtime,
            _delivery,
            BookingSettings.CreateDefault(),
            _time,
            _repository
        );
        // Mô phỏng UPDATE có điều kiện: chỉ thành công khi thông báo trong bộ nhớ chưa đọc.
        _repository
            .TryRefreshUnreadAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>())
            .Returns(ci => !ci.Arg<Notification>().IsRead);
    }

    [Fact]
    public async Task Notify_AddsEntityWithoutSaving_QueuesRealtimeUnreadCountAndPush()
    {
        var bookingId = Guid.CreateVersion7();

        var dto = _service.Notify(
            _user,
            NotificationType.BookingConfirmed,
            new NotificationArgs { ActorName = "Gia sư Minh", BookingId = bookingId }
        );

        var entity = _notifications.ShouldHaveSingleItem();
        entity.Id.ShouldBe(dto.Id);
        entity.UserId.ShouldBe(_user);
        entity.Data.ShouldBe($"{{\"bookingId\":\"{bookingId}\"}}");
        entity.CreatedAt.ShouldBe(Now.ToUniversalTime());
        dto.Data.BookingId.ShouldBe(bookingId);
        dto.Data.ConversationId.ShouldBeNull();
        dto.IsRead.ShouldBeFalse();
        await _db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        _realtime.Received(1).ToUser(_user, RealtimeEvents.NotificationReceived, dto);
        _delivery.Received(1).UnreadCountChanged(_user);
        _delivery.Received(1).Push(_user, dto);
    }

    [Fact]
    public async Task NewMessage_MergesIntoUnreadNotificationOfSameConversation_Only()
    {
        var conversation = Guid.CreateVersion7();
        var first = await _service.NotifyNewMessageAsync(_user, Notice(conversation, "Một"), Ct);
        _time.Advance(TimeSpan.FromMinutes(1));

        var second = await _service.NotifyNewMessageAsync(_user, Notice(conversation, "Hai"), Ct);

        second.Id.ShouldBe(first.Id);
        _notifications.ShouldHaveSingleItem();
        second.Data.Count.ShouldBe(2);
        second.Body.ShouldBe("2 tin nhắn mới. Mới nhất: Hai");
        second.CreatedAt.ShouldBe(_time.GetUtcNow());
        _realtime.Received(2).ToUser(_user, RealtimeEvents.NotificationReceived, Arg.Any<object>());

        // Hội thoại khác ⇒ bản ghi mới; đã đọc ⇒ không gộp nữa.
        await _service.NotifyNewMessageAsync(_user, Notice(Guid.CreateVersion7(), "Khác"), Ct);
        _notifications.Count.ShouldBe(2);
        _notifications[0].MarkRead(_time.GetUtcNow());
        var third = await _service.NotifyNewMessageAsync(_user, Notice(conversation, "Ba"), Ct);
        third.Id.ShouldNotBe(first.Id);
        third.Data.Count.ShouldBe(1);
        third.Body.ShouldBe("Ba");
    }

    [Fact]
    public async Task NewMessage_Merge_BumpsUpdatedAt_KeepsId_CreatedAtMovesToo()
    {
        var conversation = Guid.CreateVersion7();
        var first = await _service.NotifyNewMessageAsync(_user, Notice(conversation, "Một"), Ct);
        first.UpdatedAt.ShouldBe(first.CreatedAt);
        _time.Advance(TimeSpan.FromMinutes(1));

        var second = await _service.NotifyNewMessageAsync(_user, Notice(conversation, "Hai"), Ct);

        second.Id.ShouldBe(first.Id);
        second.UpdatedAt.ShouldBe(_time.GetUtcNow());
        second.UpdatedAt.ShouldBeGreaterThan(first.UpdatedAt);
        await _repository
            .Received(1)
            .TryRefreshUnreadAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NewMessage_ReadConcurrentlyDuringMerge_CreatesNewNotification()
    {
        var conversation = Guid.CreateVersion7();
        var first = await _service.NotifyNewMessageAsync(_user, Notice(conversation, "Một"), Ct);
        // UPDATE có điều kiện không khớp dòng nào vì người dùng vừa đọc thông báo ở request khác.
        _repository
            .TryRefreshUnreadAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _time.Advance(TimeSpan.FromMinutes(1));

        var second = await _service.NotifyNewMessageAsync(_user, Notice(conversation, "Hai"), Ct);

        second.Id.ShouldNotBe(first.Id);
        second.Data.Count.ShouldBe(1);
        second.Body.ShouldBe("Hai");
        _notifications.Count.ShouldBe(2);
    }

    private static NewMessageNotice Notice(Guid conversation, string content) =>
        new(conversation, Guid.CreateVersion7(), "Học viên Lan", MessageType.Text, content, null);
}

public class NotificationRefreshTests
{
    [Fact]
    public void Refresh_UpdatesContent_MovesToTop_NeverBackwards_AndRejectsReadNotification()
    {
        var notification = Notification.Create(
            Guid.CreateVersion7(),
            NotificationType.NewMessage,
            "T",
            "B",
            null,
            Now
        );

        notification.UpdatedAt.ShouldBe(Now.ToUniversalTime());
        notification.Refresh("T2", "B2", "{\"count\":2}", Now.AddMinutes(5));
        notification.UpdatedAt.ShouldBe(Now.AddMinutes(5).ToUniversalTime());
        notification.Title.ShouldBe("T2");
        notification.Body.ShouldBe("B2");
        notification.Data.ShouldBe("{\"count\":2}");
        notification.CreatedAt.ShouldBe(Now.AddMinutes(5).ToUniversalTime());

        notification.Refresh("T3", "B3", null, Now);
        notification.CreatedAt.ShouldBe(Now.AddMinutes(5).ToUniversalTime());
        Should.Throw<DomainException>(() => notification.Refresh(" ", "B", null, Now));

        notification.MarkRead(Now.AddMinutes(6));
        Should
            .Throw<DomainException>(() => notification.Refresh("T", "B", null, Now.AddMinutes(7)))
            .Code.ShouldBe("notification.already_read");
    }
}
