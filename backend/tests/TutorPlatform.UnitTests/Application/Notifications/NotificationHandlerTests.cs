using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using TutorPlatform.Application.Bookings.Actions;
using TutorPlatform.Application.Bookings.AutoComplete;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Jobs;
using TutorPlatform.Application.Disputes;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Notifications.Abstractions;
using TutorPlatform.Application.Payments.PayWithWallet;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.UnitTests.Application.Auth;
using TutorPlatform.UnitTests.Application.Bookings;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Notifications;

/// <summary>
/// Handler nghiệp vụ gắn thông báo đúng loại, đúng người nhận (R5), tên hiển thị là bên còn lại; thao tác lỗi ⇒ không có
/// thông báo.
/// </summary>
public class NotificationHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly BookingTestContext _ctx = new();
    private readonly TutorProfile _tutor;
    private readonly Guid _studentId;

    public NotificationHandlerTests()
    {
        _tutor = _ctx.AddTutor("Gia sư Minh");
        _studentId = _ctx.NewUser("Học viên Lan");
    }

    private RecordingNotificationService Sent => _ctx.Notifications;

    private void AsTutor() => _ctx.SignInAs(_tutor.UserId, BookingTestContext.TutorRole);

    private void AsStudent() => _ctx.SignInAs(_studentId, BookingTestContext.StudentRole);

    [Fact]
    public async Task PayWithWallet_NotifiesTutor_BookingPaid_WithStudentName()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId, paid: false);
        AsStudent();

        var result = await new PayWithWalletCommandHandler(
            _ctx.BookingRepository,
            _ctx.Ledger,
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.CurrentUser,
            _ctx.Time,
            _ctx.Settings,
            _ctx.Payouts,
            _ctx.Notifier()
        ).Handle(new PayWithWalletCommand(booking.Id), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        var sent = Sent.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_tutor.UserId);
        sent.Type.ShouldBe(NotificationType.BookingPaid);
        sent.Args.ActorName.ShouldBe("Học viên Lan");
        sent.Args.SubjectName.ShouldBe("Toán");
        sent.Args.BookingId.ShouldBe(booking.Id);
        sent.Args.StartsAt.ShouldBe(NextMonday18);
    }

    [Fact]
    public async Task Confirm_NotifiesStudent_WithTutorName()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        AsTutor();

        (
            await new ConfirmBookingCommandHandler(_ctx.ActionContext()).Handle(
                new ConfirmBookingCommand(booking.Id),
                Ct
            )
        ).IsSuccess.ShouldBeTrue();

        var sent = Sent.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_studentId);
        sent.Type.ShouldBe(NotificationType.BookingConfirmed);
        sent.Args.ActorName.ShouldBe("Gia sư Minh");
    }

    [Fact]
    public async Task Confirm_ByOtherTutor_NotFound_NoNotification()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        var other = _ctx.AddTutor("Gia sư khác");
        _ctx.SignInAs(other.UserId, BookingTestContext.TutorRole);

        (
            await new ConfirmBookingCommandHandler(_ctx.ActionContext()).Handle(
                new ConfirmBookingCommand(booking.Id),
                Ct
            )
        ).IsFailure.ShouldBeTrue();

        Sent.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task Reject_NotifiesStudent_WithReasonAndRefund()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        AsTutor();

        (
            await new RejectBookingCommandHandler(_ctx.ActionContext()).Handle(
                new RejectBookingCommand(booking.Id, "Bận đột xuất"),
                Ct
            )
        ).IsSuccess.ShouldBeTrue();

        var sent = Sent.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_studentId);
        sent.Type.ShouldBe(NotificationType.BookingRejected);
        sent.Args.Reason.ShouldBe("Bận đột xuất");
        sent.Args.RefundAmount.ShouldBe(booking.TotalAmount);
    }

    [Fact]
    public async Task CancelByStudent_PaidBooking_NotifiesTutor()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        AsStudent();

        (
            await new CancelBookingCommandHandler(_ctx.ActionContext()).Handle(
                new CancelBookingCommand(booking.Id, "Đổi kế hoạch"),
                Ct
            )
        ).IsSuccess.ShouldBeTrue();

        var sent = Sent.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_tutor.UserId);
        sent.Type.ShouldBe(NotificationType.BookingCancelled);
        sent.Args.ActorName.ShouldBe("Học viên Lan");
        sent.Args.RefundAmount.ShouldBeNull();
    }

    [Fact]
    public async Task CancelByStudent_UnpaidBooking_NotifiesNobody()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId, paid: false);
        AsStudent();

        (
            await new CancelBookingCommandHandler(_ctx.ActionContext()).Handle(
                new CancelBookingCommand(booking.Id, null),
                Ct
            )
        ).IsSuccess.ShouldBeTrue();

        Sent.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task CancelByTutor_NotifiesStudent_WithRefund()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        booking.Confirm(_ctx.Time.GetUtcNow(), _ctx.Settings.Policy);
        AsTutor();

        (
            await new CancelBookingCommandHandler(_ctx.ActionContext()).Handle(
                new CancelBookingCommand(booking.Id, "Ốm"),
                Ct
            )
        ).IsSuccess.ShouldBeTrue();

        var sent = Sent.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_studentId);
        sent.Type.ShouldBe(NotificationType.BookingCancelled);
        sent.Args.ActorName.ShouldBe("Gia sư Minh");
        sent.Args.RefundAmount.ShouldBe(booking.TotalAmount);
    }

    [Fact]
    public async Task AutoComplete_NotifiesBoth()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        booking.Confirm(_ctx.Time.GetUtcNow(), _ctx.Settings.Policy);
        var session = booking.Sessions.Single();
        _ctx.Time.SetUtcNow(session.EndsAt.AddHours(49));

        var completed = await new AutoCompleteSessionsCommandHandler(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.Time,
            _ctx.Settings,
            new JobFailureTracker(_ctx.Time),
            _ctx.Notifier(),
            _ctx.Gamification,
            NullLogger<AutoCompleteSessionsCommandHandler>.Instance
        ).Handle(new AutoCompleteSessionsCommand(), Ct);

        completed.ShouldBe(1);
        var sent = Sent.OfType(NotificationType.SessionAutoCompleted);
        sent.Select(s => s.UserId).ShouldBe([_studentId, _tutor.UserId], ignoreOrder: true);
        sent.ShouldAllBe(s => s.Args.SessionId == session.Id);
    }

    [Fact]
    public async Task ReleasePayout_NotifiesTutor_WithAmountAfterFee()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        var session = _ctx.CompleteFirstSession(booking);
        _ctx.Time.SetUtcNow(session.ReleaseAfter!.Value);

        var released = await new ReleaseDuePayoutsCommandHandler(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.Escrow(),
            _ctx.Payouts,
            _ctx.Time,
            new JobFailureTracker(_ctx.Time),
            _ctx.Notifier(),
            NullLogger<ReleaseDuePayoutsCommandHandler>.Instance
        ).Handle(new ReleaseDuePayoutsCommand(), Ct);

        released.ShouldBe(1);
        var sent = Sent.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_tutor.UserId);
        sent.Type.ShouldBe(NotificationType.PayoutReleased);
        var tutorLine = _ctx
            .Posted.Single(j => j.Type == JournalType.Release)
            .AmountOf(LedgerAccountKey.Available(_tutor.UserId));
        sent.Args.Amount.ShouldBe(tutorLine);
        sent.Args.SessionId.ShouldBe(session.Id);
    }

    [Fact]
    public async Task OpenDispute_NotifiesTutorAndEveryActiveAdmin_ResolveNotifiesBoth()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        var session = _ctx.CompleteFirstSession(booking);
        var admins = new[] { _ctx.NewUser("Admin 1"), _ctx.NewUser("Admin 2") };
        _ctx.Users.GetActiveIdsInRoleAsync(Roles.Admin, Arg.Any<CancellationToken>())
            .Returns(admins);
        AsStudent();

        var opened = await new OpenDisputeCommandHandler(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.CurrentUser,
            _ctx.Time,
            _ctx.Notifier()
        ).Handle(new OpenDisputeCommand(booking.Id, session.Id, "Gia sư đến muộn"), Ct);

        opened.IsSuccess.ShouldBeTrue(opened.Error?.Code);
        var dispute = _ctx.Disputes.Single();
        var openedSent = Sent.OfType(NotificationType.DisputeOpened);
        openedSent.Select(s => s.UserId).ShouldBe([_tutor.UserId, .. admins], ignoreOrder: true);
        openedSent.ShouldAllBe(s =>
            s.Args.DisputeId == dispute.Id && s.Args.ActorName == "Học viên Lan"
        );

        _ctx.SignInAs(admins[0], BookingTestContext.AdminRole);
        var resolved = await new ResolveDisputeCommandHandler(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.Escrow(),
            _ctx.CurrentUser,
            _ctx.Time,
            _ctx.Notifier()
        ).Handle(new ResolveDisputeCommand(dispute.Id, "refund", "Đúng là đến muộn"), Ct);

        resolved.IsSuccess.ShouldBeTrue(resolved.Error?.Code);
        var resolvedSent = Sent.OfType(NotificationType.DisputeResolved);
        resolvedSent.Select(s => s.UserId).ShouldBe([_studentId, _tutor.UserId], ignoreOrder: true);
        resolvedSent.ShouldAllBe(s =>
            s.Args.Resolution == DisputeResolution.Refund && s.Args.Amount == session.Amount
        );
    }

    [Fact]
    public async Task Notifier_MissingTutorProfile_SkipsTutor_StillNotifiesStudent()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        _ctx.Profiles.Clear();

        await _ctx.Notifier()
            .NotifyAsync(
                booking,
                NotificationType.SessionReminder,
                TutorPlatform.Application.Notifications.BookingRecipients.Both,
                cancellationToken: Ct
            );

        Sent.Sent.ShouldHaveSingleItem().UserId.ShouldBe(_studentId);
        Sent.Sent[0].Args.BookingId.ShouldBe(booking.Id);
    }
}

public class MarkAllNotificationsReadHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly INotificationRepository _repository =
        Substitute.For<INotificationRepository>();
    private readonly INotificationDelivery _delivery = Substitute.For<INotificationDelivery>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly PassThroughUnitOfWork _uow = new();
    private readonly Guid _user = Guid.CreateVersion7();

    private MarkAllNotificationsReadCommandHandler Handler() =>
        new(_repository, _uow, _currentUser, _delivery, TimeProvider.System);

    [Theory]
    [InlineData(3, 1)]
    [InlineData(0, 0)]
    public async Task UsesSingleUpdate_AndNotifiesCountOnlyWhenRowsChanged(int rows, int notified)
    {
        _currentUser.UserId.Returns(_user);
        _repository
            .MarkAllReadAsync(_user, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(rows);

        var result = await Handler().Handle(new MarkAllNotificationsReadCommand(), Ct);

        result.Value.Count.ShouldBe(0);
        _uow.Calls.ShouldBe(1);
        _delivery.Received(notified).UnreadCountChanged(_user);
    }

    [Fact]
    public async Task Anonymous_IsUnauthenticated()
    {
        _currentUser.UserId.Returns((Guid?)null);

        (
            await Handler().Handle(new MarkAllNotificationsReadCommand(), Ct)
        ).IsSuccess.ShouldBeFalse();
        _uow.Calls.ShouldBe(0);
    }
}
