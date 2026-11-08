using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Wallet;
using TutorPlatform.Application.Withdrawals.Abstractions;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Withdrawals;

namespace TutorPlatform.Application.Withdrawals;

// ---------- Tạo yêu cầu rút ----------

/// <summary>
/// Học viên/gia sư yêu cầu rút <see cref="Amount"/> VND từ số dư Available về tài khoản ngân hàng (P11). Số tài khoản
/// KHÔNG được ghi log ở bất kỳ đâu.
/// </summary>
public sealed record CreateWithdrawalCommand(
    decimal Amount,
    string? BankName,
    string? BankAccount,
    string? AccountHolder
) : ICommand<Result<WithdrawalDto>>;

public sealed class CreateWithdrawalCommandValidator : AbstractValidator<CreateWithdrawalCommand>
{
    public CreateWithdrawalCommandValidator(WalletSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        RuleFor(x => x.Amount)
            .Must(a => a >= settings.MinWithdrawal && decimal.Truncate(a) == a)
            .WithMessage(
                TutorValidation.Format(
                    Messages.WithdrawalAmountInvalid,
                    TutorValidation.Vnd(settings.MinWithdrawal)
                )
            );
        RuleFor(x => x.BankName)
            .Must(n => IsText(n, Withdrawal.BankNameMaxLength))
            .WithMessage(
                TutorValidation.Format(
                    Messages.WithdrawalBankNameInvalid,
                    Withdrawal.BankNameMaxLength
                )
            );
        RuleFor(x => x.BankAccount)
            .Must(a =>
                a
                    is {
                        Length: >= WalletSettings.BankAccountMinLength
                            and <= WalletSettings.BankAccountMaxLength
                    }
                && a.All(char.IsAsciiDigit)
            )
            .WithMessage(
                TutorValidation.Format(
                    Messages.WithdrawalBankAccountInvalid,
                    WalletSettings.BankAccountMinLength,
                    WalletSettings.BankAccountMaxLength
                )
            );
        RuleFor(x => x.AccountHolder)
            .Must(n => IsText(n, Withdrawal.AccountHolderMaxLength))
            .WithMessage(
                TutorValidation.Format(
                    Messages.WithdrawalAccountHolderInvalid,
                    Withdrawal.AccountHolderMaxLength
                )
            );
    }

    private static bool IsText(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= maxLength;
}

/// <summary>
/// Trong một giao dịch: kiểm chưa có yêu cầu <c>Requested</c>, <c>Withdrawal.Create</c>, journal
/// <see cref="JournalType.WithdrawalRequest"/> (Available → WithdrawalHold, khoá tài khoản theo thứ tự id) — lưu yêu cầu
/// và tiền cùng lúc.
/// <list type="bullet">
/// <item>Không đủ số dư → 400 <c>wallet.insufficient_funds</c>, không tạo gì.</item>
/// <item>Đã có yêu cầu chờ duyệt → 409 <c>withdrawal.already_pending</c>; hai yêu cầu song song: bên sau chờ khoá tài
/// khoản rồi vấp unique một phần <c>ux_withdrawals_user_requested</c> → cũng 409.</item>
/// </list>
/// </summary>
public sealed class CreateWithdrawalCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ILedgerService ledger,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    WalletSettings settings
) : ICommandHandler<CreateWithdrawalCommand, Result<WithdrawalDto>>
{
    public async ValueTask<Result<WithdrawalDto>> Handle(
        CreateWithdrawalCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        Result<Guid> created;
        try
        {
            created = await unitOfWork.ExecuteInTransactionAsync(
                ct => CreateAsync(command, userId, ct),
                cancellationToken
            );
        }
        catch (UniqueConstraintViolationException)
        {
            return WithdrawalErrors.AlreadyPending;
        }
        catch (ConcurrencyConflictException)
        {
            return WalletErrors.ConcurrencyConflict;
        }

        if (created.IsFailure)
        {
            return created.Error!;
        }

        return await WithdrawalQueries.LoadOwnAsync(
            db,
            executor,
            created.Value,
            userId,
            cancellationToken
        );
    }

    private async Task<Result<Guid>> CreateAsync(
        CreateWithdrawalCommand command,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        if (
            await executor.AnyAsync(
                db.Withdrawals.Where(w =>
                    w.UserId == userId && w.Status == WithdrawalStatus.Requested
                ),
                cancellationToken
            )
        )
        {
            return WithdrawalErrors.AlreadyPending;
        }

        Withdrawal withdrawal;
        try
        {
            withdrawal = Withdrawal.Create(
                userId,
                command.Amount,
                command.BankName,
                command.BankAccount,
                command.AccountHolder,
                settings.MinWithdrawal,
                timeProvider.GetUtcNow()
            );
        }
        catch (DomainException ex)
        {
            return WithdrawalErrors.FromDomain(ex);
        }

        db.Add(withdrawal);
        // PostAsync lưu cả yêu cầu rút (FK của journal tới withdrawals) trong cùng giao dịch.
        var posted = await ledger.PostAsync(
            JournalType.WithdrawalRequest,
            [
                new LedgerLine(LedgerAccountKey.Available(userId), -withdrawal.Amount),
                new LedgerLine(LedgerAccountKey.WithdrawalHold(userId), withdrawal.Amount),
            ],
            new JournalReferences(WithdrawalId: withdrawal.Id),
            cancellationToken: cancellationToken
        );
        return posted.IsSuccess ? withdrawal.Id : posted.Error;
    }
}

