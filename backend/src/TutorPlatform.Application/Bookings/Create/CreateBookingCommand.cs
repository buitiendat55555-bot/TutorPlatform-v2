using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Coupons;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Tutors.Public;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.GroupClasses;

namespace TutorPlatform.Application.Bookings.Create;

/// <summary>
/// Học viên đặt lịch với gia sư đã duyệt (D3): <see cref="Weeks"/> bỏ trống/1 là đơn lẻ, 2–12 là định kỳ mỗi tuần cùng
/// giờ địa phương. Lịch tạo ở trạng thái <c>AwaitingPayment</c> (giữ chỗ chờ thanh toán — P1); trả xong mới
/// chuyển <c>Pending</c> chờ gia sư xác nhận.
/// </summary>
/// <param name="TutorId">Id hồ sơ gia sư (như trong kết quả tìm kiếm).</param>
/// <param name="StartsAt">Giờ bắt đầu buổi đầu (ISO 8601, có offset).</param>
/// <param name="CouponCode">Mã giảm giá tuỳ chọn; kiểm hợp lệ và giữ lượt trong cùng giao dịch với việc tạo lịch.</param>
public sealed record CreateBookingCommand(
    Guid TutorId,
    Guid SubjectId,
    Guid GradeLevelId,
    BookingMode Mode,
    DateTimeOffset StartsAt,
    int DurationMinutes,
    int? Weeks,
    string? CouponCode = null
) : ICommand<Result<BookingDto>>;

public sealed class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
        RuleFor(x => x.TutorId).NotEmpty().WithMessage(Messages.BookingTutorRequired);
        RuleFor(x => x.SubjectId).NotEmpty().WithMessage(Messages.BookingSubjectRequired);
        RuleFor(x => x.GradeLevelId).NotEmpty().WithMessage(Messages.BookingGradeLevelRequired);
        RuleFor(x => x.Mode).IsInEnum().WithMessage(Messages.BookingModeInvalid);
        RuleFor(x => x.CouponCode)
            .MaximumLength(ValidateCouponQueryValidator.CodeInputMaxLength)
            .WithMessage(
                TutorValidation.Format(
                    Messages.CouponCodeTooLong,
                    ValidateCouponQueryValidator.CodeInputMaxLength
                )
            );
        RuleFor(x => x.StartsAt)
            .NotEqual(default(DateTimeOffset))
            .WithMessage(Messages.BookingStartRequired);
        RuleFor(x => x.DurationMinutes)
            .Must(d =>
                d >= BookingPolicy.MinDurationMinutes
                && d <= BookingPolicy.MaxDurationMinutes
                && d % BookingPolicy.DurationStepMinutes == 0
            )
            .WithMessage(
                TutorValidation.Format(
                    Messages.BookingDurationInvalid,
                    BookingPolicy.MinDurationMinutes,
                    BookingPolicy.MaxDurationMinutes
                )
            );
        RuleFor(x => x.Weeks)
            .InclusiveBetween(1, BookingPolicy.MaxWeeks)
            .When(x => x.Weeks is not null)
            .WithMessage(
                TutorValidation.Format(Messages.BookingWeeksInvalid, BookingPolicy.MaxWeeks)
            );
    }
}

