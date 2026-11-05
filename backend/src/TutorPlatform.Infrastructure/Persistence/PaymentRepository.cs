using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Payments.Abstractions;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>Nạp <see cref="Payment"/> (theo dõi thay đổi, concurrency token xmin).</summary>
public sealed class PaymentRepository(AppDbContext db) : IPaymentRepository
{
    public async Task<Payment?> GetByTxnRefForUpdateAsync(
        string txnRef,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(txnRef);
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "GetByTxnRefForUpdateAsync phải chạy trong giao dịch (IUnitOfWork.ExecuteInTransactionAsync)."
            );
        }

        var rows = await db
            .Payments.FromSql(
                $"SELECT *, xmin FROM payments WHERE txn_ref = {txnRef} FOR NO KEY UPDATE"
            )
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }
}
