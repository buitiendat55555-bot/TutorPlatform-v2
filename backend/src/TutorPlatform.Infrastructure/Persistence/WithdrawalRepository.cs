using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Withdrawals.Abstractions;
using TutorPlatform.Domain.Withdrawals;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>Nạp <see cref="Withdrawal"/> có khoá dòng (theo dõi thay đổi, concurrency token xmin).</summary>
public sealed class WithdrawalRepository(AppDbContext db) : IWithdrawalRepository
{
    public async Task<Withdrawal?> GetForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "GetForUpdateAsync phải chạy trong giao dịch (IUnitOfWork.ExecuteInTransactionAsync)."
            );
        }

        var rows = await db
            .Withdrawals.FromSql(
                $"SELECT *, xmin FROM withdrawals WHERE id = {id} FOR NO KEY UPDATE"
            )
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }
}
