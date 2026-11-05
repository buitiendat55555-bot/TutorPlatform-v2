using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Tutors;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

public class BookingTests
{
    // ---------- Tạo lịch (D3, D4) ----------

    [Fact]
    public void Create_Single_IsAwaitingPayment_WithOneUnpaidSession_AndLockedPrice()
    {
        var tutor = ApprovedTutor(hourlyRate: 200_000m);
        var studentId = Guid.CreateVersion7();

        var booking = NewBooking(tutor, studentId, durationMinutes: 90);

        booking.Status.ShouldBe(BookingStatus.AwaitingPayment);
        booking.Type.ShouldBe(BookingType.Single);
        booking.StudentId.ShouldBe(studentId);
        booking.TutorProfileId.ShouldBe(tutor.Id);
        booking.SubjectId.ShouldBe(SubjectId);
        booking.GradeLevelId.ShouldBe(GradeLevelId);
        booking.Mode.ShouldBe(BookingMode.Online);
        booking.HourlyRate.ShouldBe(200_000m);
        booking.TotalAmount.ShouldBe(300_000m);
        var session = booking.Sessions.ShouldHaveSingleItem();
        session.BookingId.ShouldBe(booking.Id);
        session.TutorProfileId.ShouldBe(tutor.Id);
        session.StartsAt.ShouldBe(NextMonday18);
        session.StartsAt.Offset.ShouldBe(TimeSpan.Zero);
        session.EndsAt.ShouldBe(NextMonday18.AddMinutes(90));
        session.DurationMinutes.ShouldBe(90);
        session.Status.ShouldBe(SessionStatus.Scheduled);
        session.ReminderSent.ShouldBeFalse();
        session.Amount.ShouldBe(300_000m);
        session.PayoutStatus.ShouldBe(PayoutStatus.Unpaid);
        session.ReleaseAfter.ShouldBeNull();
        booking.PaidAt.ShouldBeNull();

        // Gia sư đổi giá sau không ảnh hưởng lịch đã đặt.
        tutor.ChangeHourlyRate(500_000m);
        booking.HourlyRate.ShouldBe(200_000m);
    }

    [Fact]
    public void Create_OddRate_90Minutes_RoundsAwayFromZero()
    {
        // 155.555 × 1,5 = 233.332,5 → 233.333.
        var booking = NewBooking(ApprovedTutor(hourlyRate: 155_555m), durationMinutes: 90);

        booking.Sessions.Single().Amount.ShouldBe(233_333m);
        booking.TotalAmount.ShouldBe(233_333m);
    }

    public static TheoryData<decimal, int, decimal> Amounts =>
        new()
        {
            { 200_000m, 60, 200_000m },
            { 200_000m, 180, 600_000m },
            { 155_555m, 90, 233_333m },
            { 99_999m, 150, 249_998m }, // 249.997,5 → 249.998
            { 100_001m, 60, 100_001m },
        };

    [Theory]
    [MemberData(nameof(Amounts))]
    public void SessionAmount_IsRoundedVnd(decimal rate, int minutes, decimal expected)
    {
        Booking.SessionAmount(rate, minutes).ShouldBe(expected);
    }

    [Fact]
    public void Create_Recurring4Weeks_Generates4Sessions7DaysApart()
    {
        var booking = NewBooking(ApprovedTutor(hourlyRate: 155_555m), weeks: 4);

        booking.Type.ShouldBe(BookingType.Recurring);
        booking
            .Sessions.Select(s => s.StartsAt)
            .ShouldBe(Enumerable.Range(0, 4).Select(i => NextMonday18.AddDays(7 * i)));
        booking.Sessions.ShouldAllBe(s => s.EndsAt == s.StartsAt.AddMinutes(90));
        booking.TotalAmount.ShouldBe(4 * 233_333m);
        booking.Sessions.Select(s => s.Id).Distinct().Count().ShouldBe(4);
    }

    [Fact]
    public void Create_TutorNotApproved_Throws()
    {
        var tutor = TutorProfile.Create(Guid.CreateVersion7(), 200_000m, TeachingMode.Online);
        tutor.AddSubject(SubjectId, GradeLevelId);
        tutor.ReplaceAvailability([(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(22, 0))]);

        ShouldFail(() => NewBooking(tutor), "booking.tutor_not_available");
    }

