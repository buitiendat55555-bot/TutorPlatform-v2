using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Coupons;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Tutors.Public;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Bookings.Actions;

/// <summary>Phụ thuộc chung của các thao tác đổi trạng thái lịch đặt.</summary>
public sealed class BookingActionContext(
    IBookingRepository bookings,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    BookingSettings settings,
    IUnitOfWork unitOfWork,
    EscrowLedger escrow,
    BookingNotifier notifier,
    IGamificationService gamification,
    CouponRedeemer? coupons = null
)
{
    public IBookingRepository Bookings { get; } = bookings;

    public IAppDbContext Db { get; } = db;

    public IUserDirectory Users { get; } = users;

    public IQueryExecutor Executor { get; } = executor;

    public ICurrentUser CurrentUser { get; } = currentUser;

    public TimeProvider TimeProvider { get; } = timeProvider;

    public BookingSettings Settings { get; } = settings;

    public IUnitOfWork UnitOfWork { get; } = unitOfWork;

    public EscrowLedger Escrow { get; } = escrow;

    public BookingNotifier Notifier { get; } = notifier;

    public IGamificationService Gamification { get; } = gamification;

    /// <summary>Trả lượt mã giảm giá khi lịch kết thúc mà chưa thanh toán (null: không có dịch vụ — vd. test).</summary>
    public CouponRedeemer? Coupons { get; } = coupons;
}

/// <summary>Command nhắm vào một booking.</summary>
public interface IBookingCommand : ICommand<Result<BookingDto>>
{
    Guid BookingId { get; }
}

/// <summary>
/// Khung chung cho thao tác trên một booking: xác định người gọi là học viên hay gia sư của booking (khác → 404, chống
/// IDOR), gọi phương thức miền (lỗi miền → 400/404/409 theo <see cref="BookingErrors.FromDomain"/>), rồi trong MỘT giao
/// dịch: lưu booking (xmin lệch → 409 <c>booking.concurrency_conflict</c>) và ghi journal hoàn tiền Escrow → Available
/// học viên đúng số tiền phương thức miền trả về (P5; 0 ⇒ không ghi). Trả chi tiết mới.
/// </summary>
public abstract class BookingActionHandler<TCommand>(BookingActionContext context)
    : ICommandHandler<TCommand, Result<BookingDto>>
    where TCommand : IBookingCommand
{
    /// <summary>Học viên của booking được làm thao tác này không (mặc định chỉ gia sư).</summary>
    protected virtual bool StudentAllowed => false;

    protected BookingActionContext Context { get; } = context;

    /// <summary>Lịch ĐÃ thanh toán kết thúc bởi thao tác này có trả lượt mã giảm giá không (lỗi phía gia sư/hệ thống).</summary>
    protected virtual bool ReleasesPaidCoupon(BookingParty party) => false;

    public async ValueTask<Result<BookingDto>> Handle(
        TCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (Context.CurrentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var booking = await Context.Bookings.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return BookingErrors.NotFound;
        }

        BookingParty party;
        if (StudentAllowed && booking.StudentId == userId)
        {
            party = BookingParty.Student;
        }
        else
        {
            var tutorId = await Context.Executor.FirstOrDefaultAsync(
                Context.Db.TutorProfiles.Where(p => p.UserId == userId).Select(p => (Guid?)p.Id),
                cancellationToken
            );
            if (tutorId != booking.TutorProfileId)
            {
                return BookingErrors.NotFound;
            }

            party = BookingParty.Tutor;
        }

        if (await CheckAsync(booking, party, cancellationToken) is { } rejected)
        {
            return rejected;
        }

        decimal refund;
        try
        {
            refund = Apply(booking, party, command, Context.TimeProvider.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return BookingErrors.FromDomain(ex);
        }

        Result saved;
        try
        {
            saved = await Context.UnitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    // Thông báo thêm vào cùng giao dịch: rollback ⇒ không lưu, không đẩy.
                    await NotifyAsync(booking, party, command, refund, ct);
                    await Context.Db.SaveChangesAsync(ct);
                    var refunded = await Context.Escrow.RefundAsync(booking, refund, ct);
                    if (refunded.IsSuccess && Context.Coupons is { } coupons)
                    {
                        // Lịch chưa thanh toán bị huỷ ⇒ trả lượt mã giảm giá; lịch đã trả chỉ trả khi gia sư từ chối.
                        await coupons.ReleaseAsync(booking, ct, ReleasesPaidCoupon(party));
                    }

                    return refunded;
                },
                cancellationToken
            );
        }
        catch (ConcurrencyConflictException)
        {
            return BookingErrors.ConcurrencyConflict;
        }

        if (saved.IsFailure)
        {
            return saved.Error!;
        }

        var loaded = await BookingReader.LoadAsync(
            Context.Db,
            Context.Users,
            Context.Executor,
            booking.Id,
            Context.TimeProvider.GetUtcNow(),
            Context.Settings.Policy,
            cancellationToken
        );
        return loaded!.Value.Dto;
    }

    /// <summary>Kiểm tra cần dữ liệu ngoài aggregate trước khi gọi phương thức miền (mặc định không có).</summary>
    protected virtual ValueTask<Error?> CheckAsync(
        Booking booking,
        BookingParty party,
        CancellationToken cancellationToken
    ) => ValueTask.FromResult<Error?>(null);

    /// <summary>Thông báo cho bên liên quan sau khi đổi trạng thái (mặc định không có), trong giao dịch trước khi lưu.</summary>
    protected virtual Task NotifyAsync(
        Booking booking,
        BookingParty party,
        TCommand command,
        decimal refund,
        CancellationToken cancellationToken
    ) => Task.CompletedTask;

    /// <summary>Gọi phương thức miền; trả về số tiền cần hoàn cho học viên (0 nếu không có).</summary>
    protected abstract decimal Apply(
        Booking booking,
        BookingParty party,
        TCommand command,
        DateTimeOffset now
    );
}