// ---------- Chủ huỷ ----------

/// <summary>Chủ huỷ yêu cầu còn <c>Requested</c>: WithdrawalHold → Available. Của người khác/không có → 404.</summary>
public sealed record CancelWithdrawalCommand(Guid WithdrawalId) : ICommand<Result<WithdrawalDto>>;

public sealed class CancelWithdrawalCommandHandler(
    WithdrawalTransitions transitions,
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider timeProvider
) : ICommandHandler<CancelWithdrawalCommand, Result<WithdrawalDto>>
{
    public async ValueTask<Result<WithdrawalDto>> Handle(
        CancelWithdrawalCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var done = await transitions.RunAsync(
            command.WithdrawalId,
            ownerId: userId,
            w =>
            {
                w.Cancel(timeProvider.GetUtcNow());
                return WithdrawalTransitions.ReturnToAvailable(w);
            },
            cancellationToken
        );
        return done.IsFailure
            ? done.Error
            : await WithdrawalQueries.LoadOwnAsync(
                db,
                executor,
                command.WithdrawalId,
                userId,
                cancellationToken
            );
    }
}

// ---------- Admin duyệt / từ chối ----------

/// <summary>
/// Admin xác nhận đã chuyển khoản thủ công (P11): <c>Paid</c>, ghi admin + mã chuyển khoản (tuỳ chọn), WithdrawalHold →
/// PayoutClearing. Không có → 404; đã xử lý → 409 <c>withdrawal.invalid_status</c>.
/// </summary>
public sealed record ApproveWithdrawalCommand(Guid WithdrawalId, string? Reference)
    : ICommand<Result<AdminWithdrawalDto>>;

public sealed class ApproveWithdrawalCommandValidator : AbstractValidator<ApproveWithdrawalCommand>
{
    public ApproveWithdrawalCommandValidator() =>
        RuleFor(x => x.Reference)
            .Must(r => r is null || r.Trim().Length <= Withdrawal.PayoutReferenceMaxLength)
            .WithMessage(
                TutorValidation.Format(
                    Messages.WithdrawalReferenceInvalid,
                    Withdrawal.PayoutReferenceMaxLength
                )
            );
}

public sealed class ApproveWithdrawalCommandHandler(
    WithdrawalTransitions transitions,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    WalletSettings settings,
    INotificationService notifications
) : ICommandHandler<ApproveWithdrawalCommand, Result<AdminWithdrawalDto>>
{
    public async ValueTask<Result<AdminWithdrawalDto>> Handle(
        ApproveWithdrawalCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } adminId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (settings.PayoutsBlocked)
        {
            // Demo công khai với cổng giả lập: tiền giả, không bao giờ chi thật (từ chối/huỷ vẫn được).
            return WithdrawalErrors.SimulatedFunds;
        }

        var done = await transitions.RunAsync(
            command.WithdrawalId,
            ownerId: null,
            w =>
            {
                w.MarkPaid(adminId, timeProvider.GetUtcNow(), command.Reference);
                notifications.Notify(
                    w.UserId,
                    NotificationType.WithdrawalPaid,
                    new NotificationArgs { Amount = w.Amount, WithdrawalId = w.Id }
                );
                return
                [
                    new LedgerLine(LedgerAccountKey.WithdrawalHold(w.UserId), -w.Amount),
                    new LedgerLine(LedgerAccountKey.PayoutClearing, w.Amount),
                ];
            },
            cancellationToken,
            JournalType.WithdrawalPaid
        );
        return done.IsFailure
            ? done.Error
            : await WithdrawalQueries.LoadAdminAsync(
                db,
                users,
                executor,
                command.WithdrawalId,
                cancellationToken
            );
    }
}

/// <summary>Admin từ chối (lý do bắt buộc): <c>Rejected</c>, WithdrawalHold → Available.</summary>
public sealed record RejectWithdrawalCommand(Guid WithdrawalId, string? Reason)
    : ICommand<Result<AdminWithdrawalDto>>;