    [Fact]
    public void Create_StudentIsTutorHimself_Throws()
    {
        var tutor = ApprovedTutor();

        ShouldFail(() => NewBooking(tutor, studentId: tutor.UserId), "booking.self_booking");
    }

    [Fact]
    public void Create_EmptyStudent_Throws()
    {
        ShouldFail(() => NewBooking(studentId: Guid.Empty), "booking.invalid_student");
    }

    [Fact]
    public void Create_SubjectNotTaught_Throws()
    {
        ShouldFail(
            () =>
                Booking.Create(
                    Guid.CreateVersion7(),
                    ApprovedTutor(),
                    Guid.CreateVersion7(),
                    GradeLevelId,
                    BookingMode.Online,
                    NextMonday18,
                    60,
                    1,
                    Now,
                    VietnamTimeZone
                ),
            "booking.subject_not_offered"
        );
    }

    [Theory]
    [InlineData(TeachingMode.Online, BookingMode.Offline, false)]
    [InlineData(TeachingMode.Offline, BookingMode.Online, false)]
    [InlineData(TeachingMode.Offline, BookingMode.Offline, true)]
    [InlineData(TeachingMode.Both, BookingMode.Online, true)]
    [InlineData(TeachingMode.Both, BookingMode.Offline, true)]
    public void Create_ModeMustMatchTutor(TeachingMode tutorMode, BookingMode mode, bool ok)
    {
        var tutor = ApprovedTutor(mode: tutorMode);

        if (ok)
        {
            NewBooking(tutor, mode: mode).Mode.ShouldBe(mode);
        }
        else
        {
            ShouldFail(() => NewBooking(tutor, mode: mode), "booking.mode_not_supported");
        }
    }

    [Fact]
    public void Create_UndefinedMode_Throws()
    {
        ShouldFail(() => NewBooking(mode: (BookingMode)9), "booking.mode_not_supported");
    }

    [Theory]
    [InlineData(30)]
    [InlineData(45)]
    [InlineData(75)]
    [InlineData(210)]
    public void Create_InvalidDuration_Throws(int minutes)
    {
        ShouldFail(() => NewBooking(durationMinutes: minutes), "booking.invalid_duration");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Create_InvalidWeeks_Throws(int weeks)
    {
        ShouldFail(() => NewBooking(weeks: weeks), "booking.invalid_weeks");
    }

    [Fact]
    public void Create_12Weeks_IsAllowed()
    {
        // Lịch 12 tuần kéo dài quá 60 ngày vẫn hợp lệ: giới hạn 60 ngày áp cho buổi đầu.
        NewBooking(weeks: 12).Sessions.Count.ShouldBe(12);
    }

    [Fact]
    public void Create_StartLessThan2HoursAhead_Throws()
    {
        var now = NextMonday18.AddHours(-2).AddMinutes(1);

        ShouldFail(() => NewBooking(now: now), "booking.invalid_start");
    }

    [Fact]
    public void Create_StartExactly2HoursAhead_IsAllowed()
    {
        NewBooking(now: NextMonday18.AddHours(-2)).Sessions.Count.ShouldBe(1);
    }

    [Fact]
    public void Create_StartBeyond60Days_Throws()
    {
        var start = NextMonday18.AddDays(7 * 9); // 9 tuần sau thứ Hai đầu > 60 ngày từ Now.

        ShouldFail(() => NewBooking(start: start), "booking.invalid_start");
    }

    [Fact]
    public void Create_StartNotOn30MinuteMark_Throws()
    {
        ShouldFail(() => NewBooking(start: NextMonday18.AddMinutes(10)), "booking.invalid_start");
    }

    [Fact]
    public void Create_OutsideAvailability_Throws()
    {
        // Thứ Ba không có khung rảnh.
        ShouldFail(
            () => NewBooking(start: NextMonday18.AddDays(1)),
            "booking.outside_availability"
        );
        // Thứ Hai 21:00 + 90 phút vượt 22:00.
        ShouldFail(
            () => NewBooking(start: NextMonday18.AddHours(3)),
            "booking.outside_availability"
        );
    }

    // ---------- Xác nhận / từ chối ----------

    [Fact]
    public void Confirm_Pending_IsConfirmed()
    {
        var booking = NewPaidBooking();

        booking.Confirm(Now);

        booking.Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public void Confirm_AfterFirstSessionStarted_Throws()
    {
        var booking = NewPaidBooking();

        ShouldFail(() => booking.Confirm(NextMonday18), "booking.expired");
        booking.Status.ShouldBe(BookingStatus.Pending);
    }

    [Fact]
    public void Confirm_NotPending_Throws()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);

        ShouldFail(() => booking.Confirm(Now), "booking.invalid_status");
    }