public sealed class CreateBookingCommandHandler(
    ITutorProfileRepository tutors,
    IBookingRepository bookings,
    IUnitOfWork unitOfWork,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    BookingSettings settings,
    CouponRedeemer? coupons = null
) : ICommandHandler<CreateBookingCommand, Result<BookingDto>>
{
    public async ValueTask<Result<BookingDto>> Handle(
        CreateBookingCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } studentId)
        {
            return AuthErrors.Unauthenticated;
        }

        // Chỉ gia sư công khai (đã duyệt, tài khoản không bị khoá) nhận đặt lịch; còn lại 404 như hồ sơ công khai.
        if (
            !await PublicTutors.ExistsAsync(db, users, executor, command.TutorId, cancellationToken)
        )
        {
            return BookingErrors.TutorNotFound;
        }

        var tutor = await tutors.GetByIdAsync(command.TutorId, cancellationToken);
        if (tutor is null)
        {
            return BookingErrors.TutorNotFound;
        }

        Booking booking;
        try
        {
            booking = Booking.Create(
                studentId,
                tutor,
                command.SubjectId,
                command.GradeLevelId,
                command.Mode,
                command.StartsAt.ToUniversalTime(),
                command.DurationMinutes,
                command.Weeks ?? 1,
                timeProvider.GetUtcNow(),
                settings.TimeZone
            );
        }
        catch (DomainException ex)
        {
            return BookingErrors.FromDomain(ex);
        }

        // Khoá lịch của gia sư + học viên (advisory lock tới hết giao dịch) rồi mới kiểm trùng và lưu: các lệnh đặt song
        // song cho cùng gia sư/học viên chạy tuần tự nên bên sau thấy buổi đã commit của bên trước → 409 rõ ràng. Không
        // khoá thì nhiều INSERT cùng khung giờ chờ nhau trên index GiST của exclusion constraint và PostgreSQL huỷ
        // bằng deadlock 40P01 (trước đây lọt ra 500). Exclusion constraint (D1) vẫn là chốt cuối.
        var saved = await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await bookings.LockSchedulesAsync(tutor.Id, studentId, ct);
                // Trong khoá theo học viên nên hai lệnh đặt song song của cùng học viên không cùng lọt giới hạn.
                if (await PendingLimitErrorAsync(tutor.Id, studentId, ct) is { } limit)
                {
                    return Result.Failure(limit);
                }

                if (await FindConflictAsync(booking, tutor.Id, studentId, ct) is { } conflict)
                {
                    return Result.Failure(conflict);
                }

                if (!string.IsNullOrWhiteSpace(command.CouponCode))
                {
                    if (coupons is null)
                    {
                        throw new InvalidOperationException("Chưa đăng ký CouponRedeemer.");
                    }

                    var redeemed = await coupons.RedeemAsync(booking, command.CouponCode, ct);
                    if (redeemed.IsFailure)
                    {
                        return Result.Failure(redeemed.Error!);
                    }
                }

                db.Add(booking);
                try
                {
                    await db.SaveChangesAsync(ct);
                }
                catch (ExclusionConstraintViolationException)
                {
                    return Result.Failure(BookingErrors.SlotTaken);
                }
                catch (TransientDatabaseConflictException)
                {
                    // Deadlock/serialization còn sót (vd. đụng thao tác khác trên cùng dòng): 409 để client thử lại.
                    return Result.Failure(BookingErrors.ConcurrencyConflict);
                }

                return Result.Success();
            },
            cancellationToken
        );
        if (saved.Error is { } error)
        {
            return error;
        }

        var loaded = await BookingReader.LoadAsync(
            db,
            users,
            executor,
            booking.Id,
            timeProvider.GetUtcNow(),
            settings.Policy,
            cancellationToken
        );
        return loaded!.Value.Dto;
    }

    /// <summary>
    /// Chống chiếm giữ lịch gia sư bằng lịch chờ: học viên giữ tối đa <c>MaxPendingPerStudent</c> lịch chờ, và tối đa
    /// <c>MaxPendingPerTutor</c> (mặc định 1) với cùng gia sư — tính cả lịch đang giữ chỗ chờ thanh toán
    /// (<see cref="BookingStatus.AwaitingPayment"/>). Lịch đã quá hạn (<see cref="Booking.IsExpiredAt"/>)
    /// mà job chưa kịp chuyển Expired thì không tính.
    /// </summary>
    private async Task<Error?> PendingLimitErrorAsync(
        Guid tutorId,
        Guid studentId,
        CancellationToken cancellationToken
    )
    {
        var policy = settings.Policy;
        var now = timeProvider.GetUtcNow();
        var createdAfter = now - policy.PaymentTimeout;
        var paidAfter = now - policy.PendingTtl;
        var pendingTutors = await executor.ToListAsync(
            db.Bookings.Where(b =>
                    b.StudentId == studentId
                    && (
                        (b.Status == BookingStatus.AwaitingPayment && b.CreatedAt > createdAfter)
                        || (
                            b.Status == BookingStatus.Pending
                            && (b.PaidAt ?? b.CreatedAt) > paidAfter
                        )
                    )
                    && !b.Sessions.Any(s => s.StartsAt <= now)
                )
                .Select(b => b.TutorProfileId),
            cancellationToken
        );
        if (pendingTutors.Count(id => id == tutorId) >= policy.MaxPendingPerTutor)
        {
            return BookingErrors.PendingWithTutorExists;
        }

        return pendingTutors.Count >= policy.MaxPendingPerStudent
            ? BookingErrors.TooManyPending(policy.MaxPendingPerStudent)
            : null;
    }

    private async Task<Error?> FindConflictAsync(
        Booking booking,
        Guid tutorId,
        Guid studentId,
        CancellationToken cancellationToken
    )
    {
        var sessions = booking.Sessions.Select(s => new Interval(s.StartsAt, s.EndsAt)).ToList();
        var rangeStart = sessions.Min(s => s.StartsAt);
        var rangeEnd = sessions.Max(s => s.EndsAt);

        var tutorBusy = await executor.ToListAsync(
            db.BookingSessions.Where(s =>
                    s.TutorProfileId == tutorId
                    && s.Status == SessionStatus.Scheduled
                    && s.StartsAt < rangeEnd
                    && s.EndsAt > rangeStart
                )
                .Select(s => new Interval(s.StartsAt, s.EndsAt)),
            cancellationToken
        );
        // Lớp học nhóm còn mở của gia sư cũng chiếm lịch (Đợt 3, cùng khoá lịch gia sư).
        tutorBusy.AddRange(
            await executor.ToListAsync(
                db.GroupClasses.Where(g =>
                        g.TutorProfileId == tutorId
                        && g.Status == GroupClassStatus.Open
                        && g.StartsAt < rangeEnd
                        && g.EndsAt > rangeStart
                    )
                    .Select(g => new Interval(g.StartsAt, g.EndsAt)),
                cancellationToken
            )
        );
        if (Overlaps(sessions, tutorBusy))
        {
            return BookingErrors.SlotTaken;
        }

        var studentBusy = await executor.ToListAsync(
            from s in db.BookingSessions
            join b in db.Bookings on s.BookingId equals b.Id
            where
                b.StudentId == studentId
                && s.Status == SessionStatus.Scheduled
                && s.StartsAt < rangeEnd
                && s.EndsAt > rangeStart
            select new Interval(s.StartsAt, s.EndsAt),
            cancellationToken
        );
        studentBusy.AddRange(
            await executor.ToListAsync(
                db.GroupClasses.Where(g =>
                        g.Status == GroupClassStatus.Open
                        && g.StartsAt < rangeEnd
                        && g.EndsAt > rangeStart
                        && g.Enrollments.Any(e =>
                            e.StudentId == studentId && e.Status == GroupEnrollmentStatus.Active
                        )
                    )
                    .Select(g => new Interval(g.StartsAt, g.EndsAt)),
                cancellationToken
            )
        );
        return Overlaps(sessions, studentBusy) ? BookingErrors.StudentConflict : null;
    }

    private static bool Overlaps(List<Interval> wanted, List<Interval> busy) =>
        wanted.Exists(w => busy.Exists(b => w.StartsAt < b.EndsAt && b.StartsAt < w.EndsAt));

    private sealed record Interval(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
}
