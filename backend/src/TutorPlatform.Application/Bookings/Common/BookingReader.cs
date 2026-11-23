using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Bookings.Common;

/// <summary>Truy vấn đọc lịch đặt (chiếu sẵn tên hai bên, môn, cấp) dùng chung cho query và kết quả của command.</summary>
internal static class BookingReader
{
    public static IQueryable<BookingRow> Rows(
        IAppDbContext db,
        IUserDirectory users,
        DateTimeOffset now
    ) =>
        from b in db.Bookings
        join t in db.TutorProfiles on b.TutorProfileId equals t.Id
        join tu in users.Users on t.UserId equals tu.Id
        join su in users.Users on b.StudentId equals su.Id
        join s in db.Subjects on b.SubjectId equals s.Id
        join g in db.GradeLevels on b.GradeLevelId equals g.Id
        select new BookingRow
        {
            Id = b.Id,
            Type = b.Type,
            Mode = b.Mode,
            Status = b.Status,
            StudentId = b.StudentId,
            StudentName = su.FullName,
            StudentAvatarKey = su.AvatarKey,
            TutorId = b.TutorProfileId,
            TutorUserId = t.UserId,
            TutorName = tu.FullName,
            TutorAvatarKey = tu.AvatarKey,
            SubjectId = b.SubjectId,
            SubjectName = s.Name,
            GradeLevelId = b.GradeLevelId,
            GradeLevelName = g.Name,
            HourlyRate = b.HourlyRate,
            TotalAmount = b.TotalAmount,
            DiscountAmount = b.DiscountAmount,
            CouponCode = b.CouponCode,
            RejectionReason = b.RejectionReason,
            CancelReason = b.CancelReason,
            CancelledBy = b.CancelledBy,
            CancelledAt = b.CancelledAt,
            CreatedAt = b.CreatedAt,
            NextSessionStartsAt = db
                .BookingSessions.Where(x =>
                    x.BookingId == b.Id && x.Status == SessionStatus.Scheduled
                )
                .Min(x => (DateTimeOffset?)x.StartsAt),
            SessionCount = db.BookingSessions.Count(x => x.BookingId == b.Id),
            HasReview = db.Reviews.Any(r => r.BookingId == b.Id),
            NextSessionId = db
                .BookingSessions.Where(x =>
                    x.BookingId == b.Id && x.Status == SessionStatus.Scheduled
                )
                .OrderBy(x => x.StartsAt)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefault(),
            NextSessionEndsAt = db
                .BookingSessions.Where(x =>
                    x.BookingId == b.Id && x.Status == SessionStatus.Scheduled
                )
                .OrderBy(x => x.StartsAt)
                .Select(x => (DateTimeOffset?)x.EndsAt)
                .FirstOrDefault(),
            NextUpcomingStartsAt = db
                .BookingSessions.Where(x =>
                    x.BookingId == b.Id && x.Status == SessionStatus.Scheduled && x.StartsAt > now
                )
                .Min(x => (DateTimeOffset?)x.StartsAt),
        };

    /// <summary>Chi tiết một booking kèm buổi học; <c>null</c> nếu không có.</summary>
    public static async Task<(BookingRow Row, BookingDto Dto)?> LoadAsync(
        IAppDbContext db,
        IUserDirectory users,
        IQueryExecutor executor,
        Guid bookingId,
        DateTimeOffset now,
        BookingPolicy policy,
        CancellationToken cancellationToken
    )
    {
        var row = await executor.FirstOrDefaultAsync(
            Rows(db, users, now).Where(r => r.Id == bookingId),
            cancellationToken
        );
        if (row is null)
        {
            return null;
        }

        var sessions = await executor.ToListAsync(
            db.BookingSessions.Where(s => s.BookingId == bookingId)
                .OrderBy(s => s.StartsAt)
                .Select(s => new BookingSessionDto(
                    s.Id,
                    s.StartsAt,
                    s.EndsAt,
                    0,
                    s.Amount,
                    s.Status,
                    s.PayoutStatus,
                    s.ReleaseAfter,
                    s.CompletedAt,
                    s.CompletedAutomatically,
                    s.DiscountAmount
                )),
            cancellationToken
        );

        // Thời lượng tính trong bộ nhớ (không dịch phép trừ thời gian sang SQL).
        var withDuration = sessions
            .Select(s => s with { DurationMinutes = (int)(s.EndsAt - s.StartsAt).TotalMinutes })
            .ToList();
        return (row, ToDto(row, withDuration, policy));
    }