    [Fact]
    public void Reject_Pending_CancelsSessions_AndStoresReason()
    {
        var booking = NewPaidBooking(weeks: 2);

        booking.Reject("  Bận việc gia đình ");

        booking.Status.ShouldBe(BookingStatus.Rejected);
        booking.RejectionReason.ShouldBe("Bận việc gia đình");
        booking.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
    }

    [Fact]
    public void Reject_WithoutReason_IsAllowed()
    {
        var booking = NewPaidBooking();

        booking.Reject(null);

        booking.Status.ShouldBe(BookingStatus.Rejected);
        booking.RejectionReason.ShouldBeNull();
    }

    [Fact]
    public void Reject_Confirmed_Throws()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);

        ShouldFail(() => booking.Reject(null), "booking.invalid_status");
    }

    // ---------- Huỷ (D6) ----------

    [Fact]
    public void StudentCancel_Pending_AnyTime()
    {
        var booking = NewPaidBooking();

        booking.Cancel(
            BookingParty.Student,
            null,
            NextMonday18.AddMinutes(-5),
            BookingPolicy.Default
        );

        booking.Status.ShouldBe(BookingStatus.Cancelled);
        booking.CancelledBy.ShouldBe(BookingParty.Student);
        booking.CancelledAt.ShouldBe(NextMonday18.AddMinutes(-5));
        booking.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
    }

    [Fact]
    public void StudentCancel_Confirmed_24HoursBefore_IsAllowed()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);

        booking.Cancel(
            BookingParty.Student,
            "Đổi kế hoạch",
            NextMonday18.AddHours(-24),
            BookingPolicy.Default
        );

        booking.Status.ShouldBe(BookingStatus.Cancelled);
        booking.CancelReason.ShouldBe("Đổi kế hoạch");
    }

    [Fact]
    public void StudentCancel_Confirmed_Within24Hours_Throws()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);

        ShouldFail(
            () =>
                booking.Cancel(
                    BookingParty.Student,
                    null,
                    NextMonday18.AddHours(-24).AddMinutes(1),
                    BookingPolicy.Default
                ),
            "booking.cancellation_window_passed"
        );
        booking.Status.ShouldBe(BookingStatus.Confirmed);
        booking.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Scheduled);
    }

    [Fact]
    public void StudentCancel_UsesConfiguredWindow()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var policy = new BookingPolicy { FreeCancellationHours = 48 };

        ShouldFail(
            () => booking.Cancel(BookingParty.Student, null, NextMonday18.AddHours(-47), policy),
            "booking.cancellation_window_passed"
        );
    }

    [Fact]
    public void StudentCancel_Recurring_WindowIsMeasuredFromNextScheduledSession()
    {
        var tutor = ApprovedTutor();
        var booking = NewPaidBooking(tutor, weeks: 3);
        booking.Confirm(Now);
        var first = booking.Sessions.OrderBy(s => s.StartsAt).First();
        booking.CompleteSession(first.Id, first.EndsAt);

        // Buổi kế tiếp còn ~6 ngày → huỷ được; buổi đã học giữ nguyên.
        booking.Cancel(BookingParty.Student, null, first.EndsAt, BookingPolicy.Default);

        booking.Status.ShouldBe(BookingStatus.Cancelled);
        booking
            .Sessions.OrderBy(s => s.StartsAt)
            .Select(s => s.Status)
            .ShouldBe([SessionStatus.Completed, SessionStatus.Cancelled, SessionStatus.Cancelled]);
        booking.CanBeReviewed.ShouldBeTrue();
    }

    [Fact]
    public void StudentCancel_PastUnresolvedSession_IsIgnoredByWindow_AndStaysScheduled()
    {
        // Buổi 1 đã qua giờ, gia sư chưa chốt; buổi 2 còn ~7 ngày → vẫn trong hạn huỷ miễn phí.
        var booking = NewPaidBooking(weeks: 2);
        booking.Confirm(Now);
        var sessions = booking.Sessions.OrderBy(s => s.StartsAt).ToList();
        var now = sessions[0].EndsAt.AddHours(1);

        booking.Cancel(BookingParty.Student, null, now, BookingPolicy.Default);

        booking.Status.ShouldBe(BookingStatus.Cancelled);
        sessions[0].Status.ShouldBe(SessionStatus.Scheduled);
        sessions[1].Status.ShouldBe(SessionStatus.Cancelled);
        booking.NextScheduledStartsAt(now).ShouldBeNull();
        booking.NextScheduledStartsAt().ShouldBe(sessions[0].StartsAt);
    }

    [Fact]
    public void StudentCancel_SessionInProgress_NextWithin24h_Throws_AndNothingChanges()
    {
        // Buổi đang diễn ra không tính; buổi sắp tới (tuần sau, còn ~167 giờ) < hạn 200 giờ → hết hạn huỷ.
        var booking = NewPaidBooking(weeks: 2);
        booking.Confirm(Now);
        var first = booking.Sessions.OrderBy(s => s.StartsAt).First();
        var policy = new BookingPolicy { FreeCancellationHours = 200 };

        ShouldFail(
            () => booking.Cancel(BookingParty.Student, null, first.StartsAt.AddMinutes(30), policy),
            "booking.cancellation_window_passed"
        );
        booking.Status.ShouldBe(BookingStatus.Confirmed);
        booking.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Scheduled);
    }

    [Fact]
    public void Cancel_Confirmed_NoUpcomingSession_StudentWindowPassed_TutorNoUpcoming()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var at = NextMonday18.AddMinutes(10);

        ShouldFail(
            () => booking.Cancel(BookingParty.Student, null, at, BookingPolicy.Default),
            "booking.cancellation_window_passed"
        );
        ShouldFail(
            () => booking.Cancel(BookingParty.Tutor, "Ốm", at, BookingPolicy.Default),
            "booking.no_upcoming_sessions"
        );
        booking.Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public void TutorCancel_SessionInProgress_KeepsIt_ThenCompleteOnCancelledBooking_StaysCancelled()
    {
        var booking = NewPaidBooking(weeks: 3);
        booking.Confirm(Now);
        var sessions = booking.Sessions.OrderBy(s => s.StartsAt).ToList();

        booking.Cancel(
            BookingParty.Tutor,
            "Chuyển công tác",
            sessions[0].StartsAt.AddMinutes(15),
            BookingPolicy.Default
        );
        sessions
            .Select(s => s.Status)
            .ShouldBe([SessionStatus.Scheduled, SessionStatus.Cancelled, SessionStatus.Cancelled]);

        booking.CompleteSession(sessions[0].Id, sessions[0].EndsAt);

        sessions[0].Status.ShouldBe(SessionStatus.Completed);
        booking.Status.ShouldBe(BookingStatus.Cancelled);
        booking.CanBeReviewed.ShouldBeTrue();
        ShouldFail(
            () => booking.CompleteSession(sessions[1].Id, sessions[1].EndsAt),
            "booking.session_not_scheduled"
        );
    }

    [Fact]
    public void MarkNoShow_PastSessionOfCancelledBooking_StaysCancelled()
    {
        var booking = NewPaidBooking(weeks: 2);
        booking.Confirm(Now);
        var first = booking.Sessions.OrderBy(s => s.StartsAt).First();
        booking.Cancel(BookingParty.Student, null, first.EndsAt, BookingPolicy.Default);

        booking.MarkNoShow(first.Id, first.EndsAt.AddMinutes(5));

        first.Status.ShouldBe(SessionStatus.NoShow);
        booking.Status.ShouldBe(BookingStatus.Cancelled);
        booking.CanBeReviewed.ShouldBeFalse();
    }

    [Fact]
    public void Cancel_PendingAfterFirstStart_CancelsAllSessions()
    {
        // Lịch chờ không hoàn thành được nên không giữ buổi quá giờ nào.
        var booking = NewPaidBooking(weeks: 2);

        booking.Cancel(
            BookingParty.Student,
            null,
            NextMonday18.AddMinutes(30),
            BookingPolicy.Default
        );

        booking.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
    }

    [Fact]
    public void CompleteSession_RejectedBooking_Throws()
    {
        var booking = NewPaidBooking();
        booking.Reject(null);
        var session = booking.Sessions.Single();

        ShouldFail(
            () => booking.CompleteSession(session.Id, session.EndsAt),
            "booking.invalid_status"
        );
    }

    [Fact]
    public void TutorCancel_Confirmed_AnyTime_WithReason()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);

        booking.Cancel(
            BookingParty.Tutor,
            "Ốm",
            NextMonday18.AddMinutes(-10),
            BookingPolicy.Default
        );

        booking.Status.ShouldBe(BookingStatus.Cancelled);
        booking.CancelledBy.ShouldBe(BookingParty.Tutor);
        booking.CancelReason.ShouldBe("Ốm");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void TutorCancel_WithoutReason_Throws(string? reason)
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);

        ShouldFail(
            () => booking.Cancel(BookingParty.Tutor, reason, Now, BookingPolicy.Default),
            "booking.cancel_reason_required"
        );
    }

    [Fact]
    public void Cancel_ReasonTooLong_Throws()
    {
        ShouldFail(
            () =>
                NewPaidBooking()
                    .Cancel(
                        BookingParty.Student,
                        new string('a', 1001),
                        Now,
                        BookingPolicy.Default
                    ),
            "booking.invalid_reason"
        );
    }

    [Fact]
    public void Cancel_AlreadyCancelled_Throws()
    {
        var booking = NewPaidBooking();
        booking.Cancel(BookingParty.Student, null, Now, BookingPolicy.Default);

        ShouldFail(
            () => booking.Cancel(BookingParty.Student, null, Now, BookingPolicy.Default),
            "booking.invalid_status"
        );
    }

    [Fact]
    public void Cancel_UndefinedParty_Throws()
    {
        ShouldFail(
            () => NewPaidBooking().Cancel((BookingParty)5, "x", Now, BookingPolicy.Default),
            "booking.invalid_party"
        );
    }

    // ---------- Hoàn thành buổi (D7) ----------

    [Fact]
    public void CompleteSession_AfterEnd_CompletesBooking_WhenNoScheduledLeft()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var session = booking.Sessions.Single();
        booking.CanBeReviewed.ShouldBeFalse();

        booking.CompleteSession(session.Id, session.EndsAt);

        session.Status.ShouldBe(SessionStatus.Completed);
        session.CompletedAt.ShouldBe(session.EndsAt);
        booking.Status.ShouldBe(BookingStatus.Completed);
        booking.CanBeReviewed.ShouldBeTrue();
    }

    [Fact]
    public void CompleteSession_Recurring_StaysConfirmed_UntilLastSession()
    {
        var booking = NewPaidBooking(weeks: 2);
        booking.Confirm(Now);
        var sessions = booking.Sessions.OrderBy(s => s.StartsAt).ToList();

        booking.CompleteSession(sessions[0].Id, sessions[0].EndsAt);
        booking.Status.ShouldBe(BookingStatus.Confirmed);
        booking.CanBeReviewed.ShouldBeTrue();
        booking.NextScheduledStartsAt().ShouldBe(sessions[1].StartsAt);

        booking.MarkNoShow(sessions[1].Id, sessions[1].EndsAt.AddHours(1));
        sessions[1].Status.ShouldBe(SessionStatus.NoShow);
        booking.Status.ShouldBe(BookingStatus.Completed);
        booking.NextScheduledStartsAt().ShouldBeNull();
    }

    [Fact]
    public void MarkNoShow_Only_CompletesBooking_ButCannotBeReviewed()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var session = booking.Sessions.Single();

        booking.MarkNoShow(session.Id, session.EndsAt);

        booking.Status.ShouldBe(BookingStatus.Completed);
        booking.CanBeReviewed.ShouldBeFalse();
    }

    [Fact]
    public void CompleteSession_BeforeEnd_Throws()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);
        var session = booking.Sessions.Single();

        ShouldFail(
            () => booking.CompleteSession(session.Id, session.EndsAt.AddSeconds(-1)),
            "booking.session_not_ended"
        );
        ShouldFail(
            () => booking.MarkNoShow(session.Id, session.StartsAt),
            "booking.session_not_ended"
        );
    }

    [Fact]
    public void CompleteSession_PendingBooking_Throws()
    {
        var booking = NewPaidBooking();
        var session = booking.Sessions.Single();

        ShouldFail(
            () => booking.CompleteSession(session.Id, session.EndsAt),
            "booking.invalid_status"
        );
    }

    [Fact]
    public void CompleteSession_UnknownOrAlreadyDone_Throws()
    {
        var booking = NewPaidBooking(weeks: 2);
        booking.Confirm(Now);
        var first = booking.Sessions.OrderBy(s => s.StartsAt).First();
        booking.CompleteSession(first.Id, first.EndsAt);

        ShouldFail(
            () => booking.CompleteSession(Guid.NewGuid(), first.EndsAt),
            "booking.session_not_found"
        );
        ShouldFail(
            () => booking.CompleteSession(first.Id, first.EndsAt),
            "booking.session_not_scheduled"
        );
    }

    // ---------- Hết hạn, nhắc lịch ----------

    [Fact]
    public void Expire_PendingPastFirstStart_IsExpired()
    {
        // Đặt 3 giờ trước buổi đầu nên hạn chờ 48 giờ chưa tới — chỉ điều kiện "buổi đầu đã tới giờ" quyết định.
        var booking = NewPaidBooking(weeks: 2, now: NextMonday18.AddHours(-3));
        booking.IsExpiredAt(NextMonday18.AddSeconds(-1)).ShouldBeFalse();
        booking.IsExpiredAt(NextMonday18).ShouldBeTrue();

        booking.Expire(NextMonday18);

        booking.Status.ShouldBe(BookingStatus.Expired);
        booking.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
        booking.IsExpiredAt(NextMonday18.AddDays(1)).ShouldBeFalse();
    }

    [Fact]
    public void Create_StampsCreatedAt_ForPaymentTimeout()
    {
        NewBooking().CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public void IsExpiredAt_TutorSilentPastPendingTtl_EvenBeforeFirstSession()
    {
        // Đặt thứ Tư 08:00, buổi đầu thứ Hai tuần sau: hết hạn sau 48 giờ không phản hồi.
        var booking = NewPaidBooking();

        booking.IsExpiredAt(Now.AddHours(48).AddSeconds(-1)).ShouldBeFalse();
        booking.IsExpiredAt(Now.AddHours(48)).ShouldBeTrue();
        booking
            .IsExpiredAt(Now.AddHours(24), new BookingPolicy { PendingTtlHours = 24 })
            .ShouldBeTrue();
        booking
            .IsExpiredAt(Now.AddHours(48), new BookingPolicy { PendingTtlHours = 200 })
            .ShouldBeFalse();

        booking.Expire(Now.AddHours(48));
        booking.Status.ShouldBe(BookingStatus.Expired);
        booking.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
    }

    [Fact]
    public void Confirm_AfterPendingTtl_Throws_BeforeTtl_Ok()
    {
        var late = NewPaidBooking();
        ShouldFail(() => late.Confirm(Now.AddHours(48)), "booking.expired");
        late.Status.ShouldBe(BookingStatus.Pending);

        var inTime = NewPaidBooking();
        inTime.Confirm(Now.AddHours(47));
        inTime.Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public void Expire_NotYetDue_Throws()
    {
        ShouldFail(() => NewPaidBooking().Expire(Now), "booking.not_expired");
    }

    [Fact]
    public void Expire_Confirmed_Throws()
    {
        var booking = NewPaidBooking();
        booking.Confirm(Now);

        booking.IsExpiredAt(NextMonday18.AddDays(1)).ShouldBeFalse();
        ShouldFail(() => booking.Expire(NextMonday18.AddDays(1)), "booking.invalid_status");
    }

    [Fact]
    public void MarkReminderSent_SetsFlag()
    {
        var session = NewPaidBooking().Sessions.Single();

        session.MarkReminderSent();

        session.ReminderSent.ShouldBeTrue();
    }

    [Fact]
    public void ClearReminderSent_ResetsFlag_ForRetry()
    {
        var session = NewPaidBooking().Sessions.Single();
        session.MarkReminderSent();

        session.ClearReminderSent();

        session.ReminderSent.ShouldBeFalse();
    }

    private static void ShouldFail(Action action, string code) =>
        Should.Throw<DomainException>(action).Code.ShouldBe(code);

    private static void ShouldFail(Func<object> action, string code) =>
        Should.Throw<DomainException>(() => action()).Code.ShouldBe(code);
}
