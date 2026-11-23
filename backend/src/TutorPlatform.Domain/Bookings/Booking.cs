using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Domain.Bookings;

/// <summary>
/// Lịch đặt (aggregate root) của học viên với gia sư: một hoặc nhiều <see cref="BookingSession"/> (định kỳ hằng tuần —
/// D3). Giá/giờ chốt lúc đặt (D4). Kiểm tra trùng lịch với buổi khác cần truy vấn CSDL nên nằm ở handler, chốt cuối là
/// exclusion constraint (D1).
/// </summary>
public sealed class Booking : AuditableEntity
{
    private readonly List<BookingSession> _sessions = [];

    private Booking() { }

    private Booking(
        Guid studentId,
        TutorProfile tutor,
        Guid subjectId,
        Guid gradeLevelId,
        BookingMode mode,
        BookingType type
    )
    {
        StudentId = studentId;
        TutorProfileId = tutor.Id;
        SubjectId = subjectId;
        GradeLevelId = gradeLevelId;
        Mode = mode;
        Type = type;
        HourlyRate = tutor.HourlyRate;
        Status = BookingStatus.AwaitingPayment;
    }

    /// <summary>Id tài khoản học viên (<c>users.id</c>).</summary>
    public Guid StudentId { get; private set; }

    public Guid TutorProfileId { get; private set; }

    public Guid SubjectId { get; private set; }

    public Guid GradeLevelId { get; private set; }

    public BookingType Type { get; private set; }

    public BookingMode Mode { get; private set; }

    public BookingStatus Status { get; private set; }

    /// <summary>Học phí/giờ chốt lúc đặt (VND).</summary>
    public decimal HourlyRate { get; private set; }

    /// <summary>Tổng tiền các buổi (VND).</summary>
    public decimal TotalAmount { get; private set; }

    /// <summary>Tổng giảm giá của mã (VND, 0 nếu không dùng mã). Học viên trả <see cref="PayableAmount"/>.</summary>
    public decimal DiscountAmount { get; private set; }

    /// <summary>Id mã giảm giá đã áp (<c>null</c> nếu không).</summary>
    public Guid? CouponId { get; private set; }

    /// <summary>Mã giảm giá đã áp (chốt lúc đặt, để hiển thị).</summary>
    public string? CouponCode { get; private set; }

    /// <summary>Số tiền học viên phải trả = <see cref="TotalAmount"/> − <see cref="DiscountAmount"/> (VND).</summary>
    public decimal PayableAmount => TotalAmount - DiscountAmount;

    public string? RejectionReason { get; private set; }

    public string? CancelReason { get; private set; }

