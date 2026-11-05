using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Disputes;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

/// <summary>Booking trả trước (P1), tiền escrow theo từng buổi (P3), hoàn tiền (P5) và khiếu nại (P10).</summary>
public class BookingPaymentTests
{
    // ---------- Trả trước (P1) ----------

    [Fact]
    public void MarkPaid_AwaitingPayment_BecomesPending_AllSessionsHeld()
    {
        var booking = NewBooking(weeks: 3);
        var paidAt = Now.AddMinutes(5);

        booking.MarkPaid(paidAt);

        booking.Status.ShouldBe(BookingStatus.Pending);
        booking.PaidAt.ShouldBe(paidAt);
        booking.Sessions.ShouldAllBe(s => s.PayoutStatus == PayoutStatus.Held);
    }

    [Fact]
    public void MarkPaid_LocksPlatformFeePercent_RejectsOutOfRange()
    {
        NewBooking().PlatformFeePercent.ShouldBeNull();
        var booking = NewBooking();

        Should.Throw<ArgumentOutOfRangeException>(() => booking.MarkPaid(Now, -1m));
        Should.Throw<ArgumentOutOfRangeException>(() => booking.MarkPaid(Now, 50.01m));
        booking.Status.ShouldBe(BookingStatus.AwaitingPayment);

        booking.MarkPaid(Now, 12.5m);
        booking.PlatformFeePercent.ShouldBe(12.5m);
    }

    [Fact]
    public void MarkPaid_Twice_Throws()
    {
        var booking = NewPaidBooking();

        ShouldFail(() => booking.MarkPaid(Now), "booking.invalid_status");
    }

    [Fact]
    public void MarkPaid_AfterPaymentTimeoutButBeforeJob_IsAccepted()
    {
        // IPN đến muộn khi job chưa kịp chuyển Expired: chỗ vẫn giữ nên nhận thanh toán.
        var booking = NewBooking();

        booking.MarkPaid(Now.AddMinutes(30));

        booking.Status.ShouldBe(BookingStatus.Pending);
    }

    [Fact]
    public void MarkPaid_AfterFirstSessionStarted_Throws()
    {
        var booking = NewBooking();

        ShouldFail(() => booking.MarkPaid(NextMonday18), "booking.expired");
        booking.Status.ShouldBe(BookingStatus.AwaitingPayment);
        booking.Sessions.ShouldAllBe(s => s.PayoutStatus == PayoutStatus.Unpaid);
    }

    [Fact]
    public void MarkPaid_ExpiredBooking_Throws()
    {
        var booking = NewBooking();
        booking.Expire(Now.AddMinutes(15));

        ShouldFail(() => booking.MarkPaid(Now.AddMinutes(16)), "booking.invalid_status");
    }

    [Fact]
    public void Confirm_Unpaid_Throws()
    {
        var booking = NewBooking();

        ShouldFail(() => booking.Confirm(Now), "booking.invalid_status");
        booking.Status.ShouldBe(BookingStatus.AwaitingPayment);
    }

    [Fact]
    public void Reject_Unpaid_Throws()
    {
        ShouldFail(() => NewBooking().Reject(null), "booking.invalid_status");
    }

    [Fact]
    public void IsExpiredAt_AwaitingPayment_AfterPaymentTimeout()
    {
        var booking = NewBooking();

        booking.IsExpiredAt(Now.AddMinutes(15).AddSeconds(-1)).ShouldBeFalse();
        booking.IsExpiredAt(Now.AddMinutes(15)).ShouldBeTrue();
        booking
            .IsExpiredAt(Now.AddMinutes(10), new BookingPolicy { PaymentTimeoutMinutes = 10 })
            .ShouldBeTrue();
    }

    [Fact]
    public void Expire_AwaitingPayment_CancelsSessions_NothingToRefund()
    {
        var booking = NewBooking(weeks: 2);

        var refund = booking.Expire(Now.AddMinutes(15));

        refund.ShouldBe(0m);
        booking.Status.ShouldBe(BookingStatus.Expired);
        booking.Sessions.ShouldAllBe(s =>
            s.Status == SessionStatus.Cancelled && s.PayoutStatus == PayoutStatus.Unpaid
        );
    }