/// <summary>Gia sư xác nhận lịch đang chờ.</summary>
public sealed record ConfirmBookingCommand(Guid BookingId) : IBookingCommand;

public sealed class ConfirmBookingCommandHandler(BookingActionContext context)
    : BookingActionHandler<ConfirmBookingCommand>(context)
{
    /// <summary>
    /// Gia sư chỉ xác nhận được khi hồ sơ vẫn công khai (đã duyệt, tài khoản không bị khoá) — access token cũ của tài
    /// khoản vừa bị khoá vẫn còn hạn tới 15 phút.
    /// </summary>
    protected override async ValueTask<Error?> CheckAsync(
        Booking booking,
        BookingParty party,
        CancellationToken cancellationToken
    ) =>
        await PublicTutors.ExistsAsync(
            Context.Db,
            Context.Users,
            Context.Executor,
            booking.TutorProfileId,
            cancellationToken
        )
            ? null
            : BookingErrors.TutorNotPublic;

    protected override decimal Apply(
        Booking booking,
        BookingParty party,
        ConfirmBookingCommand command,
        DateTimeOffset now
    )
    {
        booking.Confirm(now, Context.Settings.Policy);
        return 0m;
    }

    protected override Task NotifyAsync(
        Booking booking,
        BookingParty party,
        ConfirmBookingCommand command,
        decimal refund,
        CancellationToken cancellationToken
    ) =>
        Context.Notifier.NotifyAsync(
            booking,
            NotificationType.BookingConfirmed,
            BookingRecipients.Student,
            cancellationToken: cancellationToken
        );
}

/// <summary>Body của từ chối/huỷ lịch.</summary>
public sealed record BookingReasonRequest(string? Reason);

/// <summary>Gia sư từ chối lịch đang chờ (lý do tuỳ chọn).</summary>
public sealed record RejectBookingCommand(Guid BookingId, string? Reason) : IBookingCommand;

public sealed class RejectBookingCommandValidator : AbstractValidator<RejectBookingCommand>
{
    public RejectBookingCommandValidator() =>
        RuleFor(x => x.Reason).Must(BookingReasons.WithinLimit).WithMessage(BookingReasons.TooLong);
}

public sealed class RejectBookingCommandHandler(BookingActionContext context)
    : BookingActionHandler<RejectBookingCommand>(context)
{
    protected override bool ReleasesPaidCoupon(BookingParty party) => true;

    protected override decimal Apply(
        Booking booking,
        BookingParty party,
        RejectBookingCommand command,
        DateTimeOffset now
    ) => booking.Reject(command.Reason);

    protected override Task NotifyAsync(
        Booking booking,
        BookingParty party,
        RejectBookingCommand command,
        decimal refund,
        CancellationToken cancellationToken
    ) =>
        Context.Notifier.NotifyAsync(
            booking,
            NotificationType.BookingRejected,
            BookingRecipients.Student,
            new NotificationArgs { Reason = command.Reason, RefundAmount = refund },
            cancellationToken
        );
}

