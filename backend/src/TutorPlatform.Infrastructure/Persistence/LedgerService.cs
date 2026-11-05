using Microsoft.EntityFrameworkCore;
using Npgsql;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Infrastructure.Persistence.Configurations;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// Sổ cái ghi sổ kép trên PostgreSQL (P2, P12):
/// <list type="number">
/// <item>Tài khoản còn thiếu được tạo lười trên <b>kết nối riêng, tự commit</b> (<c>INSERT … ON CONFLICT DO NOTHING</c>):
/// dòng tài khoản mới không bị giữ khoá trong giao dịch nghiệp vụ, nên hai giao dịch cùng tạo tài khoản lần đầu không
/// chờ nhau (chờ INSERT chưa commit + khoá dòng khác ⇒ deadlock). Giao dịch nghiệp vụ rollback chỉ để lại tài khoản số
/// dư 0 — vô hại.</item>
/// <item>Khoá mọi tài khoản liên quan trong giao dịch hiện tại theo thứ tự <c>id</c> cố định
/// (<c>ORDER BY id FOR NO KEY UPDATE</c>) — mọi giao dịch tiền khoá cùng thứ tự nên không tạo vòng chờ; đọc số dư sau
/// khi khoá nên luôn mới nhất. <c>NO KEY UPDATE</c> (như <c>tutor_profiles</c>) không xung đột với khoá <c>KEY SHARE</c>
/// do INSERT bút toán (khoá ngoại tới tài khoản) giữ.</item>
/// <item><see cref="Journal.Create"/> kiểm bất biến và chặn số dư âm; lưu kèm kiểm <c>xmin</c>; CHECK
/// <c>ck_ledger_accounts_user_balance_non_negative</c> là chốt cuối ở CSDL.</item>
/// </list>
/// </summary>
public sealed class LedgerService(AppDbContext db, TimeProvider timeProvider) : ILedgerService
{
    public async Task<Result<Guid>> PostAsync(
        JournalType type,
        IReadOnlyCollection<LedgerLine> lines,
        JournalReferences? references = null,
        string? description = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "ILedgerService.PostAsync phải chạy trong giao dịch (IUnitOfWork.ExecuteInTransactionAsync)."
            );
        }

        var keys = lines.Select(l => l.Account).Distinct().ToList();
        var ids = await ResolveAccountIdsAsync(keys, cancellationToken);
        var accounts = await LockAccountsAsync(ids.Values.ToArray(), cancellationToken);

        Journal journal;
        try
        {
            journal = Journal.Create(
                type,
                lines.Select(l => new LedgerPosting(accounts[ids[l.Account]], l.Amount)).ToList(),
                timeProvider.GetUtcNow(),
                references,
                description
            );
        }
        catch (DomainException ex) when (ex.Code == "wallet.insufficient_funds")
        {
            return WalletErrors.InsufficientFunds;
        }

        db.Journals.Add(journal);
        await ((IAppDbContext)db).SaveChangesAsync(cancellationToken);
        return journal.Id;
    }

    public async Task<decimal> GetBalanceAsync(
        LedgerAccountKey account,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(account);
        return await db
                .LedgerAccounts.AsNoTracking()
                .Where(a => a.OwnerUserId == account.OwnerUserId && a.Type == account.Type)
                .Select(a => (decimal?)a.Balance)
                .FirstOrDefaultAsync(cancellationToken)
            ?? 0m;
    }

    /// <summary>Id tài khoản cho từng khoá; tạo (tự commit) tài khoản còn thiếu.</summary>
    private async Task<Dictionary<LedgerAccountKey, Guid>> ResolveAccountIdsAsync(
        List<LedgerAccountKey> keys,
        CancellationToken cancellationToken
    )
    {
        var ids = await FindAccountIdsAsync(keys, cancellationToken);
        var missing = keys.Where(k => !ids.ContainsKey(k)).ToList();
        if (missing.Count == 0)
        {
            return ids;
        }

        await CreateAccountsAsync(missing, cancellationToken);
        ids = await FindAccountIdsAsync(keys, cancellationToken);
        if (ids.Count != keys.Count)
        {
            throw new InvalidOperationException("Không tạo được tài khoản sổ cái.");
        }

        return ids;
    }

    private async Task<Dictionary<LedgerAccountKey, Guid>> FindAccountIdsAsync(
        List<LedgerAccountKey> keys,
        CancellationToken cancellationToken
    )
    {
        var owners = keys.Where(k => k.OwnerUserId is not null)
            .Select(k => k.OwnerUserId!.Value)
            .Distinct()
            .ToList();
        var systemTypes = keys.Where(k => k.OwnerUserId is null).Select(k => k.Type).ToList();
        var rows = await db
            .LedgerAccounts.AsNoTracking()
            .Where(a =>
                (a.OwnerUserId != null && owners.Contains(a.OwnerUserId.Value))
                || (a.OwnerUserId == null && systemTypes.Contains(a.Type))
            )
            .Select(a => new
            {
                a.Id,
                a.OwnerUserId,
                a.Type,
            })
            .ToListAsync(cancellationToken);

        var result = new Dictionary<LedgerAccountKey, Guid>();
        foreach (var key in keys)
        {
            var row = rows.Find(r => r.OwnerUserId == key.OwnerUserId && r.Type == key.Type);
            if (row is not null)
            {
                result[key] = row.Id;
            }
        }

        return result;
    }

    /// <summary>
    /// Tạo tài khoản trên kết nối riêng, mỗi câu tự commit (không nằm trong giao dịch nghiệp vụ). Hai bên cùng tạo một
    /// tài khoản: bên sau chờ bên trước commit (tức thì) rồi bỏ qua nhờ <c>ON CONFLICT DO NOTHING</c>.
    /// </summary>
    private async Task CreateAccountsAsync(
        List<LedgerAccountKey> keys,
        CancellationToken cancellationToken
    )
    {
        // Clone giữ cả thông tin xác thực (chuỗi kết nối đọc lại sau khi mở đã bị bỏ mật khẩu) và dùng chung pool.
        await using var connection = (NpgsqlConnection)
            ((ICloneable)db.Database.GetDbConnection()).Clone();
        await connection.OpenAsync(cancellationToken);
        foreach (var key in keys)
        {
            var account = key.OwnerUserId is { } owner
                ? LedgerAccount.ForUser(owner, key.Type)
                : LedgerAccount.ForSystem(key.Type);
            await using var command = new NpgsqlCommand(
                $"INSERT INTO {LedgerAccountConfiguration.TableName} (id, owner_user_id, type, balance) "
                    + "VALUES (@id, @owner, @type, 0) ON CONFLICT DO NOTHING",
                connection
            );
            command.Parameters.AddWithValue("id", account.Id);
            command.Parameters.AddWithValue("owner", (object?)account.OwnerUserId ?? DBNull.Value);
            command.Parameters.AddWithValue("type", account.Type.ToString());
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Khoá dòng theo thứ tự id rồi nạp (theo dõi thay đổi). Bản đang được DbContext theo dõi (nạp trước đó, có thể cũ)
    /// được bỏ theo dõi trước để EF nhận giá trị vừa đọc sau khoá.
    /// </summary>
    private async Task<Dictionary<Guid, LedgerAccount>> LockAccountsAsync(
        Guid[] ids,
        CancellationToken cancellationToken
    )
    {
        foreach (
            var entry in db
                .ChangeTracker.Entries<LedgerAccount>()
                .Where(e => ids.Contains(e.Entity.Id))
                .ToList()
        )
        {
            if (entry.State != EntityState.Unchanged)
            {
                throw new InvalidOperationException(
                    "Tài khoản sổ cái có thay đổi chưa lưu ngoài ILedgerService."
                );
            }

            entry.State = EntityState.Detached;
        }

        // Không ghép thêm toán tử LINQ để giữ nguyên ORDER BY + mệnh đề khoá; xmin (cột hệ thống) chọn kèm làm
        // concurrency token.
        var rows = await db
            .LedgerAccounts.FromSql(
                $"SELECT *, xmin FROM ledger_accounts WHERE id = ANY({ids}) ORDER BY id FOR NO KEY UPDATE"
            )
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(a => a.Id);
    }
}