    [Fact]
    public void PendingTtl_IsMeasuredFromPaidAt()
    {
        var paidAt = Now.AddMinutes(10);
        var booking = NewBooking();
        booking.MarkPaid(paidAt);

        booking.IsExpiredAt(Now.AddHours(48)).ShouldBeFalse();
        booking.IsExpiredAt(paidAt.AddHours(48)).ShouldBeTrue();
    }

    [Fact]
    public void Expire_PaidPending_RefundsAllHeld()
    {
        var booking = NewPaidBooking(weeks: 2);

        var refund = booking.Expire(Now.AddHours(48));

        refund.ShouldBe(booking.TotalAmount);
        booking.Sessions.ShouldAllBe(s => s.PayoutStatus == PayoutStatus.Refunded);
    }

    [Fact]
    public void StudentCancel_AwaitingPayment_IsAllowed_NoRefund()
    {
        var booking = NewBooking();

        var refund = booking.Cancel(BookingParty.Student, null, Now, BookingPolicy.Default);

        refund.ShouldBe(0m);
        booking.Status.ShouldBe(BookingStatus.Cancelled);
    }

    // ---------- Hoàn tiền (P5) ----------

    [Fact]
    public void Reject_Paid_RefundsTotal()
    {
        var booking = NewPaidBooking(weeks: 2);

        booking.Reject(null).ShouldBe(booking.TotalAmount);
        booking.Sessions.ShouldAllBe(s => s.PayoutStatus == PayoutStatus.Refunded);
    }

    [Fact]
    public void StudentCancel_Recurring_AfterOneSessionCompleted_RefundsRemainingOnly()
    {
        var booking = NewPaidBooking(weeks: 4);
        booking.Confirm(Now);
        var sessions = booking.Sessions.OrderBy(s => s.StartsAt).ToList();
        booking.CompleteSession(sessions[0].Id, sessions[0].EndsAt);

        var refund = booking.Cancel(
            BookingParty.Student,
            null,
            sessions[0].EndsAt,
            BookingPolicy.Default
        );

        refund.ShouldBe(sessions[0].Amount * 3);
        sessions[0].PayoutStatus.ShouldBe(PayoutStatus.ReleasePending);
        sessions.Skip(1).ShouldAllBe(s => s.PayoutStatus == PayoutStatus.Refunded);
    }

    [Fact]
    public void TutorCancel_InProgressSessionStaysHeld_UpcomingRefunded()
    {
        var booking = NewPaidBooking(weeks: 2);
        booking.Confirm(Now);
        var sessions = booking.Sessions.OrderBy(s => s.StartsAt).ToList();

        var refund = booking.Cancel(
            BookingParty.Tutor,
            "Ốm",
            sessions[0].StartsAt.AddMinutes(10),
            BookingPolicy.Default
        );

        refund.ShouldBe(sessions[1].Amount);
        sessions[0].PayoutStatus.ShouldBe(PayoutStatus.Held);
        sessions[1].PayoutStatus.ShouldBe(PayoutStatus.Refunded);
    }

    // ---------- Giải ngân từng buổi (P3) ----------

    [Fact]
    public void CompleteSession_StartsReleaseWindow()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var session = booking.Sessions.Single();

        booking.CompleteSession(
            session.Id,
            session.EndsAt,
            new BookingPolicy { DisputeWindowHours = 12 }
        );

