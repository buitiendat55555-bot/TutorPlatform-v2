using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Disputes;

// ---------- Học viên mở khiếu nại ----------

/// <summary>
/// Học viên của lịch khiếu nại một buổi đã hoàn thành/vắng mặt trong cửa sổ khiếu nại (P10): buổi →
/// <c>Disputed</c>, dừng giải ngân. Không phải lịch của mình/buổi không thuộc lịch → 404; buổi không chờ giải ngân hoặc
/// đã hết cửa sổ → 409 <c>dispute.window_closed</c>; buổi đã có khiếu nại → 409 <c>dispute.already_exists</c>.
/// </summary>
public sealed record OpenDisputeCommand(Guid BookingId, Guid SessionId, string? Reason)
    : ICommand<Result<DisputeDto>>;

public sealed class OpenDisputeCommandValidator : AbstractValidator<OpenDisputeCommand>
{
    public OpenDisputeCommandValidator() =>
        RuleFor(x => x.Reason)
            .Must(r =>
                !string.IsNullOrWhiteSpace(r) && r.Trim().Length <= SessionDispute.ReasonMaxLength
            )
            .WithMessage(
                TutorValidation.Format(
                    Messages.DisputeReasonInvalid,
                    SessionDispute.ReasonMaxLength
                )
            );
}

/// <summary>
/// Trong một giao dịch: nạp booking, kiểm chủ + khiếu nại sẵn có, <c>SessionDispute.Open</c>, lưu (đổi buổi ⇒ kiểm
/// <c>xmin</c> booking — song song với job giải ngân thì một bên nhận xung đột; unique <c>session_id</c> là chốt cuối).
/// </summary>
public sealed class OpenDisputeCommandHandler(
    IBookingRepository bookings,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    BookingNotifier notifier
) : ICommandHandler<OpenDisputeCommand, Result<DisputeDto>>
{
    public async ValueTask<Result<DisputeDto>> Handle(
        OpenDisputeCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        Result<Guid> opened;
        try
        {
            opened = await unitOfWork.ExecuteInTransactionAsync(
                ct => OpenAsync(command, userId, ct),
                cancellationToken
            );
        }
        catch (ConcurrencyConflictException)
        {
            return BookingErrors.ConcurrencyConflict;
        }
        catch (UniqueConstraintViolationException)
        {
            return DisputeErrors.AlreadyExists;
        }

        if (opened.IsFailure)
        {
            return opened.Error!;
        }

        return await DisputeQueries.LoadAsync(db, users, executor, opened.Value, cancellationToken);
    }

    private async Task<Result<Guid>> OpenAsync(
        OpenDisputeCommand command,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var booking = await bookings.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null || booking.StudentId != userId)
        {
            return BookingErrors.NotFound;
        }

        if (
            await executor.AnyAsync(
                db.SessionDisputes.Where(d =>
                    d.BookingId == booking.Id && d.SessionId == command.SessionId
                ),
                cancellationToken
            )
        )
        {
            return DisputeErrors.AlreadyExists;
        }

        SessionDispute dispute;
        try
        {
            dispute = SessionDispute.Open(
                booking,
                command.SessionId,
                userId,
                command.Reason,
                timeProvider.GetUtcNow()
            );
        }
        catch (DomainException ex)
        {
            return DisputeErrors.FromDomain(ex);
        }

        db.Add(dispute);
        // Gia sư + mọi admin (đang hoạt động) — số admin nhỏ nên chấp nhận một truy vấn vai trò.
        var args = new NotificationArgs
        {
            SessionId = command.SessionId,
            DisputeId = dispute.Id,
            StartsAt = booking.Sessions.FirstOrDefault(s => s.Id == command.SessionId)?.StartsAt,
        };
        await notifier.NotifyAsync(
            booking,
            NotificationType.DisputeOpened,
            BookingRecipients.Tutor,
            args,
            cancellationToken
        );
        var admins = await users.GetActiveIdsInRoleAsync(Roles.Admin, cancellationToken);
        await notifier.NotifyUsersAsync(
            booking,
            NotificationType.DisputeOpened,
            admins,
            args,
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        return dispute.Id;
    }
}

// ---------- Admin chốt khiếu nại ----------

/// <summary>
/// Admin chốt khiếu nại đang mở (P10): <c>release</c> ⇒ giải ngân cho gia sư như job (trừ phí nền tảng),
/// <c>refund</c> ⇒ hoàn Escrow → Available học viên; ghi chú bắt buộc. Không có → 404; đã xử lý → 409
/// <c>dispute.already_resolved</c>.
/// </summary>
public sealed record ResolveDisputeCommand(Guid DisputeId, string? Action, string? Note)
    : ICommand<Result<DisputeDto>>;

