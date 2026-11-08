using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Bookings.Actions;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Jobs;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Disputes;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.UnitTests.Application.Bookings;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Payouts;

/// <summary>
/// Luồng tiền escrow ở tầng handler (sổ cái giả): hoàn tiền khi từ chối/huỷ/hết hạn đúng số tiền miền trả về và trong
/// giao dịch; giải ngân sau cửa sổ khiếu nại có phí làm tròn AwayFromZero; khiếu nại dừng giải ngân; admin chốt.
/// </summary>
public class EscrowHandlerTests
{
    /// <summary>Tiền một buổi 90 phút với gia sư 200.000đ/giờ.</summary>
    private const decimal SessionAmount = 300_000m;

    private readonly BookingTestContext _ctx = new();
    private readonly TutorProfile _tutor;
    private readonly Guid _studentId;

    public EscrowHandlerTests()
    {
        _tutor = _ctx.AddTutor("Gia sư chủ");
        _studentId = _ctx.NewUser("Học viên chủ");
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private void AsTutor() => _ctx.SignInAs(_tutor.UserId, BookingTestContext.TutorRole);

    private void AsStudent() => _ctx.SignInAs(_studentId, BookingTestContext.StudentRole);

    private void AsAdmin() => _ctx.SignInAs(_ctx.NewUser("Quản trị"), BookingTestContext.AdminRole);

    // ---------- Hoàn tiền ----------

    [Fact]
    public async Task Reject_PaidBooking_RefundsFullAmount_InTransaction()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        AsTutor();

        var result = await new RejectBookingCommandHandler(_ctx.ActionContext()).Handle(
            new RejectBookingCommand(booking.Id, null),
            Ct
        );

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        var journal = _ctx.Posted.ShouldHaveSingleItem();
        journal.Type.ShouldBe(JournalType.Refund);
        journal.AmountOf(LedgerAccountKey.Escrow(_studentId)).ShouldBe(-SessionAmount);
        journal.AmountOf(LedgerAccountKey.Available(_studentId)).ShouldBe(SessionAmount);
        journal.References!.BookingId.ShouldBe(booking.Id);
        _ctx.UnitOfWork.ShouldHaveRunInTransaction("ledger.PostAsync");
        result.Value.Sessions.ShouldAllBe(s => s.PayoutStatus == PayoutStatus.Refunded);
    }

