using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Coupons;
using TutorPlatform.Domain.Coupons;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>Nạp <see cref="Coupon"/> kèm khoá dòng <c>FOR NO KEY UPDATE</c> (theo dõi thay đổi, concurrency token xmin).</summary>
public sealed class CouponRepository(AppDbContext db) : ICouponRepository
{
    public async Task<Coupon?> GetByCodeForUpdateAsync(
        string normalizedCode,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(normalizedCode);
        EnsureTransaction();
        var rows = await db
            .Coupons.FromSql(
                $"SELECT *, xmin FROM coupons WHERE code = {normalizedCode} FOR NO KEY UPDATE"
            )
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    public async Task<Coupon?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        EnsureTransaction();
        var rows = await db
            .Coupons.FromSql($"SELECT *, xmin FROM coupons WHERE id = {id} FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    private void EnsureTransaction()
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Khoá mã giảm giá phải chạy trong giao dịch (IUnitOfWork.ExecuteInTransactionAsync)."
            );
        }
    }
}