public sealed class RejectWithdrawalCommandValidator : AbstractValidator<RejectWithdrawalCommand>
{
    public RejectWithdrawalCommandValidator() =>
        RuleFor(x => x.Reason)
            .Must(r =>
                !string.IsNullOrWhiteSpace(r) && r.Trim().Length <= Withdrawal.ReasonMaxLength
            )
            .WithMessage(
                TutorValidation.Format(Messages.WithdrawalReasonInvalid, Withdrawal.ReasonMaxLength)
            );
}

public sealed class RejectWithdrawalCommandHandler(
    WithdrawalTransitions transitions,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    INotificationService notifications
) : ICommandHandler<RejectWithdrawalCommand, Result<AdminWithdrawalDto>>
{
    public async ValueTask<Result<AdminWithdrawalDto>> Handle(
        RejectWithdrawalCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } adminId)
        {
            return AuthErrors.Unauthenticated;
        }

        var done = await transitions.RunAsync(
            command.WithdrawalId,
            ownerId: null,
            w =>
            {
                w.Reject(adminId, command.Reason, timeProvider.GetUtcNow());
                notifications.Notify(
                    w.UserId,
                    NotificationType.WithdrawalRejected,
                    new NotificationArgs
                    {
                        Amount = w.Amount,
                        Reason = command.Reason,
                        WithdrawalId = w.Id,
                    }
                );
                return WithdrawalTransitions.ReturnToAvailable(w);
            },
            cancellationToken
        );
        return done.IsFailure
            ? done.Error
            : await WithdrawalQueries.LoadAdminAsync(
                db,
                users,
                executor,
                command.WithdrawalId,
                cancellationToken
            );
    }
}

/// <summary>
/// Khung chung cho chuyển trạng thái yêu cầu rút: trong một giao dịch khoá dòng yêu cầu (<c>FOR NO KEY UPDATE</c>) →
/// kiểm chủ (nếu có) → đổi trạng thái miền → journal tiền (lưu cả yêu cầu, kiểm xmin). Thứ tự khoá yêu cầu → tài khoản
/// cố định nên thao tác song song tuần tự hoá và bên sau nhận 409 <c>withdrawal.invalid_status</c>.
/// </summary>
public sealed class WithdrawalTransitions(
    IWithdrawalRepository withdrawals,
    ILedgerService ledger,
    IUnitOfWork unitOfWork
)
{
    /// <summary>Dòng sổ cái trả tiền đang giữ về Available của chủ yêu cầu.</summary>
    public static IReadOnlyCollection<LedgerLine> ReturnToAvailable(Withdrawal withdrawal)
    {
        ArgumentNullException.ThrowIfNull(withdrawal);
        return
        [
            new LedgerLine(LedgerAccountKey.WithdrawalHold(withdrawal.UserId), -withdrawal.Amount),
            new LedgerLine(LedgerAccountKey.Available(withdrawal.UserId), withdrawal.Amount),
        ];
    }

    /// <summary>
    /// Chạy <paramref name="transition"/> (đổi trạng thái, trả về dòng sổ cái) cho yêu cầu <paramref name="id"/>.
    /// <paramref name="ownerId"/> khác null mà không khớp → 404 như không tồn tại. Journal mặc định
    /// <see cref="JournalType.WithdrawalReturned"/>.
    /// </summary>
    public async Task<Result> RunAsync(
        Guid id,
        Guid? ownerId,
        Func<Withdrawal, IReadOnlyCollection<LedgerLine>> transition,
        CancellationToken cancellationToken,
        JournalType journalType = JournalType.WithdrawalReturned
    )
    {
        ArgumentNullException.ThrowIfNull(transition);
        try
        {
            return await unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    var withdrawal = await withdrawals.GetForUpdateAsync(id, ct);
                    if (withdrawal is null || (ownerId is { } owner && withdrawal.UserId != owner))
                    {
                        return Result.Failure(WithdrawalErrors.NotFound);
                    }

                    IReadOnlyCollection<LedgerLine> lines;
                    try
                    {
                        lines = transition(withdrawal);
                    }
                    catch (DomainException ex)
                    {
                        return Result.Failure(WithdrawalErrors.FromDomain(ex));
                    }

                    var posted = await ledger.PostAsync(
                        journalType,
                        lines,
                        new JournalReferences(WithdrawalId: withdrawal.Id),
                        cancellationToken: ct
                    );
                    return posted.IsSuccess ? Result.Success() : Result.Failure(posted.Error);
                },
                cancellationToken
            );
        }
        catch (ConcurrencyConflictException)
        {
            return WithdrawalErrors.ConcurrencyConflict;
        }
    }
}
