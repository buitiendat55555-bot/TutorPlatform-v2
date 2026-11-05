using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ledger;

namespace TutorPlatform.Application.Wallet;

/// <summary>Số dư ví của người dùng (VND): dùng được, đang giữ chờ buổi học, đang chờ duyệt rút.</summary>
public sealed record WalletDto(decimal Available, decimal Escrow, decimal WithdrawalHold);

/// <summary>
/// Một bút toán trên tài khoản của người dùng: <see cref="Amount"/> dương = cộng vào, âm = trừ;
/// <see cref="BalanceAfter"/> là số dư tài khoản <see cref="Account"/> ngay sau bút toán.
/// </summary>
public sealed record WalletTransactionDto(
    Guid Id,
    Guid JournalId,
    JournalType JournalType,
    LedgerAccountType Account,
    decimal Amount,
    decimal BalanceAfter,
    Guid? BookingId,
    Guid? WithdrawalId,
    string Description,
    DateTimeOffset CreatedAt
);

// ---------- Số dư ----------

/// <summary>Số dư ví của người gọi. Chưa có tài khoản ⇒ 0 (chỉ đọc, không tạo tài khoản).</summary>
public sealed record GetWalletQuery : IQuery<Result<WalletDto>>;

public sealed class GetWalletQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<GetWalletQuery, Result<WalletDto>>
{
    public async ValueTask<Result<WalletDto>> Handle(
        GetWalletQuery query,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var balances = await executor.ToListAsync(
            db.LedgerAccounts.Where(a => a.OwnerUserId == userId)
                .Select(a => new { a.Type, a.Balance }),
            cancellationToken
        );
        decimal Of(LedgerAccountType type) =>
            balances.Where(b => b.Type == type).Sum(b => b.Balance);
        return new WalletDto(
            Of(LedgerAccountType.Available),
            Of(LedgerAccountType.Escrow),
            Of(LedgerAccountType.WithdrawalHold)
        );
    }
}

// ---------- Lịch sử giao dịch ----------

/// <summary>Bút toán trên các tài khoản của người gọi, mới nhất trước, kèm loại journal và mô tả tiếng Việt.</summary>
public sealed record ListWalletTransactionsQuery(
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<WalletTransactionDto>>>;

public sealed class ListWalletTransactionsQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<ListWalletTransactionsQuery, Result<PagedResult<WalletTransactionDto>>>
{
    public async ValueTask<Result<PagedResult<WalletTransactionDto>>> Handle(
        ListWalletTransactionsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var rows =
            from e in db.LedgerEntries
            join a in db.LedgerAccounts on e.AccountId equals a.Id
            join j in db.Journals on e.JournalId equals j.Id
            where a.OwnerUserId == userId
            orderby j.CreatedAt descending, e.Id descending
            select new TransactionRow(
                e.Id,
                j.Id,
                j.Type,
                a.Type,
                e.Amount,
                e.BalanceAfter,
                j.BookingId,
                j.WithdrawalId,
                j.CreatedAt
            );

        var page = await rows.ToPagedResultAsync(
            new PageRequest(query.Page, query.PageSize),
            executor,
            cancellationToken
        );
        return new PagedResult<WalletTransactionDto>(
            page.Items.Select(r => new WalletTransactionDto(
                    r.Id,
                    r.JournalId,
                    r.JournalType,
                    r.Account,
                    r.Amount,
                    r.BalanceAfter,
                    r.BookingId,
                    r.WithdrawalId,
                    JournalDescriptions.For(r.JournalType, r.Amount),
                    r.CreatedAt
                ))
                .ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }

    private sealed record TransactionRow(
        Guid Id,
        Guid JournalId,
        JournalType JournalType,
        LedgerAccountType Account,
        decimal Amount,
        decimal BalanceAfter,
        Guid? BookingId,
        Guid? WithdrawalId,
        DateTimeOffset CreatedAt
    );
}

/// <summary>Mô tả hiển thị (tiếng Việt, từ resx) của một bút toán theo loại journal và chiều tiền.</summary>
public static class JournalDescriptions
{
    public static string For(JournalType type, decimal amount) =>
        type switch
        {
            JournalType.Deposit => Messages.JournalDeposit,
            JournalType.DepositToWallet => Messages.JournalDepositToWallet,
            JournalType.WalletPayment => Messages.JournalWalletPayment,
            JournalType.Refund => Messages.JournalRefund,
            JournalType.Release when amount > 0 => Messages.JournalReleaseIncome,
            JournalType.Release => Messages.JournalReleaseOut,
            JournalType.WithdrawalRequest => Messages.JournalWithdrawalRequest,
            JournalType.WithdrawalPaid => Messages.JournalWithdrawalPaid,
            JournalType.WithdrawalReturned => Messages.JournalWithdrawalReturned,
            _ => type.ToString(),
        };
}