        session.PayoutStatus.ShouldBe(PayoutStatus.ReleasePending);
        session.ReleaseAfter.ShouldBe(session.EndsAt.AddHours(12));
    }

    [Fact]
    public void MarkNoShow_AlsoReleasesToTutor_AfterDefaultWindow()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var session = booking.Sessions.Single();

        booking.MarkNoShow(session.Id, session.EndsAt);

        session.PayoutStatus.ShouldBe(PayoutStatus.ReleasePending);
        session.ReleaseAfter.ShouldBe(session.EndsAt.AddHours(24));
    }

    [Fact]
    public void ReleaseSessionPayout_OnlyAfterWindow_AndOnlyOnce()
    {
        var booking = NewPaidBooking(weeks: 2);
        booking.Confirm(Now);
        var first = booking.Sessions.OrderBy(s => s.StartsAt).First();
        booking.CompleteSession(first.Id, first.EndsAt);

        ShouldFail(
            () => booking.ReleaseSessionPayout(first.Id, first.EndsAt.AddHours(24).AddSeconds(-1)),
            "payout.not_due"
        );

        booking.ReleaseSessionPayout(first.Id, first.EndsAt.AddHours(24)).ShouldBe(first);
        first.PayoutStatus.ShouldBe(PayoutStatus.Released);
        ShouldFail(
            () => booking.ReleaseSessionPayout(first.Id, first.EndsAt.AddDays(2)),
            "payout.invalid_status"
        );
    }

    [Fact]
    public void ReleaseSessionPayout_HeldSession_Throws()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);

        ShouldFail(
            () =>
                booking.ReleaseSessionPayout(booking.Sessions.Single().Id, NextMonday18.AddDays(3)),
            "payout.invalid_status"
        );
    }

    // ---------- Khiếu nại (P10) ----------

    [Fact]
    public void Dispute_WithinWindow_StopsRelease_ThenAdminRefunds()
    {
        var (booking, session) = CompletedPaidSession();
        var studentId = booking.StudentId;
        var at = session.EndsAt.AddHours(23);

        var dispute = SessionDispute.Open(booking, session.Id, studentId, "Gia sư không dạy", at);

        dispute.Status.ShouldBe(DisputeStatus.Open);
        dispute.BookingId.ShouldBe(booking.Id);
        dispute.SessionId.ShouldBe(session.Id);
        dispute.CreatedAt.ShouldBe(at);
        session.PayoutStatus.ShouldBe(PayoutStatus.Disputed);
        ShouldFail(
            () => booking.ReleaseSessionPayout(session.Id, session.EndsAt.AddDays(2)),
            "payout.invalid_status"
        );

        var adminId = Guid.CreateVersion7();
        dispute
            .Resolve(booking, DisputeResolution.Refund, adminId, " Đã xác minh ", at.AddHours(5))
            .ShouldBe(session);

        dispute.Status.ShouldBe(DisputeStatus.Refunded);
        dispute.ResolutionNote.ShouldBe("Đã xác minh");
        dispute.ResolvedBy.ShouldBe(adminId);
        session.PayoutStatus.ShouldBe(PayoutStatus.Refunded);
        ShouldFail(
            () => dispute.Resolve(booking, DisputeResolution.Release, adminId, "x", at),
            "dispute.already_resolved"
        );
    }

    [Fact]
    public void Dispute_AdminRelease_MarksReleased()
    {
        var (booking, session) = CompletedPaidSession();
        var dispute = SessionDispute.Open(
            booking,
            session.Id,
            booking.StudentId,
            "x",
            session.EndsAt
        );

        dispute.Resolve(
            booking,
            DisputeResolution.Release,
            Guid.CreateVersion7(),
            "ok",
            session.EndsAt
        );

        dispute.Status.ShouldBe(DisputeStatus.Released);
        session.PayoutStatus.ShouldBe(PayoutStatus.Released);
    }

    [Fact]
    public void Dispute_AfterWindow_Throws()
    {
        var (booking, session) = CompletedPaidSession();

        ShouldFail(
            () =>
                SessionDispute.Open(
                    booking,
                    session.Id,
                    booking.StudentId,
                    "x",
                    session.EndsAt.AddHours(24)
                ),
            "dispute.window_closed"
        );
        session.PayoutStatus.ShouldBe(PayoutStatus.ReleasePending);
    }

    [Fact]
    public void Dispute_HeldSession_Throws()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var session = booking.Sessions.Single();

        ShouldFail(
            () => SessionDispute.Open(booking, session.Id, booking.StudentId, "x", Now),
            "dispute.window_closed"
        );
    }

    [Fact]
    public void Dispute_NotOwner_OrNoReason_OrNoNote_Throws()
    {
        var (booking, session) = CompletedPaidSession();

        ShouldFail(
            () =>
                SessionDispute.Open(
                    booking,
                    session.Id,
                    Guid.CreateVersion7(),
                    "x",
                    session.EndsAt
                ),
            "dispute.not_owner"
        );
        ShouldFail(
            () => SessionDispute.Open(booking, session.Id, booking.StudentId, "  ", session.EndsAt),
            "dispute.reason_required"
        );
        ShouldFail(
            () =>
                SessionDispute.Open(
                    booking,
                    Guid.NewGuid(),
                    booking.StudentId,
                    "x",
                    session.EndsAt
                ),
            "booking.session_not_found"
        );

        var dispute = SessionDispute.Open(
            booking,
            session.Id,
            booking.StudentId,
            "x",
            session.EndsAt
        );
        ShouldFail(
            () =>
                dispute.Resolve(
                    booking,
                    DisputeResolution.Refund,
                    Guid.CreateVersion7(),
                    null,
                    Now
                ),
            "dispute.note_required"
        );
        session.PayoutStatus.ShouldBe(PayoutStatus.Disputed);
    }

    private static (Booking Booking, BookingSession Session) CompletedPaidSession()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var session = booking.Sessions.Single();
        booking.CompleteSession(session.Id, session.EndsAt);
        return (booking, session);
    }

    // ---------- Tự hoàn thành buổi gia sư không chốt ----------

    [Fact]
    public void AutoCompleteSession_ConfirmedAfterDelay_CompletedAutomatically_ReleasePending_BookingCompleted()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var session = booking.Sessions.Single();
        var policy = BookingPolicy.Default;
        var now = session.EndsAt + policy.AutoCompleteAfter;

        booking.AutoCompleteSession(session.Id, now, policy);

        session.Status.ShouldBe(SessionStatus.Completed);
        session.CompletedAutomatically.ShouldBeTrue();
        session.CompletedAt.ShouldBe(now);
        session.PayoutStatus.ShouldBe(PayoutStatus.ReleasePending);
        session.ReleaseAfter.ShouldBe(now + policy.DisputeWindow);
        booking.Status.ShouldBe(BookingStatus.Completed);
    }

    [Fact]
    public void AutoCompleteSession_BeforeDelay_NotDue_AndTutorCompletionIsNotAutomatic()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var session = booking.Sessions.Single();
        var almost =
            session.EndsAt + BookingPolicy.Default.AutoCompleteAfter - TimeSpan.FromSeconds(1);

        ShouldFail(
            () => booking.AutoCompleteSession(session.Id, almost),
            "booking.auto_complete_not_due"
        );

        booking.CompleteSession(session.Id, almost);
        session.CompletedAutomatically.ShouldBeFalse();
        ShouldFail(
            () => booking.AutoCompleteSession(session.Id, almost.AddDays(10)),
            "booking.invalid_status"
        );
    }

    [Fact]
    public void AutoCompleteSession_CancelledBookingWithPastUnsettledSession_CompletesThatSession_StaysCancelled()
    {
        var booking = NewPaidBooking(weeks: 2);
        booking.Confirm(Now);
        var first = booking.Sessions.OrderBy(s => s.StartsAt).First();
        var second = booking.Sessions.OrderBy(s => s.StartsAt).Last();
        // Gia sư huỷ sau buổi đầu (chưa chốt): buổi sau hoàn tiền, buổi đầu vẫn Scheduled + Held.
        booking.Cancel(BookingParty.Tutor, "Bận", first.EndsAt.AddHours(1), BookingPolicy.Default);

        booking.AutoCompleteSession(
            first.Id,
            first.EndsAt + BookingPolicy.Default.AutoCompleteAfter
        );

        first.Status.ShouldBe(SessionStatus.Completed);
        first.PayoutStatus.ShouldBe(PayoutStatus.ReleasePending);
        second.PayoutStatus.ShouldBe(PayoutStatus.Refunded);
        booking.Status.ShouldBe(BookingStatus.Cancelled);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AutoCompleteSession_PendingOrUnpaid_Refused(bool paid)
    {
        var booking = paid ? NewPaidBooking() : NewBooking();
        var session = booking.Sessions.Single();

        ShouldFail(
            () => booking.AutoCompleteSession(session.Id, session.EndsAt.AddDays(5)),
            "booking.invalid_status"
        );
    }

    private static void ShouldFail(Action action, string code) =>
        Should.Throw<DomainException>(action).Code.ShouldBe(code);
}
