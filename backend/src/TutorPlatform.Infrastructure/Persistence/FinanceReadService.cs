using System.Data;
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
/// Đối soát tài chính (P13) bằng truy vấn EF dịch thành SQL aggregate (GROUP BY/SUM/COUNT + LEFT JOIN) — không nạp bút
/// toán lên bộ nhớ. Chỉ đọc (<c>AsNoTracking</c>), không khoá; kiểm toàn vẹn chạy trong một ảnh chụp REPEATABLE READ.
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
            PendingWithdrawalCount: pendingCount,
            PromotionsFunded: -Sum(LedgerAccountType.PromotionExpense, JournalType.Release)
        );
    }

    public async Task<IReadOnlyList<FinanceMovement>> ListMovementsAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default
    )
    {
        // Chỉ ba cặp (loại journal, loại tài khoản) của biểu đồ, mỗi dòng một bút toán (khoảng ≤ 90 ngày nên số dòng
        // nhỏ). Không gom theo giờ trong SQL: Npgsql 10 chưa dịch date_trunc cho DateTimeOffset; Application gom theo ngày.
        var rows = await (
            from e in db.LedgerEntries.AsNoTracking()
            join j in db.Journals on e.JournalId equals j.Id
            join a in db.LedgerAccounts on e.AccountId equals a.Id
            where j.CreatedAt >= fromUtc && j.CreatedAt < toUtc
            where
                (
                    a.Type == LedgerAccountType.GatewayClearing
                    && (j.Type == JournalType.Deposit || j.Type == JournalType.DepositToWallet)
                )
                || (
                    j.Type == JournalType.Release
                    && (
                        a.Type == LedgerAccountType.Available
                        || a.Type == LedgerAccountType.PlatformRevenue
                    )
                )
            select new
            {
                At = j.CreatedAt,
                AccountType = a.Type,
                Total = e.Amount,
            }
        ).ToListAsync(cancellationToken);

        return rows.Select(r => new FinanceMovement(
                r.At,
                r.AccountType switch
                {
                    LedgerAccountType.GatewayClearing => FinanceMovementKind.GatewayInflow,
                    LedgerAccountType.Available => FinanceMovementKind.ReleasedToTutors,
                    _ => FinanceMovementKind.PlatformFees,
                },
                Math.Abs(r.Total)
            ))
            .ToList();
    }

    /// <summary>
    /// Mọi truy vấn chạy trong MỘT giao dịch <c>REPEATABLE READ READ ONLY</c>: cùng một ảnh chụp CSDL, nên giao dịch tiền
    /// commit giữa hai truy vấn không tạo "lệch" giả (vd. tổng số dư đọc trước, bút toán đọc sau). Đối chiếu số dư/bút
    /// toán/journal/payment bằng GROUP BY rồi LEFT JOIN thay cho subquery tương quan theo từng dòng.
    /// </summary>
    public async Task<IntegrityFacts> GetIntegrityFactsAsync(
        CancellationToken cancellationToken = default
    )
    {
        if (db.Database.CurrentTransaction is not null)
        {
            return await ReadIntegrityFactsAsync(cancellationToken);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead,
            cancellationToken
        );
        await db.Database.ExecuteSqlAsync($"SET TRANSACTION READ ONLY", cancellationToken);
        var facts = await ReadIntegrityFactsAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return facts;
    }

    private async Task<IntegrityFacts> ReadIntegrityFactsAsync(CancellationToken cancellationToken)
    {
        const int max = IFinanceReadService.MaxListedItems;
        var accounts = db.LedgerAccounts.AsNoTracking();
        var entries = db.LedgerEntries.AsNoTracking();

        var totalBalance = await accounts.SumAsync(a => a.Balance, cancellationToken);

        var entryTotals = entries
            .GroupBy(e => e.AccountId)
            .Select(g => new { AccountId = g.Key, Total = (decimal?)g.Sum(e => e.Amount) });
        var mismatched =
            from a in accounts
            join t in entryTotals on a.Id equals t.AccountId into totals
            from t in totals.DefaultIfEmpty()
            // LEFT JOIN không có nhóm ⇒ cột NULL (EF lan truyền null khi truy cập thành viên của t).
            let entriesTotal = t.Total ?? 0m
            where a.Balance != entriesTotal
            select new
            {
                a.Id,
                a.OwnerUserId,
                a.Type,
                a.Balance,
                EntriesTotal = entriesTotal,
            };
        var mismatchedCount = await mismatched.CountAsync(cancellationToken);
        var mismatchedList = await mismatched
            .OrderBy(a => a.Id)
            .Take(max)
            .ToListAsync(cancellationToken);

        // Journal không bút toán nào (không có nhóm) hoặc < 2 dòng cũng tính là lỗi.
        var journalTotals = entries
            .GroupBy(e => e.JournalId)
            .Select(g => new
            {
                JournalId = g.Key,
                Total = (decimal?)g.Sum(e => e.Amount),
                Count = (int?)g.Count(),
            });
        var unbalanced =
            from j in db.Journals.AsNoTracking()
            join t in journalTotals on j.Id equals t.JournalId into totals
            from t in totals.DefaultIfEmpty()
            where t.Count == null || t.Total != 0m || t.Count < 2
            select j.Id;
        var unbalancedCount = await unbalanced.CountAsync(cancellationToken);
        var unbalancedList = await unbalanced
            .OrderBy(id => id)
            .Take(max)
            .ToListAsync(cancellationToken);

        var depositCounts = db
            .Journals.AsNoTracking()
            .Where(j =>
                j.PaymentId != null
                && (j.Type == JournalType.Deposit || j.Type == JournalType.DepositToWallet)
            )
            .GroupBy(j => j.PaymentId)
            .Select(g => new { PaymentId = g.Key, Count = (int?)g.Count() });
        var paymentsWithoutDeposit =
            from p in db.Payments.AsNoTracking()
            where p.Status == PaymentStatus.Succeeded
            join d in depositCounts on (Guid?)p.Id equals d.PaymentId into deposits
            from d in deposits.DefaultIfEmpty()
            where d.Count == null || d.Count != 1
            select p;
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
            .SumAsync(s => s.Amount - s.DiscountAmount, cancellationToken);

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