    public BookingParty? CancelledBy { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Thời điểm thanh toán thành công (UTC) — mốc bắt đầu hạn chờ gia sư xác nhận (<see cref="BookingPolicy.PendingTtl"/>).</summary>
    public DateTimeOffset? PaidAt { get; private set; }

    /// <summary>
    /// % phí nền tảng chốt lúc thanh toán (<see cref="MarkPaid"/>) — giải ngân dùng giá trị này, đổi cấu hình
    /// <c>Payments:PlatformFeePercent</c> sau đó không ảnh hưởng lịch đã trả. <c>null</c>: chưa trả (hoặc dữ liệu trả trước
    /// khi có cột — giải ngân dùng cấu hình hiện tại).
    /// </summary>
    public decimal? PlatformFeePercent { get; private set; }

    public IReadOnlyCollection<BookingSession> Sessions => _sessions.AsReadOnly();

    /// <summary>Có ít nhất một buổi đã hoàn thành ⇒ học viên được đánh giá (D8), kể cả khi sau đó lịch bị huỷ.</summary>
    public bool CanBeReviewed => _sessions.Exists(s => s.Status == SessionStatus.Completed);

    /// <summary>Giờ bắt đầu buổi sớm nhất (mọi trạng thái).</summary>
    public DateTimeOffset FirstStartsAt => _sessions.Min(s => s.StartsAt);

    /// <summary>
    /// Tạo lịch đặt <see cref="BookingStatus.AwaitingPayment"/> (giữ chỗ chờ thanh toán — P1). <paramref name="weeks"/> = 1 là đơn lẻ, 2–12 là định kỳ mỗi tuần
    /// cùng giờ địa phương. Kiểm tra: gia sư đã duyệt, không tự đặt mình, dạy môn + cấp, hình thức phù hợp, thời lượng
    /// 60–180 phút bước 30, bắt đầu ≥ 2 giờ sau <paramref name="now"/> và trong 60 ngày tới (mốc 30 phút), mọi buổi nằm
    /// trọn trong lịch rảnh (cần nạp <see cref="TutorProfile.Subjects"/> và <see cref="TutorProfile.Availability"/>).
    /// </summary>
    public static Booking Create(
        Guid studentId,
        TutorProfile tutor,
        Guid subjectId,
        Guid gradeLevelId,
        BookingMode mode,
        DateTimeOffset firstStart,
        int durationMinutes,
        int weeks,
        DateTimeOffset now,
        TimeZoneInfo timeZone
    )
    {
        ArgumentNullException.ThrowIfNull(tutor);
        ArgumentNullException.ThrowIfNull(timeZone);
        DomainGuard.NotEmpty(
            studentId,
            "booking.invalid_student",
            DomainMessages.BookingInvalidStudent
        );

        if (tutor.Status != TutorStatus.Approved)
        {
            throw new DomainException(
                "booking.tutor_not_available",
                DomainMessages.BookingTutorNotAvailable
            );
        }

        if (tutor.UserId == studentId)
        {
            throw new DomainException("booking.self_booking", DomainMessages.BookingSelfBooking);
        }

        if (!tutor.Teaches(subjectId, gradeLevelId))
        {
            throw new DomainException(
                "booking.subject_not_offered",
                DomainMessages.BookingSubjectNotOffered
            );
        }

        if (!IsModeSupported(mode, tutor.TeachingMode))
        {
            throw new DomainException(
                "booking.mode_not_supported",
                DomainMessages.BookingModeNotSupported
            );
        }

        if (
            durationMinutes < BookingPolicy.MinDurationMinutes
            || durationMinutes > BookingPolicy.MaxDurationMinutes
            || durationMinutes % BookingPolicy.DurationStepMinutes != 0
        )
        {
            throw new DomainException(
                "booking.invalid_duration",
                MessageFormat.Format(
                    DomainMessages.BookingInvalidDuration,
                    BookingPolicy.MinDurationMinutes,
                    BookingPolicy.MaxDurationMinutes
                )
            );
        }

        if (weeks is < 1 or > BookingPolicy.MaxWeeks)
        {
            throw new DomainException(
                "booking.invalid_weeks",
                MessageFormat.Format(DomainMessages.BookingInvalidWeeks, BookingPolicy.MaxWeeks)
            );
        }

        var localFirst = TimeZoneInfo.ConvertTime(firstStart, timeZone);
        if (
            firstStart < now.AddHours(BookingPolicy.MinLeadTimeHours)
            || firstStart > now.AddDays(BookingPolicy.MaxAdvanceDays)
            || localFirst.TimeOfDay.Ticks
                % TimeSpan.FromMinutes(BookingPolicy.DurationStepMinutes).Ticks
                != 0
        )
        {
            throw new DomainException(
                "booking.invalid_start",
                MessageFormat.Format(
                    DomainMessages.BookingInvalidStart,
                    BookingPolicy.MinLeadTimeHours,
                    BookingPolicy.MaxAdvanceDays
                )
            );
        }

        var booking = new Booking(
            studentId,
            tutor,
            subjectId,
            gradeLevelId,
            mode,
            weeks == 1 ? BookingType.Single : BookingType.Recurring
        );
        var amount = SessionAmount(tutor.HourlyRate, durationMinutes);

        for (var week = 0; week < weeks; week++)
        {
            // Lặp theo giờ địa phương (đúng cả với múi giờ có giờ mùa hè), lưu UTC.
            var localStart = localFirst.DateTime.AddDays(7 * week);
            var start = new DateTimeOffset(
                localStart,
                timeZone.GetUtcOffset(localStart)
            ).ToUniversalTime();
            var end = start.AddMinutes(durationMinutes);
            if (!tutor.IsAvailable(start, end, timeZone))
            {
                throw new DomainException(
                    "booking.outside_availability",
                    DomainMessages.BookingOutsideAvailability
                );
            }

            booking._sessions.Add(new BookingSession(booking.Id, tutor.Id, start, end, amount));
        }

        booking.TotalAmount = booking._sessions.Sum(s => s.Amount);
        // Mốc bắt đầu hạn thanh toán (PaymentTimeout); Infrastructure ghi lại cùng giá trị đồng hồ khi lưu.
        booking.CreatedAt = now;
        return booking;
    }

    /// <summary>
    /// Áp mã giảm giá lên lịch chưa thanh toán (một lần): <paramref name="discount"/> trong (0, TotalAmount −
    /// <see cref="Coupons.Coupon.MinPayableAmount"/>]. Phân bổ cho các buổi theo tỷ lệ tiền buổi (phần dư từng đồng
    /// dồn cho các buổi đầu) để mỗi buổi hoàn/giải ngân đúng riêng và tổng phân bổ = <paramref name="discount"/>.
    /// </summary>
    public void ApplyCoupon(Guid couponId, string couponCode, decimal discount)
    {
        EnsureStatus(BookingStatus.AwaitingPayment);
        if (
            CouponId is not null
            || couponId == Guid.Empty
            || string.IsNullOrWhiteSpace(couponCode)
            || discount <= 0
            || discount != decimal.Truncate(discount)
            || discount > TotalAmount - Coupons.Coupon.MinPayableAmount
        )
        {
            throw new DomainException(
                "booking.invalid_discount",
                DomainMessages.BookingInvalidDiscount
            );
        }

        var shares = _sessions
            .Select(s => decimal.Floor(discount * s.Amount / TotalAmount))
            .ToArray();
        var remainder = discount - shares.Sum();
        for (var i = 0; remainder > 0 && i < shares.Length; i = (i + 1) % shares.Length)
        {
            if (shares[i] < _sessions[i].Amount)
            {
                shares[i]++;
                remainder--;
            }
        }

        for (var i = 0; i < shares.Length; i++)
        {
            _sessions[i].SetDiscount(shares[i]);
        }

        CouponId = couponId;
        CouponCode = couponCode;
        DiscountAmount = discount;
    }

    /// <summary>Tiền một buổi: round(giá/giờ × phút / 60) VND, làm tròn AwayFromZero (D4).</summary>
    public static decimal SessionAmount(decimal hourlyRate, int durationMinutes) =>
        Math.Round(hourlyRate * durationMinutes / 60m, 0, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Thanh toán thành công (IPN hoặc trả bằng ví — P1, P6): <see cref="BookingStatus.AwaitingPayment"/> →
    /// <see cref="BookingStatus.Pending"/>, mọi buổi <see cref="PayoutStatus.Held"/>, <see cref="PaidAt"/> =
    /// <paramref name="now"/> (mốc hạn chờ gia sư). Vẫn nhận khi đã quá hạn thanh toán mà job chưa chuyển Expired (chỗ
    /// còn giữ), nhưng không nhận khi buổi đầu đã tới giờ (<c>booking.expired</c>) — khi đó tiền vào ví học viên (P7).
    /// Chốt <paramref name="platformFeePercent"/> (0–<see cref="BookingPolicy.MaxPlatformFeePercent"/>) vào
    /// <see cref="PlatformFeePercent"/>.
    /// </summary>
    public void MarkPaid(
        DateTimeOffset now,
        decimal platformFeePercent = BookingPolicy.DefaultPlatformFeePercent
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(platformFeePercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            platformFeePercent,
            BookingPolicy.MaxPlatformFeePercent
        );
        EnsureStatus(BookingStatus.AwaitingPayment);
        if (FirstStartsAt <= now)
        {
            throw new DomainException("booking.expired", DomainMessages.BookingExpired);
        }

        foreach (var session in _sessions)
        {
            session.Hold();
        }

        PaidAt = now.ToUniversalTime();
        PlatformFeePercent = platformFeePercent;
        Status = BookingStatus.Pending;
    }

    /// <summary>
    /// Gia sư xác nhận lịch chờ (đã thanh toán); không xác nhận được khi lịch đã hết hạn chờ (<see cref="IsExpiredAt"/>:
    /// buổi đầu đã tới giờ hoặc quá <see cref="BookingPolicy.PendingTtl"/> kể từ lúc trả) — job nền sẽ chuyển nó sang
    /// Expired. Lịch chưa trả (<see cref="BookingStatus.AwaitingPayment"/>) ⇒ <c>booking.invalid_status</c>.
    /// </summary>
    public void Confirm(DateTimeOffset now, BookingPolicy? policy = null)
    {
        EnsureStatus(BookingStatus.Pending);
        if (IsExpiredAt(now, policy))
        {
            throw new DomainException("booking.expired", DomainMessages.BookingExpired);
        }

        Status = BookingStatus.Confirmed;
    }

    /// <summary>Gia sư từ chối lịch chờ (lý do tuỳ chọn); mọi buổi bị huỷ. Trả về số tiền cần hoàn (100% — P5).</summary>
    public decimal Reject(string? reason)
    {
        EnsureStatus(BookingStatus.Pending);
        RejectionReason = ValidReason(reason);
        var refund = CancelScheduledSessions();
        Status = BookingStatus.Rejected;
        return refund;
    }

    /// <summary>
    /// Huỷ lịch (D6). Học viên: lịch chưa trả/chờ huỷ bất kỳ lúc nào; lịch đã xác nhận chỉ khi buổi
    /// <see cref="SessionStatus.Scheduled"/> <b>sắp tới</b> sớm nhất (bắt đầu sau <paramref name="now"/>) còn ≥
    /// <see cref="BookingPolicy.FreeCancellationWindow"/> — buổi đã qua giờ mà gia sư chưa chốt không tính. Gia sư: bất
    /// kỳ lúc nào nhưng bắt buộc lý do.
    /// <para>
    /// Lịch chưa trả/chờ: mọi buổi bị huỷ. Lịch đã xác nhận: chỉ buổi <see cref="SessionStatus.Scheduled"/> bắt đầu sau
    /// <paramref name="now"/> bị huỷ; buổi đã tới/qua giờ mà chưa chốt giữ <see cref="SessionStatus.Scheduled"/> để gia
    /// sư vẫn đánh dấu hoàn thành/vắng mặt được (booking vẫn <see cref="BookingStatus.Cancelled"/>). Lịch đã xác nhận
    /// không còn buổi sắp tới nào thì không có gì để huỷ (học viên: hết hạn huỷ; gia sư:
    /// <c>booking.no_upcoming_sessions</c>).
    /// </para>
    /// Trả về số tiền cần hoàn: tổng tiền các buổi bị huỷ đang <see cref="PayoutStatus.Held"/> (P5).
    /// </summary>
    public decimal Cancel(BookingParty by, string? reason, DateTimeOffset now, BookingPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        if (
            Status
            is not (
                BookingStatus.AwaitingPayment
                or BookingStatus.Pending
                or BookingStatus.Confirmed
            )
        )
        {
            throw InvalidStatus();
        }

        var upcoming = NextScheduledStartsAt(now);
        string? validReason;
        switch (by)
        {
            case BookingParty.Tutor:
                validReason = DomainGuard.RequiredText(
                    reason,
                    BookingPolicy.ReasonMaxLength,
                    "booking.cancel_reason_required",
                    MessageFormat.Format(
                        DomainMessages.BookingCancelReasonRequired,
                        BookingPolicy.ReasonMaxLength
                    )
                );
                break;
            case BookingParty.Student:
                validReason = ValidReason(reason);
                if (Status == BookingStatus.Confirmed && upcoming is null)
                {
                    // Không còn buổi để huỷ: báo đúng lý do thay vì nhắc cửa sổ huỷ miễn phí (L2).
                    throw new DomainException(
                        "booking.no_upcoming_sessions",
                        DomainMessages.BookingNoUpcomingSessions
                    );
                }

                if (
                    Status == BookingStatus.Confirmed
                    && upcoming is { } next
                    && next - now < policy.FreeCancellationWindow
                )
                {
                    throw new DomainException(
                        "booking.cancellation_window_passed",
                        MessageFormat.Format(
                            DomainMessages.BookingCancellationWindowPassed,
                            policy.FreeCancellationHours
                        )
                    );
                }

                break;
            default:
                throw new DomainException(
                    "booking.invalid_party",
                    DomainMessages.BookingInvalidParty
                );
        }

        decimal refund;
        if (Status == BookingStatus.Confirmed)
        {
            if (upcoming is null)
            {
                throw new DomainException(
                    "booking.no_upcoming_sessions",
                    DomainMessages.BookingNoUpcomingSessions
                );
            }

            refund = CancelScheduledSessions(startingAfter: now);
        }
        else
        {
            refund = CancelScheduledSessions();
        }

        CancelReason = validReason;
        CancelledBy = by;
        CancelledAt = now;
        Status = BookingStatus.Cancelled;
        return refund;
    }

    /// <summary>
    /// Gia sư đánh dấu buổi đã học (sau giờ kết thúc — D7). Lịch đã xác nhận, hoặc lịch đã huỷ nhưng buổi này đã tới giờ
    /// trước lúc huỷ nên vẫn <see cref="SessionStatus.Scheduled"/> (xem <see cref="Cancel"/>). Tiền buổi chuyển
    /// <see cref="PayoutStatus.ReleasePending"/>, giải ngân sau <see cref="BookingPolicy.DisputeWindow"/> (P3).
    /// </summary>
    public BookingSession CompleteSession(
        Guid sessionId,
        DateTimeOffset now,
        BookingPolicy? policy = null
    )
    {
        var session = EndedScheduledSession(sessionId, now);
        session.Complete(now, (policy ?? BookingPolicy.Default).DisputeWindow);
        CompleteIfFinished();
        return session;
    }

    /// <summary>
    /// Job nền tự hoàn thành buổi gia sư không chốt: buổi <see cref="SessionStatus.Scheduled"/> đang
    /// <see cref="PayoutStatus.Held"/> của lịch đã xác nhận (hoặc đã huỷ nhưng buổi này qua giờ trước lúc huỷ), kết thúc từ
    /// <see cref="BookingPolicy.AutoCompleteAfter"/> trở lên ⇒ <see cref="SessionStatus.Completed"/> với
    /// <see cref="BookingSession.CompletedAutomatically"/>, tiền chuyển <see cref="PayoutStatus.ReleasePending"/> với cửa sổ
    /// khiếu nại như thường (học viên vẫn khiếu nại được). Lịch xác nhận hết buổi chờ ⇒ <see cref="BookingStatus.Completed"/>.
    /// Chưa tới hạn ⇒ <c>booking.auto_complete_not_due</c>.
    /// </summary>
    public BookingSession AutoCompleteSession(
        Guid sessionId,
        DateTimeOffset now,
        BookingPolicy? policy = null
    )
    {
        var p = policy ?? BookingPolicy.Default;
        var session = EndedScheduledSession(sessionId, now);
        if (session.PayoutStatus != PayoutStatus.Held || session.EndsAt + p.AutoCompleteAfter > now)
        {
            throw new DomainException(
                "booking.auto_complete_not_due",
                DomainMessages.BookingAutoCompleteNotDue
            );
        }

        session.CompleteAutomatically(now, p.DisputeWindow);
        CompleteIfFinished();
        return session;
    }

    /// <summary>
    /// Gia sư đánh dấu học viên vắng mặt (sau giờ kết thúc — D7); như <see cref="CompleteSession"/>, chạy được cả trên
    /// lịch đã huỷ cho buổi đã qua giờ chưa chốt. Gia sư vẫn được trả tiền buổi (P3).
    /// </summary>
    public BookingSession MarkNoShow(
        Guid sessionId,
        DateTimeOffset now,
        BookingPolicy? policy = null
    )
    {
        var session = EndedScheduledSession(sessionId, now);
        session.MarkNoShow(now, (policy ?? BookingPolicy.Default).DisputeWindow);
        CompleteIfFinished();
        return session;
    }

    /// <summary>
    /// Lịch cần chuyển <see cref="BookingStatus.Expired"/> (mặc định <see cref="BookingPolicy.Default"/>):
    /// <see cref="BookingStatus.AwaitingPayment"/> quá <see cref="BookingPolicy.PaymentTimeout"/> kể từ
    /// <see cref="AuditableEntity.CreatedAt"/> hoặc buổi đầu đã tới giờ; <see cref="BookingStatus.Pending"/> mà gia sư
    /// không phản hồi sau <see cref="BookingPolicy.PendingTtl"/> kể từ <see cref="PaidAt"/> hoặc buổi đầu đã tới giờ.
    /// </summary>
    public bool IsExpiredAt(DateTimeOffset now, BookingPolicy? policy = null) =>
        IsHoldExpired(
            Status,
            CreatedAt,
            PaidAt,
            FirstStartsAt,
            now,
            policy ?? BookingPolicy.Default
        );

    /// <summary>
    /// Quy tắc hết hạn giữ chỗ tách khỏi aggregate để truy vấn đọc (vd. "khung trống gần nhất") dùng đúng một công thức
    /// với <see cref="IsExpiredAt(DateTimeOffset, BookingPolicy?)"/>.
    /// </summary>
    public static bool IsHoldExpired(
        BookingStatus status,
        DateTimeOffset createdAt,
        DateTimeOffset? paidAt,
        DateTimeOffset firstStartsAt,
        DateTimeOffset now,
        BookingPolicy policy
    )
    {
        ArgumentNullException.ThrowIfNull(policy);
        return status switch
        {
            BookingStatus.AwaitingPayment => firstStartsAt <= now
                || createdAt + policy.PaymentTimeout <= now,
            BookingStatus.Pending => firstStartsAt <= now
                || (paidAt ?? createdAt) + policy.PendingTtl <= now,
            _ => false,
        };
    }

    /// <summary>
    /// Hết hạn lịch chưa trả/chờ (job nền — D5, D9, P1; điều kiện ở <see cref="IsExpiredAt"/>); mọi buổi bị huỷ. Trả về
    /// số tiền cần hoàn (lịch đã trả mà gia sư không phản hồi — P5; lịch chưa trả: 0).
    /// </summary>
    public decimal Expire(DateTimeOffset now, BookingPolicy? policy = null)
    {
        if (Status is not (BookingStatus.AwaitingPayment or BookingStatus.Pending))
        {
            throw InvalidStatus();
        }

        if (!IsExpiredAt(now, policy))
        {
            throw new DomainException("booking.not_expired", DomainMessages.BookingNotExpired);
        }

        var refund = CancelScheduledSessions();
        Status = BookingStatus.Expired;
        return refund;
    }

    /// <summary>
    /// Giải ngân tiền một buổi <see cref="PayoutStatus.ReleasePending"/> đã hết cửa sổ khiếu nại (job — P3). Trả về buổi
    /// (để lấy <see cref="BookingSession.Amount"/>).
    /// </summary>
    public BookingSession ReleaseSessionPayout(Guid sessionId, DateTimeOffset now)
    {
        var session = FindSession(sessionId);
        session.Release(now);
        return session;
    }

    /// <summary>Học viên khiếu nại buổi (qua <c>SessionDispute.Open</c>): chỉ trong cửa sổ khiếu nại (P10).</summary>
    internal BookingSession DisputeSession(Guid sessionId, DateTimeOffset now)
    {
        var session = FindSession(sessionId);
        session.Dispute(now);
        return session;
    }

    /// <summary>Admin chốt khiếu nại (qua <c>SessionDispute.Resolve</c>).</summary>
    internal BookingSession ResolveSessionDispute(Guid sessionId, bool release)
    {
        var session = FindSession(sessionId);
        session.ResolveDispute(release);
        return session;
    }

    /// <summary>
    /// Giờ bắt đầu của buổi <see cref="SessionStatus.Scheduled"/> sớm nhất, nếu còn; có <paramref name="after"/> thì chỉ
    /// xét buổi bắt đầu SAU mốc đó (buổi sắp tới, bỏ qua buổi đã tới giờ mà gia sư chưa chốt).
    /// </summary>
    public DateTimeOffset? NextScheduledStartsAt(DateTimeOffset? after = null) =>
        _sessions
            .Where(s =>
                s.Status == SessionStatus.Scheduled && (after is null || s.StartsAt > after)
            )
            .Select(s => (DateTimeOffset?)s.StartsAt)
            .Min();

    private static bool IsModeSupported(BookingMode mode, TeachingMode tutorMode) =>
        mode switch
        {
            BookingMode.Online => tutorMode is TeachingMode.Online or TeachingMode.Both,
            BookingMode.Offline => tutorMode is TeachingMode.Offline or TeachingMode.Both,
            _ => false,
        };

    private static string? ValidReason(string? reason) =>
        DomainGuard.OptionalText(
            reason,
            BookingPolicy.ReasonMaxLength,
            "booking.invalid_reason",
            MessageFormat.Format(DomainMessages.BookingInvalidReason, BookingPolicy.ReasonMaxLength)
        );

    /// <summary>
    /// Gắn link phòng học dự phòng (R8) cho buổi <paramref name="sessionId"/> nếu buổi chưa có; đã có thì giữ nguyên (link
    /// ổn định giữa các lần mở phòng). Trả link đang dùng. Link phải là URL tuyệt đối http/https, tối đa
    /// <see cref="BookingSession.MeetingUrlMaxLength"/> ký tự.
    /// </summary>
    public string AssignMeetingUrl(Guid sessionId, string meetingUrl)
    {
        var session = FindSession(sessionId);
        if (session.MeetingUrl is { } existing)
        {
            return existing;
        }

        session.SetMeetingUrl(meetingUrl);
        return meetingUrl;
    }

    private BookingSession FindSession(Guid sessionId) =>
        _sessions.Find(s => s.Id == sessionId)
        ?? throw new DomainException(
            "booking.session_not_found",
            DomainMessages.BookingSessionNotFound
        );

    private BookingSession EndedScheduledSession(Guid sessionId, DateTimeOffset now)
    {
        // Lịch đã huỷ chỉ còn buổi Scheduled là buổi đã tới giờ trước lúc huỷ (Cancel huỷ mọi buổi sắp tới).
        if (Status is not (BookingStatus.Confirmed or BookingStatus.Cancelled))
        {
            throw InvalidStatus();
        }

        var session = FindSession(sessionId);
        if (session.Status != SessionStatus.Scheduled)
        {
            throw new DomainException(
                "booking.session_not_scheduled",
                DomainMessages.BookingSessionNotScheduled
            );
        }

        if (now < session.EndsAt)
        {
            throw new DomainException(
                "booking.session_not_ended",
                DomainMessages.BookingSessionNotEnded
            );
        }

        return session;
    }

    /// <summary>
    /// Hết buổi chờ học ⇒ <see cref="BookingStatus.Completed"/>: mọi buổi còn lại đã được gia sư chốt (đã học hoặc
    /// học viên vắng mặt). Lịch đã huỷ giữ nguyên <see cref="BookingStatus.Cancelled"/>.
    /// </summary>
    private void CompleteIfFinished()
    {
        if (
            Status == BookingStatus.Confirmed
            && !_sessions.Exists(s => s.Status == SessionStatus.Scheduled)
        )
        {
            Status = BookingStatus.Completed;
        }
    }

    /// <summary>
    /// Huỷ buổi <see cref="SessionStatus.Scheduled"/> (chỉ buổi bắt đầu sau <paramref name="startingAfter"/> nếu có);
    /// trả về tổng tiền đang giữ của các buổi đó (chuyển <see cref="PayoutStatus.Refunded"/>).
    /// </summary>
    private decimal CancelScheduledSessions(DateTimeOffset? startingAfter = null)
    {
        var refund = 0m;
        foreach (
            var session in _sessions.Where(s =>
                s.Status == SessionStatus.Scheduled
                && (startingAfter is null || s.StartsAt > startingAfter)
            )
        )
        {
            refund += session.Cancel();
        }

        return refund;
    }

    private void EnsureStatus(BookingStatus expected)
    {
        if (Status != expected)
        {
            throw InvalidStatus();
        }
    }

    private static DomainException InvalidStatus() =>
        new("booking.invalid_status", DomainMessages.BookingInvalidStatus);
}
