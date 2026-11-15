using Microsoft.EntityFrameworkCore;
using TutorPlatform.Domain.Coupons;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Mã giảm giá demo (không cần tài khoản): <c>CHAOBAN10</c> giảm 10% tối đa 50.000, <c>GIAM50K</c> giảm cố định 50.000
/// cho đơn từ 300.000, <c>HETHAN</c> đã hết hạn (để thử thông báo lỗi). Idempotent theo mã: mã đã có (dù admin đã
/// sửa) không bị ghi đè.
/// </summary>
public sealed partial class DemoSeeder
{
    private async Task SeedCouponsAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var demo = new[]
        {
            Coupon.Create(
                "CHAOBAN10",
                CouponKind.Percent,
                10,
                now.AddDays(-1),
                now.AddYears(1),
                maxDiscount: 50_000m,
                perUserLimit: 3
            ),
            Coupon.Create(
                "GIAM50K",
                CouponKind.Fixed,
                50_000,
                now.AddDays(-1),
                now.AddYears(1),
                minOrderAmount: 300_000m,
                maxRedemptions: 100,
                perUserLimit: 1
            ),
            Coupon.Create(
                "HETHAN",
                CouponKind.Percent,
                20,
                now.AddYears(-2),
                now.AddYears(-1).AddDays(-1)
            ),
        };

        var codes = demo.Select(c => c.Code).ToList();
        var existing = await db
            .Coupons.Where(c => codes.Contains(c.Code))
            .Select(c => c.Code)
            .ToListAsync(cancellationToken);
        var missing = demo.Where(c => !existing.Contains(c.Code)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        db.Coupons.AddRange(missing);
        await db.SaveChangesAsync(cancellationToken);
    }
}