    /// <summary>Mốc hết hạn giữ chỗ chờ thanh toán; <c>null</c> khi lịch không còn ở trạng thái chờ thanh toán.</summary>
    public static DateTimeOffset? PaymentExpiresAt(
        BookingStatus status,
        DateTimeOffset createdAt,
        BookingPolicy policy
    ) => status == BookingStatus.AwaitingPayment ? createdAt + policy.PaymentTimeout : null;

    /// <summary>
    /// Mốc muộn nhất học viên huỷ miễn phí (buổi sắp tới sớm nhất trừ cửa sổ huỷ); <c>null</c> khi lịch chưa xác nhận hoặc
    /// không còn buổi sắp tới.
    /// </summary>
    public static DateTimeOffset? CancellableUntil(
        BookingStatus status,
        DateTimeOffset? nextUpcomingStartsAt,
        BookingPolicy policy
    ) =>
        status == BookingStatus.Confirmed && nextUpcomingStartsAt is { } next
            ? next - policy.FreeCancellationWindow
            : null;

    private static BookingDto ToDto(
        BookingRow r,
        IReadOnlyList<BookingSessionDto> sessions,
        BookingPolicy policy
    ) =>
        new(
            r.Id,
            r.Type,
            r.Mode,
            r.Status,
            r.StudentId,
            r.StudentName,
            r.TutorId,
            r.TutorName,
            r.SubjectId,
            r.SubjectName,
            r.GradeLevelId,
            r.GradeLevelName,
            r.HourlyRate,
            r.TotalAmount,
            r.RejectionReason,
            r.CancelReason,
            r.CancelledBy,
            r.CancelledAt,
            r.CreatedAt,
            sessions,
            r.HasReview,
            PaymentExpiresAt(r.Status, r.CreatedAt, policy),
            CancellableUntil(r.Status, r.NextUpcomingStartsAt, policy),
            AvatarUrls.ForUser(r.StudentId, r.StudentAvatarKey),
            AvatarUrls.ForTutor(r.TutorId, r.TutorAvatarKey),
            r.DiscountAmount,
            r.CouponCode
        );
}

/// <summary>Dòng chiếu dạng member-init để EF lọc/sắp xếp tiếp được theo thuộc tính.</summary>
internal sealed class BookingRow
{
    public Guid Id { get; init; }

    public BookingType Type { get; init; }

    public BookingMode Mode { get; init; }

    public BookingStatus Status { get; init; }

    public Guid StudentId { get; init; }

    public string StudentName { get; init; } = string.Empty;

    public string? StudentAvatarKey { get; init; }

    public Guid TutorId { get; init; }

    public Guid TutorUserId { get; init; }

    public string TutorName { get; init; } = string.Empty;

    public string? TutorAvatarKey { get; init; }

    public Guid SubjectId { get; init; }

    public string SubjectName { get; init; } = string.Empty;

    public Guid GradeLevelId { get; init; }

    public string GradeLevelName { get; init; } = string.Empty;

    public decimal HourlyRate { get; init; }

    public decimal TotalAmount { get; init; }

    public decimal DiscountAmount { get; init; }

    public string? CouponCode { get; init; }

    public string? RejectionReason { get; init; }

    public string? CancelReason { get; init; }

    public BookingParty? CancelledBy { get; init; }

    public DateTimeOffset? CancelledAt { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? NextSessionStartsAt { get; init; }

    public int SessionCount { get; init; }

    public bool HasReview { get; init; }

    public Guid? NextSessionId { get; init; }

    public DateTimeOffset? NextSessionEndsAt { get; init; }

    /// <summary>Buổi chờ học sớm nhất còn ở tương lai (mốc tính hạn huỷ).</summary>
    public DateTimeOffset? NextUpcomingStartsAt { get; init; }
}