    [Fact]
    public async Task Cancel_UnpaidBooking_WritesNoJournal()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId, paid: false);
        AsStudent();

        var result = await new CancelBookingCommandHandler(_ctx.ActionContext()).Handle(
            new CancelBookingCommand(booking.Id, null),
            Ct
        );

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        _ctx.Posted.ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancel_ByTutor_RecurringPending_RefundsAllSessions()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId, weeks: 3);
        AsTutor();

        var result = await new CancelBookingCommandHandler(_ctx.ActionContext()).Handle(
            new CancelBookingCommand(booking.Id, "Ốm"),
            Ct
        );

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        _ctx.Posted.ShouldHaveSingleItem()
            .AmountOf(LedgerAccountKey.Available(_studentId))
            .ShouldBe(3 * SessionAmount);
    }

    [Fact]
    public async Task Cancel_LedgerFails_ReturnsLedgerError()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        _ctx.PostResult = Result<Guid>.Failure(WalletErrors.InsufficientFunds);
        AsStudent();

        var result = await new CancelBookingCommandHandler(_ctx.ActionContext()).Handle(
            new CancelBookingCommand(booking.Id, null),
            Ct
        );

        result.Error!.Code.ShouldBe("wallet.insufficient_funds");
    }

    [Fact]
    public async Task Expire_PaidRefunded_UnpaidNoJournal_ConflictSkipsOnlyThatBooking()
    {
        var conflicted = _ctx.AddBooking(_tutor, _studentId, NextMonday18.AddDays(7));
        var paid = _ctx.AddBooking(_tutor, _ctx.NewUser("HV 2"), NextMonday18.AddDays(14));
        var unpaid = _ctx.AddBooking(
            _tutor,
            _ctx.NewUser("HV 3"),
            NextMonday18.AddDays(21),
            paid: false
        );
        var calls = 0;
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
                ++calls == 1 ? throw new ConcurrencyConflictException("xmin") : Task.FromResult(1)
            );
        _ctx.BookingRepository.GetExpiredUnconfirmedIdsAsync(
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => _ctx.Bookings.Select(b => b.Id).ToList());
        _ctx.Time.SetUtcNow(Now.AddHours(49));

        var expired = await ExpireHandler().Handle(new ExpirePendingBookingsCommand(), Ct);

        expired.ShouldBe(2);
        conflicted.Status.ShouldBe(BookingStatus.Expired); // trạng thái trong bộ nhớ; CSDL thật đã rollback
        paid.Status.ShouldBe(BookingStatus.Expired);
        unpaid.Status.ShouldBe(BookingStatus.Expired);
        var journal = _ctx.Posted.ShouldHaveSingleItem();
        journal.Type.ShouldBe(JournalType.Refund);
        journal.References!.BookingId.ShouldBe(paid.Id);
        journal.AmountOf(LedgerAccountKey.Available(paid.StudentId)).ShouldBe(SessionAmount);
    }

    // ---------- Giải ngân ----------

    [Fact]
    public async Task Release_BeforeWindow_Nothing_AfterWindow_TutorGetsAmountMinusRoundedFee()
    {
        // 3,3333% × 300.000 = 9.999,9 ⇒ phí 10.000 (AwayFromZero).
        _ctx.Payouts = new PayoutSettings(3.3333m);
        var booking = _ctx.AddBooking(_tutor, _studentId);
        var session = _ctx.CompleteFirstSession(booking);

        _ctx.Time.SetUtcNow(session.ReleaseAfter!.Value.AddSeconds(-1));
        (await ReleaseAsync()).ShouldBe(0);
        _ctx.Posted.ShouldBeEmpty();

        _ctx.Time.SetUtcNow(session.ReleaseAfter!.Value);
        (await ReleaseAsync()).ShouldBe(1);

        session.PayoutStatus.ShouldBe(PayoutStatus.Released);
        var journal = _ctx.Posted.ShouldHaveSingleItem();
        journal.Type.ShouldBe(JournalType.Release);
        journal.AmountOf(LedgerAccountKey.Escrow(_studentId)).ShouldBe(-SessionAmount);
        journal.AmountOf(LedgerAccountKey.Available(_tutor.UserId)).ShouldBe(290_000m);
        journal.AmountOf(LedgerAccountKey.PlatformRevenue).ShouldBe(10_000m);
        _ctx.UnitOfWork.ShouldHaveRunInTransaction("ledger.PostAsync");

        (await ReleaseAsync()).ShouldBe(0);
        _ctx.Posted.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Release_OneSessionThrows_OthersStillReleased_FailingSessionSkippedAfterRepeatedFailures()
    {
        var failing = _ctx.CompleteFirstSession(_ctx.AddBooking(_tutor, _studentId));
        var healthy = _ctx.CompleteFirstSession(
            _ctx.AddBooking(_tutor, _ctx.NewUser("HV 2"), NextMonday18.AddDays(7))
        );
        _ctx.Time.SetUtcNow(healthy.ReleaseAfter!.Value.AddHours(1));
        // Buổi lỗi đến hạn sớm hơn nên luôn là lần lưu đầu tiên của mỗi lần chạy.
        var firstSaveOfRun = true;
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                if (firstSaveOfRun)
                {
                    firstSaveOfRun = false;
                    throw new InvalidOperationException("lỗi CSDL bất ngờ");
                }

                return Task.FromResult(1);
            });
        var tracker = new JobFailureTracker(_ctx.Time);

        (await ReleaseAsync(tracker)).ShouldBe(1);

        healthy.PayoutStatus.ShouldBe(PayoutStatus.Released);
        _ctx.Posted.ShouldHaveSingleItem()
            .AmountOf(LedgerAccountKey.Available(_tutor.UserId))
            .ShouldBe(270_000m);
        tracker.FailureCount(ReleaseDuePayoutsCommandHandler.JobName, failing.Id).ShouldBe(1);

        // Lỗi liên tiếp tới ngưỡng ⇒ tạm bỏ qua buổi lỗi để không chiếm chỗ trong lô.
        for (var i = 1; i < JobFailureTracker.MaxConsecutiveFailures; i++)
        {
            ResetPayout(failing);
            firstSaveOfRun = true;
            (await ReleaseAsync(tracker)).ShouldBe(0);
        }

        tracker.Skipped(ReleaseDuePayoutsCommandHandler.JobName).ShouldBe([failing.Id]);
    }

    private static void ResetPayout(BookingSession session) =>
        typeof(BookingSession)
            .GetProperty(nameof(BookingSession.PayoutStatus))!
            .SetValue(session, PayoutStatus.ReleasePending);

    [Fact]
    public async Task Release_ZeroFee_OmitsPlatformLine()
    {
        _ctx.Payouts = new PayoutSettings(0m);
        var session = _ctx.CompleteFirstSession(_ctx.AddBooking(_tutor, _studentId));
        _ctx.Time.SetUtcNow(session.ReleaseAfter!.Value);

        (await ReleaseAsync()).ShouldBe(1);

        var journal = _ctx.Posted.ShouldHaveSingleItem();
        journal.Lines.Count.ShouldBe(2);
        journal.AmountOf(LedgerAccountKey.Available(_tutor.UserId)).ShouldBe(SessionAmount);
    }

    [Theory]
    [InlineData(5, 10, 1)] // 0,5 ⇒ 1
    [InlineData(299_999, 10, 30_000)] // 29.999,9 ⇒ 30.000
    [InlineData(300_005, 10, 30_001)] // 30.000,5 ⇒ 30.001
    [InlineData(300_000, 0, 0)]
    public void PlatformFee_RoundsAwayFromZero(int amount, int percent, int fee) =>
        new PayoutSettings(percent).PlatformFee(amount).ShouldBe(fee);

    [Theory]
    [InlineData(300_005, 10, 30_001, 270_004)]
    [InlineData(1_000_000, 0, 0, 1_000_000)]
    public void Split_UsesBookingPercent_FallsBackToSettings_TutorGetsAmountMinusFee(
        int amount,
        int bookingPercent,
        int fee,
        int net
    )
    {
        var settings = new PayoutSettings(20);
        settings.Split(amount, bookingPercent).ShouldBe((fee, net));
        // Booking cũ chưa chốt % phí: dùng % cấu hình hiện tại (20%).
        settings.Split(100_000, null).ShouldBe((20_000m, 80_000m));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(50.01)]
    public void PayoutSettings_FeeOutOfRange_Throws(double percent) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new PayoutSettings((decimal)percent));

    // ---------- Khiếu nại ----------

    [Fact]
    public async Task OpenDispute_OwnerWithinWindow_Disputed_ReleaseSkipsIt()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        var session = _ctx.CompleteFirstSession(booking);
        AsStudent();

        var opened = await OpenAsync(booking.Id, session.Id, "Gia sư không dạy đủ giờ");

        opened.IsSuccess.ShouldBeTrue(opened.Error?.Code);
        session.PayoutStatus.ShouldBe(PayoutStatus.Disputed);
        _ctx.Disputes.ShouldHaveSingleItem().Status.ShouldBe(DisputeStatus.Open);

        _ctx.Time.SetUtcNow(session.ReleaseAfter!.Value.AddHours(1));
        (await ReleaseAsync()).ShouldBe(0);
        _ctx.Posted.ShouldBeEmpty();
    }

    [Fact]
    public async Task OpenDispute_Stranger404_Twice409_AfterWindow409_HeldSession409()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId, weeks: 2);
        var session = _ctx.CompleteFirstSession(booking);
        var held = booking.Sessions.Single(s => s.Id != session.Id);

        _ctx.SignInAs(_ctx.NewUser("Người lạ"), BookingTestContext.StudentRole);
        (await OpenAsync(booking.Id, session.Id, "x")).Error!.Code.ShouldBe("booking.not_found");

        AsStudent();
        (await OpenAsync(booking.Id, held.Id, "x")).Error!.Code.ShouldBe("dispute.window_closed");
        (await OpenAsync(booking.Id, Guid.NewGuid(), "x")).Error!.Type.ShouldBe(ErrorType.NotFound);
        (await OpenAsync(booking.Id, session.Id, "x")).IsSuccess.ShouldBeTrue();
        var again = await OpenAsync(booking.Id, session.Id, "x");
        again.Error!.Code.ShouldBe("dispute.already_exists");
        again.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task OpenDispute_AfterWindow_Returns409()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        var session = _ctx.CompleteFirstSession(booking);
        _ctx.Time.SetUtcNow(session.ReleaseAfter!.Value);
        AsStudent();

        var result = await OpenAsync(booking.Id, session.Id, "Muộn");

        result.Error!.Code.ShouldBe("dispute.window_closed");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void OpenDisputeValidator_MissingReason_Fails(string? reason) =>
        new OpenDisputeCommandValidator()
            .Validate(new OpenDisputeCommand(Guid.NewGuid(), Guid.NewGuid(), reason))
            .IsValid.ShouldBeFalse();

    [Fact]
    public void OpenDisputeValidator_ReasonTooLong_Fails() =>
        new OpenDisputeCommandValidator()
            .Validate(new OpenDisputeCommand(Guid.NewGuid(), Guid.NewGuid(), new string('a', 2001)))
            .IsValid.ShouldBeFalse();

    [Fact]
    public async Task Resolve_Refund_RefundsStudent_ThenAlreadyResolved409()
    {
        var (dispute, session) = await DisputedSessionAsync();
        AsAdmin();

        var result = await ResolveAsync(dispute.Id, "refund", "Gia sư vắng");

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        result.Value.Status.ShouldBe(DisputeStatus.Refunded);
        session.PayoutStatus.ShouldBe(PayoutStatus.Refunded);
        var journal = _ctx.Posted.ShouldHaveSingleItem();
        journal.Type.ShouldBe(JournalType.Refund);
        journal.AmountOf(LedgerAccountKey.Available(_studentId)).ShouldBe(SessionAmount);

        (await ResolveAsync(dispute.Id, "release", "Đổi ý")).Error!.Code.ShouldBe(
            "dispute.already_resolved"
        );
        _ctx.Posted.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Resolve_Release_PaysTutorMinusFee()
    {
        var (dispute, session) = await DisputedSessionAsync();
        AsAdmin();

        var result = await ResolveAsync(dispute.Id, " Release ", "Buổi học hợp lệ");

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        session.PayoutStatus.ShouldBe(PayoutStatus.Released);
        var journal = _ctx.Posted.ShouldHaveSingleItem();
        journal.Type.ShouldBe(JournalType.Release);
        journal.AmountOf(LedgerAccountKey.Available(_tutor.UserId)).ShouldBe(270_000m);
        journal.AmountOf(LedgerAccountKey.PlatformRevenue).ShouldBe(30_000m);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("hold")]
    public async Task Resolve_InvalidActionBypassingValidator_ReturnsInvalidAction_NoMoneyMoved(
        string? action
    )
    {
        var (dispute, session) = await DisputedSessionAsync();
        AsAdmin();

        var result = await ResolveAsync(dispute.Id, action!, "Ghi chú");

        result.Error!.Code.ShouldBe("dispute.invalid_action");
        session.PayoutStatus.ShouldBe(PayoutStatus.Disputed);
        _ctx.Posted.ShouldBeEmpty();
    }

    [Fact]
    public async Task Release_UsesFeePercentLockedAtPayment_NotCurrentConfig()
    {
        // Trả lúc phí 10%; sau đó cấu hình đổi thành 20% — giải ngân vẫn theo 10% đã chốt.
        var session = _ctx.CompleteFirstSession(_ctx.AddBooking(_tutor, _studentId));
        _ctx.Payouts = new PayoutSettings(20m);
        _ctx.Time.SetUtcNow(session.ReleaseAfter!.Value);

        (await ReleaseAsync()).ShouldBe(1);

        var journal = _ctx.Posted.ShouldHaveSingleItem();
        journal.AmountOf(LedgerAccountKey.Available(_tutor.UserId)).ShouldBe(270_000m);
        journal.AmountOf(LedgerAccountKey.PlatformRevenue).ShouldBe(30_000m);
    }

    [Fact]
    public async Task Resolve_Unknown_Returns404()
    {
        AsAdmin();

        (await ResolveAsync(Guid.NewGuid(), "refund", "x")).Error!.Code.ShouldBe(
            "dispute.not_found"
        );
    }

    [Theory]
    [InlineData("pay", "ghi chú")]
    [InlineData(null, "ghi chú")]
    [InlineData("refund", " ")]
    public void ResolveValidator_Invalid_Fails(string? action, string? note) =>
        new ResolveDisputeCommandValidator()
            .Validate(new ResolveDisputeCommand(Guid.NewGuid(), action, note))
            .IsValid.ShouldBeFalse();

    // ---------- Hỗ trợ ----------

    private async Task<(SessionDispute Dispute, BookingSession Session)> DisputedSessionAsync()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        var session = _ctx.CompleteFirstSession(booking);
        AsStudent();
        (await OpenAsync(booking.Id, session.Id, "Chất lượng kém")).IsSuccess.ShouldBeTrue();
        return (_ctx.Disputes.Single(), session);
    }

    private ExpirePendingBookingsCommandHandler ExpireHandler() =>
        new(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.UnitOfWork,
            _ctx.Escrow(),
            _ctx.Time,
            _ctx.Settings,
            new JobFailureTracker(_ctx.Time),
            _ctx.Notifier(),
            NullLogger<ExpirePendingBookingsCommandHandler>.Instance
        );

    private async Task<int> ReleaseAsync(JobFailureTracker? tracker = null) =>
        await new ReleaseDuePayoutsCommandHandler(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.Escrow(),
            _ctx.Payouts,
            _ctx.Time,
            tracker ?? new JobFailureTracker(_ctx.Time),
            _ctx.Notifier(),
            NullLogger<ReleaseDuePayoutsCommandHandler>.Instance
        ).Handle(new ReleaseDuePayoutsCommand(), Ct);

    private async Task<Result<DisputeDto>> OpenAsync(
        Guid bookingId,
        Guid sessionId,
        string reason
    ) =>
        await new OpenDisputeCommandHandler(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.CurrentUser,
            _ctx.Time,
            _ctx.Notifier()
        ).Handle(new OpenDisputeCommand(bookingId, sessionId, reason), Ct);

    private async Task<Result<DisputeDto>> ResolveAsync(
        Guid disputeId,
        string action,
        string note
    ) =>
        await new ResolveDisputeCommandHandler(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.Users,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.Escrow(),
            _ctx.CurrentUser,
            _ctx.Time,
            _ctx.Notifier()
        ).Handle(new ResolveDisputeCommand(disputeId, action, note), Ct);
}
