using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Admin.Finance;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Withdrawals;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// Đối soát tài chính (P13) bằng truy vấn EF dịch thành SQL aggregate (GROUP BY/SUM/COUNT, subquery tương quan) — không
/// nạp bút toán lên bộ nhớ. Chỉ đọc (<c>AsNoTracking</c>), không khoá.
/// </summary>
public sealed class FinanceReadService(
    AppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IFinanceReadService
{
    private static readonly PayoutStatus[] HeldStatuses =
    [
        PayoutStatus.Held,
        PayoutStatus.ReleasePending,
        PayoutStatus.Disputed,
    ];

    public Task<PagedResult<AdminPaymentDto>> ListPaymentsAsync(
        PaymentListCriteria criteria,
        PageRequest page,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var payments = db.Payments.AsNoTracking();
        if (criteria.Status is { } status)
        {
            payments = payments.Where(p => p.Status == status);
        }

        if (criteria.FromUtc is { } from)
        {
            payments = payments.Where(p => p.CreatedAt >= from);
        }

        if (criteria.ToUtc is { } to)
        {
            payments = payments.Where(p => p.CreatedAt < to);
        }

        var rows =
            from p in payments
            join b in db.Bookings on p.BookingId equals b.Id
            join t in db.TutorProfiles on b.TutorProfileId equals t.Id
            join tu in users.Users on t.UserId equals tu.Id
            join su in users.Users on p.UserId equals su.Id
            orderby p.CreatedAt descending, p.Id descending
            select new AdminPaymentDto(
                p.Id,
                p.TxnRef,
                p.BookingId,
                p.UserId,
                su.FullName,
                su.Email,
                b.TutorProfileId,
                tu.FullName,
                p.Amount,
                p.Provider,
                p.Status,
                p.ProviderTxnNo,
                p.ResponseCode,
                p.CreatedAt,
                p.ExpiresAt,
                p.ProcessedAt
            );
        return rows.ToPagedResultAsync(page, executor, cancellationToken);
    }

    public async Task<FinanceTotals> GetTotalsAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default
    )
    {
        // Một câu GROUP BY (loại journal, loại tài khoản): mỗi cặp chỉ chạy một chiều tiền nên tổng có dấu đủ để đọc.
        var groups = await (
            from e in db.LedgerEntries.AsNoTracking()
            join j in db.Journals on e.JournalId equals j.Id
            join a in db.LedgerAccounts on e.AccountId equals a.Id
            where j.CreatedAt >= fromUtc && j.CreatedAt < toUtc
            group e.Amount by new { JournalType = j.Type, AccountType = a.Type } into g
            select new
            {
                g.Key.JournalType,
                g.Key.AccountType,
                Total = g.Sum(),
            }
        ).ToListAsync(cancellationToken);

        decimal Sum(LedgerAccountType account, params JournalType[] types) =>
            groups
                .Where(g => g.AccountType == account && types.Contains(g.JournalType))
                .Sum(g => g.Total);

        var current = await db
            .LedgerAccounts.AsNoTracking()
            .Where(a =>
                a.Type == LedgerAccountType.Escrow || a.Type == LedgerAccountType.WithdrawalHold
            )
            .GroupBy(a => a.Type)
            .Select(g => new { Type = g.Key, Total = g.Sum(a => a.Balance) })
            .ToListAsync(cancellationToken);
        var pendingCount = await db.Withdrawals.CountAsync(
            w => w.Status == WithdrawalStatus.Requested,
            cancellationToken
        );

        return new FinanceTotals(
            GatewayInflow: -Sum(
                LedgerAccountType.GatewayClearing,
                JournalType.Deposit,
                JournalType.DepositToWallet
            ),
            WalletPayments: Sum(LedgerAccountType.Escrow, JournalType.WalletPayment),
            EscrowHeld: current.Where(c => c.Type == LedgerAccountType.Escrow).Sum(c => c.Total),
            ReleasedToTutors: Sum(LedgerAccountType.Available, JournalType.Release),
            PlatformFees: Sum(LedgerAccountType.PlatformRevenue, JournalType.Release),
            Refunded: Sum(LedgerAccountType.Available, JournalType.Refund),
            Withdrawn: Sum(LedgerAccountType.PayoutClearing, JournalType.WithdrawalPaid),
            PendingWithdrawals: current
                .Where(c => c.Type == LedgerAccountType.WithdrawalHold)
                .Sum(c => c.Total),
            PendingWithdrawalCount: pendingCount
        );
    }

    public async Task<IntegrityFacts> GetIntegrityFactsAsync(
        CancellationToken cancellationToken = default
    )
    {
        const int max = IFinanceReadService.MaxListedItems;
        var accounts = db.LedgerAccounts.AsNoTracking();

        var totalBalance = await accounts.SumAsync(a => a.Balance, cancellationToken);

        var mismatched = accounts
            .Select(a => new
            {
                a.Id,
                a.OwnerUserId,
                a.Type,
                a.Balance,
                EntriesTotal = db.LedgerEntries.Where(e => e.AccountId == a.Id)
                    .Sum(e => (decimal?)e.Amount)
                    ?? 0m,
            })
            .Where(a => a.Balance != a.EntriesTotal);
        var mismatchedCount = await mismatched.CountAsync(cancellationToken);
        var mismatchedList = await mismatched
            .OrderBy(a => a.Id)
            .Take(max)
            .ToListAsync(cancellationToken);

        // Journal không bút toán nào (tổng 0 nhưng < 2 dòng) cũng tính là lỗi.
        var unbalanced = db
            .Journals.AsNoTracking()
            .Where(j =>
                db.LedgerEntries.Where(e => e.JournalId == j.Id).Sum(e => (decimal?)e.Amount) != 0m
                || db.LedgerEntries.Count(e => e.JournalId == j.Id) < 2
            )
            .Select(j => j.Id);
        var unbalancedCount = await unbalanced.CountAsync(cancellationToken);
        var unbalancedList = await unbalanced
            .OrderBy(id => id)
            .Take(max)
            .ToListAsync(cancellationToken);

        var paymentsWithoutDeposit = db
            .Payments.AsNoTracking()
            .Where(p =>
                p.Status == PaymentStatus.Succeeded
                && db.Journals.Count(j =>
                    j.PaymentId == p.Id
                    && (j.Type == JournalType.Deposit || j.Type == JournalType.DepositToWallet)
                ) != 1
            );
        var paymentsCount = await paymentsWithoutDeposit.CountAsync(cancellationToken);
        var paymentsList = await paymentsWithoutDeposit
            .OrderBy(p => p.Id)
            .Select(p => p.TxnRef)
            .Take(max)
            .ToListAsync(cancellationToken);

        var negative = accounts.Where(a => a.OwnerUserId != null && a.Balance < 0);
        var negativeCount = await negative.CountAsync(cancellationToken);
        var negativeList = await negative
            .OrderBy(a => a.Id)
            .Select(a => a.Id)
            .Take(max)
            .ToListAsync(cancellationToken);

        var escrowBalance = await accounts
            .Where(a => a.Type == LedgerAccountType.Escrow)
            .SumAsync(a => a.Balance, cancellationToken);
        var heldSessions = await db
            .BookingSessions.AsNoTracking()
            .Where(s => HeldStatuses.Contains(s.PayoutStatus))
            .SumAsync(s => s.Amount, cancellationToken);

        return new IntegrityFacts(
            totalBalance,
            mismatchedCount,
            mismatchedList
                .Select(a => new AccountMismatch(
                    a.Id,
                    a.OwnerUserId,
                    a.Type,
                    a.Balance,
                    a.EntriesTotal
                ))
                .ToList(),
            unbalancedCount,
            unbalancedList,
            paymentsCount,
            paymentsList,
            negativeCount,
            negativeList,
            escrowBalance,
            heldSessions
        );
    }
}