public sealed class ResolveDisputeCommandValidator : AbstractValidator<ResolveDisputeCommand>
{
    public ResolveDisputeCommandValidator()
    {
        RuleFor(x => x.Action)
            .Must(a => ResolveDisputeCommandHandler.ParseAction(a) is not null)
            .WithMessage(Messages.DisputeActionInvalid);
        RuleFor(x => x.Note)
            .Must(n =>
                !string.IsNullOrWhiteSpace(n) && n.Trim().Length <= SessionDispute.NoteMaxLength
            )
            .WithMessage(
                TutorValidation.Format(Messages.DisputeNoteInvalid, SessionDispute.NoteMaxLength)
            );
    }
}

/// <summary>
/// Trong một giao dịch: nạp khiếu nại + booking, <c>SessionDispute.Resolve</c>, lưu (xmin của khiếu nại và booking —
/// hai admin chốt song song thì bên sau nhận 409) rồi ghi journal tiền.
/// </summary>
public sealed class ResolveDisputeCommandHandler(
    IBookingRepository bookings,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    EscrowLedger escrow,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    BookingNotifier notifier
) : ICommandHandler<ResolveDisputeCommand, Result<DisputeDto>>
{
    public async ValueTask<Result<DisputeDto>> Handle(
        ResolveDisputeCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } adminId)
        {
            return AuthErrors.Unauthenticated;
        }

        Result resolved;
        try
        {
            resolved = await unitOfWork.ExecuteInTransactionAsync(
                ct => ResolveAsync(command, adminId, ct),
                cancellationToken
            );
        }
        catch (ConcurrencyConflictException)
        {
            return BookingErrors.ConcurrencyConflict;
        }

        if (resolved.IsFailure)
        {
            return resolved.Error!;
        }

        return await DisputeQueries.LoadAsync(
            db,
            users,
            executor,
            command.DisputeId,
            cancellationToken
        );
    }

    /// <summary><c>release</c>/<c>refund</c> (không phân biệt hoa thường, bỏ khoảng trắng) hoặc <c>null</c>.</summary>
    internal static DisputeResolution? ParseAction(string? action) =>
        action?.Trim().ToUpperInvariant() switch
        {
            "RELEASE" => DisputeResolution.Release,
            "REFUND" => DisputeResolution.Refund,
            _ => null,
        };

    private async Task<Result> ResolveAsync(
        ResolveDisputeCommand command,
        Guid adminId,
        CancellationToken cancellationToken
    )
    {
        var dispute = await executor.FirstOrDefaultAsync(
            db.SessionDisputes.Where(d => d.Id == command.DisputeId),
            cancellationToken
        );
        if (dispute is null)
        {
            return DisputeErrors.NotFound;
        }

        var booking = await bookings.GetByIdAsync(dispute.BookingId, cancellationToken);
        if (booking is null)
        {
            return DisputeErrors.NotFound;
        }

        if (ParseAction(command.Action) is not { } resolution)
        {
            return DisputeErrors.InvalidAction;
        }

        Domain.Bookings.BookingSession session;
        try
        {
            session = dispute.Resolve(
                booking,
                resolution,
                adminId,
                command.Note,
                timeProvider.GetUtcNow()
            );
        }
        catch (DomainException ex)
        {
            return DisputeErrors.FromDomain(ex);
        }

        await notifier.NotifyAsync(
            booking,
            NotificationType.DisputeResolved,
            BookingRecipients.Both,
            new NotificationArgs
            {
                Resolution = resolution,
                Amount = session.Amount,
                Reason = command.Note,
                SessionId = session.Id,
                StartsAt = session.StartsAt,
                DisputeId = dispute.Id,
            },
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        return resolution == DisputeResolution.Release
            ? await escrow.ReleaseAsync(booking, session, cancellationToken)
            : await escrow.RefundAsync(booking, session.PayableAmount, cancellationToken);
    }
}

// ---------- Admin xem danh sách ----------

/// <summary>Danh sách khiếu nại cho admin, mới nhất trước, lọc theo trạng thái.</summary>
public sealed record ListDisputesQuery(
    DisputeStatus? Status = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<DisputeDto>>>;

public sealed class ListDisputesQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<ListDisputesQuery, Result<PagedResult<DisputeDto>>>
{
    public async ValueTask<Result<PagedResult<DisputeDto>>> Handle(
        ListDisputesQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var disputes = query.Status is { } status
            ? db.SessionDisputes.Where(d => d.Status == status)
            : db.SessionDisputes;
        return await DisputeReader
            .Rows(disputes, db, users)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
    }
}

internal static class DisputeQueries
{
    public static async Task<Result<DisputeDto>> LoadAsync(
        IAppDbContext db,
        IUserDirectory users,
        IQueryExecutor executor,
        Guid disputeId,
        CancellationToken cancellationToken
    )
    {
        var dto = await executor.FirstOrDefaultAsync(
            DisputeReader.Rows(db.SessionDisputes.Where(d => d.Id == disputeId), db, users),
            cancellationToken
        );
        return dto is null ? DisputeErrors.NotFound : dto;
    }
}