/// <summary>
/// Học viên hoặc gia sư huỷ lịch theo chính sách D6 (học viên: lịch đã xác nhận cần còn ≥ <c>FreeCancellationHours</c>
/// giờ; gia sư: bắt buộc lý do).
/// </summary>
public sealed record CancelBookingCommand(Guid BookingId, string? Reason) : IBookingCommand;

public sealed class CancelBookingCommandValidator : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingCommandValidator() =>
        RuleFor(x => x.Reason).Must(BookingReasons.WithinLimit).WithMessage(BookingReasons.TooLong);
}

public sealed class CancelBookingCommandHandler(BookingActionContext context)
    : BookingActionHandler<CancelBookingCommand>(context)
{
    protected override bool StudentAllowed => true;

    protected override decimal Apply(
        Booking booking,
        BookingParty party,
        CancelBookingCommand command,
        DateTimeOffset now
    ) => booking.Cancel(party, command.Reason, now, Context.Settings.Policy);

    /// <summary>Báo bên còn lại; gia sư chỉ được báo khi lịch đã thanh toán (lịch chưa trả gia sư chưa từng được báo).</summary>
    protected override Task NotifyAsync(
        Booking booking,
        BookingParty party,
        CancelBookingCommand command,
        decimal refund,
        CancellationToken cancellationToken
    )
    {
        var recipient =
            party == BookingParty.Student
                ? (booking.PaidAt is null ? BookingRecipients.None : BookingRecipients.Tutor)
                : BookingRecipients.Student;
        return Context.Notifier.NotifyAsync(
            booking,
            NotificationType.BookingCancelled,
            recipient,
            new NotificationArgs { Reason = command.Reason, RefundAmount = refund },
            cancellationToken
        );
    }
}

/// <summary>Gia sư đánh dấu buổi đã học (sau giờ kết thúc, lịch đã xác nhận — D7).</summary>
public sealed record CompleteBookingSessionCommand(Guid BookingId, Guid SessionId)
    : IBookingCommand;

public sealed class CompleteBookingSessionCommandHandler(BookingActionContext context)
    : BookingActionHandler<CompleteBookingSessionCommand>(context)
{
    protected override decimal Apply(
        Booking booking,
        BookingParty party,
        CompleteBookingSessionCommand command,
        DateTimeOffset now
    )
    {
        booking.CompleteSession(command.SessionId, now, Context.Settings.Policy);
        return 0m;
    }

    /// <summary>Cộng XP cho học viên và gia sư (idempotent theo id buổi), cùng giao dịch với lần lưu buổi hoàn thành.</summary>
    protected override Task NotifyAsync(
        Booking booking,
        BookingParty party,
        CompleteBookingSessionCommand command,
        decimal refund,
        CancellationToken cancellationToken
    ) =>
        Context.Gamification.AwardSessionCompletedAsync(
            Context.Db,
            Context.Executor,
            booking,
            command.SessionId,
            cancellationToken
        );
}

/// <summary>Gia sư đánh dấu học viên vắng mặt (sau giờ kết thúc, lịch đã xác nhận — D7).</summary>
public sealed record MarkBookingSessionNoShowCommand(Guid BookingId, Guid SessionId)
    : IBookingCommand;

public sealed class MarkBookingSessionNoShowCommandHandler(BookingActionContext context)
    : BookingActionHandler<MarkBookingSessionNoShowCommand>(context)
{
    protected override decimal Apply(
        Booking booking,
        BookingParty party,
        MarkBookingSessionNoShowCommand command,
        DateTimeOffset now
    )
    {
        booking.MarkNoShow(command.SessionId, now, Context.Settings.Policy);
        return 0m;
    }
}

internal static class BookingReasons
{
    public static string TooLong { get; } =
        TutorValidation.Format(Messages.BookingReasonTooLong, BookingPolicy.ReasonMaxLength);

    public static bool WithinLimit(string? reason) =>
        reason is null || reason.Trim().Length <= BookingPolicy.ReasonMaxLength;
}
