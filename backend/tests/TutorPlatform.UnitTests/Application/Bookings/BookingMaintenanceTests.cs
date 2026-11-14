using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Bookings.Reminders;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Jobs;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Email;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Bookings;

/// <summary>
/// Job nhắc lịch / hết hạn lịch chờ (D9) với <c>FakeTimeProvider</c>: nhắc đúng một lần cho cả hai bên trong 24 giờ
/// tới; không nhắc buổi xa hơn, lịch chờ, buổi đã nhắc hay đã qua; gửi lỗi thì không giữ cờ; xung đột xmin thì bỏ lô;
/// lịch chờ quá giờ → Expired.
/// </summary>
public class BookingMaintenanceTests
{
    private static readonly TimeSpan LeadTime = TimeSpan.FromHours(24);

    private readonly BookingTestContext _ctx = new();
    private readonly RecordingEmailSender _emails = new();
    private readonly TutorProfile _tutor;
    private readonly Guid _studentId;

    public BookingMaintenanceTests()
    {
        _tutor = _ctx.AddTutor("Gia sư Minh");
        _studentId = _ctx.NewUser("Học viên Lan");
        _ctx.BookingRepository.GetDueForReminderAsync(
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(ci =>
            {
                var from = ci.ArgAt<DateTimeOffset>(0);
                var to = ci.ArgAt<DateTimeOffset>(1);
                return _ctx
                    .Bookings.Where(b =>
                        b.Status == BookingStatus.Confirmed
                        && b.Sessions.Any(s =>
                            s.Status == SessionStatus.Scheduled
                            && !s.ReminderSent
                            && s.StartsAt >= from
                            && s.StartsAt <= to
                        )
                    )
                    .Take(ci.ArgAt<int>(2))
                    .ToList();
            });
        _ctx.BookingRepository.GetExpiredUnconfirmedIdsAsync(
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(ci =>
                _ctx.Bookings.Where(b =>
                        b.Sessions.Any(s => s.StartsAt <= ci.ArgAt<DateTimeOffset>(0))
                            ? b.Status is BookingStatus.AwaitingPayment or BookingStatus.Pending
                            : (
                                b.Status == BookingStatus.AwaitingPayment
                                && b.CreatedAt <= ci.ArgAt<DateTimeOffset>(1)
                            )
                                || (
                                    b.Status == BookingStatus.Pending
                                    && (b.PaidAt ?? b.CreatedAt) <= ci.ArgAt<DateTimeOffset>(2)
                                )
                    )
                    .Where(b => !ci.ArgAt<IReadOnlyCollection<Guid>>(3).Contains(b.Id))
                    .Select(b => b.Id)
                    .ToList()
            );
        _ctx.Users.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
                (IReadOnlyDictionary<Guid, DirectoryUser>)
                    _ctx
                        .DirectoryUsers.Where(u =>
                            ci.Arg<IReadOnlyCollection<Guid>>().Contains(u.Id)
                        )
                        .ToDictionary(u => u.Id)
            );
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string StudentEmail => _ctx.DirectoryUsers.Single(u => u.Id == _studentId).Email;

    private string TutorEmail => _ctx.DirectoryUsers.Single(u => u.Id == _tutor.UserId).Email;

    private SendSessionRemindersCommandHandler RemindersHandler() =>
        new(
            _ctx.BookingRepository,
            _ctx.UnitOfWork,
            new JobFailureTracker(_ctx.Time),
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            new EmailTemplates(Options.Create(new AppOptions { WebBaseUrl = "https://web.test" })),
            _emails,
            _ctx.Time,
            _ctx.Settings,
            _ctx.Notifications,
            NullLogger<SendSessionRemindersCommandHandler>.Instance
        );

    private Task<SessionRemindersResult> RemindAsync() =>
        RemindersHandler().Handle(new SendSessionRemindersCommand(LeadTime), Ct).AsTask();

    /// <summary>Booking đã xác nhận, buổi đầu thứ Hai 09/11 18:00 giờ VN.</summary>
    private Booking ConfirmedBooking(int weeks = 1)
    {
        var booking = _ctx.AddBooking(_tutor, _studentId, weeks: weeks);
        booking.Confirm(_ctx.Time.GetUtcNow());
        return booking;
    }

    /// <summary>Tới <paramref name="hoursBefore"/> giờ trước buổi đầu (thứ Hai 18:00 giờ VN).</summary>
    private void MoveTo(double hoursBefore) =>
        _ctx.Time.SetUtcNow(NextMonday18.AddHours(-hoursBefore));

    [Fact]
    public async Task SessionWithin24h_RemindsStudentAndTutorOnce_InVietnamTime()
    {
        var booking = ConfirmedBooking();
        MoveTo(hoursBefore: 20);

        var first = await RemindAsync();
        var second = await RemindAsync();

        first.ShouldBe(new SessionRemindersResult(1, 0, false));
        second.ShouldBe(new SessionRemindersResult(0, 0, false));
        _emails.Sent.Select(m => m.To).ShouldBe([StudentEmail, TutorEmail], ignoreOrder: true);
        booking.Sessions.Single().ReminderSent.ShouldBeTrue();

        var toStudent = _emails.Sent.Single(m => m.To == StudentEmail);
        toStudent.Subject.ShouldContain("18:00 ngày 09/11/2026");
        toStudent.Subject.ShouldContain("Toán");
        toStudent.TextBody.ShouldContain("Gia sư: Gia sư Minh");
        toStudent.TextBody.ShouldContain($"https://web.test/bookings/{booking.Id}");
        toStudent.TextBody.ShouldContain("90 phút");
        _emails
            .Sent.Single(m => m.To == TutorEmail)
            .TextBody.ShouldContain("Học viên: Học viên Lan");
        await _ctx.Db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reminder_CreatesInAppNotification_ForBothParties_OnlyOnce()
    {
        var booking = ConfirmedBooking();
        MoveTo(hoursBefore: 20);

        await RemindAsync();
        await RemindAsync();

        var sent = _ctx.Notifications.OfType(NotificationType.SessionReminder);
        sent.Select(n => n.UserId).ShouldBe([_studentId, _tutor.UserId], ignoreOrder: true);
        var toStudent = sent.Single(n => n.UserId == _studentId).Args;
        toStudent.ActorName.ShouldBe("Gia sư Minh");
        toStudent.SubjectName.ShouldBe("Toán");
        toStudent.BookingId.ShouldBe(booking.Id);
        toStudent.SessionId.ShouldBe(booking.Sessions.Single().Id);
        toStudent.StartsAt.ShouldBe(NextMonday18);
        sent.Single(n => n.UserId == _tutor.UserId).Args.ActorName.ShouldBe("Học viên Lan");
    }

    [Fact]
    public async Task RecurringBooking_OnlySessionInsideWindowIsReminded()
    {
        var booking = ConfirmedBooking(weeks: 2);
        MoveTo(hoursBefore: 1);

        (await RemindAsync()).Reminded.ShouldBe(1);

        var sessions = booking.Sessions.OrderBy(s => s.StartsAt).ToList();
        sessions[0].ReminderSent.ShouldBeTrue();
        sessions[1].ReminderSent.ShouldBeFalse();
        _emails.Sent.Count.ShouldBe(2);
    }

    [Fact]
    public async Task SessionMoreThan24hAway_NotReminded()
    {
        ConfirmedBooking();
        MoveTo(hoursBefore: 25);

        (await RemindAsync()).Reminded.ShouldBe(0);

        _emails.Sent.ShouldBeEmpty();
        await _ctx.Db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PendingBooking_NotReminded()
    {
        _ctx.AddBooking(_tutor, _studentId);
        MoveTo(hoursBefore: 20);

        (await RemindAsync()).Reminded.ShouldBe(0);

        _emails.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task AlreadyReminded_NotRemindedAgain()
    {
        ConfirmedBooking().Sessions.Single().MarkReminderSent();
        MoveTo(hoursBefore: 20);

        (await RemindAsync()).Reminded.ShouldBe(0);

        _emails.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task SessionAlreadyStarted_NotReminded()
    {
        ConfirmedBooking();
        MoveTo(hoursBefore: -0.5);

        (await RemindAsync()).Reminded.ShouldBe(0);

        _emails.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task SendFails_FlagCleared_RetriedNextRun()
    {
        var booking = ConfirmedBooking();
        MoveTo(hoursBefore: 20);
        _emails.FailFor = TutorEmail;

        var failed = await RemindAsync();

        failed.ShouldBe(new SessionRemindersResult(0, 1, false));
        booking.Sessions.Single().ReminderSent.ShouldBeFalse();
        // Giữ chỗ + bỏ cờ sau khi lỗi.
        await _ctx.Db.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());

        _emails.FailFor = null;
        (await RemindAsync()).Reminded.ShouldBe(1);
        booking.Sessions.Single().ReminderSent.ShouldBeTrue();
    }

    [Fact]
    public async Task ClaimConflictsWithAnotherInstance_SkipsBatch_SendsNothing()
    {
        ConfirmedBooking();
        MoveTo(hoursBefore: 20);
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConcurrencyConflictException("xmin"));

        var result = await RemindAsync();

        result.ShouldBe(new SessionRemindersResult(0, 0, true));
        _emails.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task ClaimConflictOnOneBooking_OtherBookingsStillReminded()
    {
        ConfirmedBooking();
        ConfirmedBooking();
        MoveTo(hoursBefore: 20);
        // Lần lưu giữ chỗ đầu xung đột (xmin lệch), lần sau thành công: chỉ một buổi bị bỏ, buổi kia vẫn được nhắc.
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromException<int>(new ConcurrencyConflictException("xmin")),
                _ => Task.FromResult(1)
            );

        var result = await RemindAsync();

        result.ShouldBe(new SessionRemindersResult(1, 0, true));
        _emails.Sent.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ExpirePending_FirstSessionStarted_BecomesExpired()
    {
        var pending = _ctx.AddBooking(_tutor, _studentId, weeks: 2);
        MoveTo(hoursBefore: -0.5);
        // Đặt ngay lúc này nên chưa quá hạn chờ (PendingTtl), buổi đầu còn 2 tuần.
        var future = _ctx.AddBooking(
            _tutor,
            _ctx.NewUser("Học viên khác"),
            NextMonday18.AddDays(14)
        );

        var expired = await ExpireAsync();

        expired.ShouldBe(1);
        pending.Status.ShouldBe(BookingStatus.Expired);
        pending.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
        future.Status.ShouldBe(BookingStatus.Pending);
        await _ctx.Db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Expire_PaidNotifiesBothWithRefund_UnpaidNotifiesOnlyStudent()
    {
        var paid = _ctx.AddBooking(_tutor, _studentId, NextMonday18.AddDays(14));
        var otherStudent = _ctx.NewUser("HV chưa trả");
        var unpaid = _ctx.AddBooking(_tutor, otherStudent, NextMonday18.AddDays(7), paid: false);

        _ctx.Time.SetUtcNow(Now.AddHours(48));
        (await ExpireAsync()).ShouldBe(2);

        var sent = _ctx.Notifications.OfType(NotificationType.BookingExpired);
        sent.Count(n => n.Args.BookingId == paid.Id).ShouldBe(2);
        sent.Single(n => n.Args.BookingId == paid.Id && n.UserId == _studentId)
            .Args.RefundAmount.ShouldBe(paid.TotalAmount);
        sent.Single(n => n.Args.BookingId == paid.Id && n.UserId == _tutor.UserId)
            .Args.RefundAmount.ShouldBeNull();
        sent.Where(n => n.Args.BookingId == unpaid.Id)
            .Select(n => n.UserId)
            .ShouldBe([otherStudent]);
    }

    [Fact]
    public async Task ExpirePending_NothingDue_DoesNotSave()
    {
        _ctx.AddBooking(_tutor, _studentId);

        var expired = await ExpireAsync();

        expired.ShouldBe(0);
        await _ctx.Db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExpirePending_TutorSilentPastTtl_BecomesExpired_EvenIfFirstSessionFarAhead()
    {
        // Đặt lúc Now (thứ Tư) cho buổi 3 tuần sau; gia sư im lặng.
        var silent = _ctx.AddBooking(_tutor, _studentId, NextMonday18.AddDays(14));
        var confirmed = _ctx.AddBooking(_tutor, _ctx.NewUser("HV 2"), NextMonday18.AddDays(7));
        confirmed.Confirm(_ctx.Time.GetUtcNow());

        _ctx.Time.SetUtcNow(Now.AddHours(48).AddSeconds(-1));
        (await ExpireAsync()).ShouldBe(0);
        silent.Status.ShouldBe(BookingStatus.Pending);

        _ctx.Time.SetUtcNow(Now.AddHours(48));
        (await ExpireAsync()).ShouldBe(1);
        silent.Status.ShouldBe(BookingStatus.Expired);
        silent.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
        confirmed.Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public async Task ExpireUnpaid_PastPaymentTimeout_BecomesExpired_PaidOneKept()
    {
        var unpaid = _ctx.AddBooking(_tutor, _studentId, NextMonday18.AddDays(7), paid: false);
        var paid = _ctx.AddBooking(_tutor, _ctx.NewUser("HV 2"), NextMonday18.AddDays(14));

        _ctx.Time.SetUtcNow(Now.AddMinutes(15).AddSeconds(-1));
        (await ExpireAsync()).ShouldBe(0);
        unpaid.Status.ShouldBe(BookingStatus.AwaitingPayment);

        _ctx.Time.SetUtcNow(Now.AddMinutes(15));
        (await ExpireAsync()).ShouldBe(1);
        unpaid.Status.ShouldBe(BookingStatus.Expired);
        unpaid.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
        paid.Status.ShouldBe(BookingStatus.Pending);
    }

    [Fact]
    public async Task Reminder_MissingParty_KeepsFlag_NotRetriedForever()
    {
        var booking = ConfirmedBooking();
        _ctx.DirectoryUsers.RemoveAll(u => u.Id == _studentId);
        MoveTo(hoursBefore: 20);

        var first = await RemindAsync();
        var second = await RemindAsync();

        first.ShouldBe(new SessionRemindersResult(0, 0, false, Abandoned: 1));
        second.ShouldBe(new SessionRemindersResult(0, 0, false));
        booking.Sessions.Single().ReminderSent.ShouldBeTrue();
        _emails.Sent.ShouldBeEmpty();
    }

    private Task<int> ExpireAsync() =>
        new ExpirePendingBookingsCommandHandler(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.UnitOfWork,
            _ctx.Escrow(),
            _ctx.Time,
            _ctx.Settings,
            new JobFailureTracker(_ctx.Time),
            _ctx.Notifier(),
            NullLogger<ExpirePendingBookingsCommandHandler>.Instance
        )
            .Handle(new ExpirePendingBookingsCommand(), Ct)
            .AsTask();

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<EmailMessage> Sent { get; } = [];

        public string? FailFor { get; set; }

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            if (message.To == FailFor)
            {
                return Task.FromException(new InvalidOperationException("Hàng đợi email đã đầy."));
            }

            Sent.Add(message);
            return Task.CompletedTask;
        }
    }
}
