using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Coupons;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public const string TableName = "coupons";

    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable(
            TableName,
            t =>
            {
                t.HasCheckConstraint("ck_coupons_valid_period", "valid_until > valid_from");
                t.HasCheckConstraint(
                    "ck_coupons_value_range",
                    "(kind = 'Percent' AND value >= 1 AND value <= 100) OR (kind = 'Fixed' AND value > 0)"
                );
                t.HasCheckConstraint("ck_coupons_per_user_limit", "per_user_limit >= 1");
                t.HasCheckConstraint(
                    "ck_coupons_max_redemptions",
                    "max_redemptions IS NULL OR max_redemptions >= 1"
                );
                t.HasCheckConstraint("ck_coupons_redeemed_count", "redeemed_count >= 0");
            }
        );
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Code).HasMaxLength(Coupon.CodeMaxLength).IsRequired();
        builder.Property(c => c.Kind).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(c => c.Value).HasPrecision(MoneyColumn.Precision, MoneyColumn.Scale);
        builder.Property(c => c.MaxDiscount).HasPrecision(MoneyColumn.Precision, MoneyColumn.Scale);
        builder
            .Property(c => c.MinOrderAmount)
            .HasPrecision(MoneyColumn.Precision, MoneyColumn.Scale);

        // Concurrency token = xmin (như booking/ledger): sửa mã song song không ghi đè nhau.
        builder.Property<uint>(BookingConfiguration.RowVersionProperty).IsRowVersion();

        builder.HasIndex(c => c.Code).IsUnique();
    }
}

internal sealed class CouponRedemptionConfiguration : IEntityTypeConfiguration<CouponRedemption>
{
    public void Configure(EntityTypeBuilder<CouponRedemption> builder)
    {
        builder.ToTable(
            "coupon_redemptions",
            t =>
                t.HasCheckConstraint(
                    "ck_coupon_redemptions_discount_positive",
                    "discount_amount > 0"
                )
        );
        builder.HasKey(r => r.Id);
        builder
            .Property(r => r.DiscountAmount)
            .HasPrecision(MoneyColumn.Precision, MoneyColumn.Scale);

        // Mỗi lịch tối đa một lượt dùng mã.
        builder.HasIndex(r => r.BookingId).IsUnique();
        // Đếm lượt của một người cho một mã; liệt kê lượt của mã (admin).
        builder.HasIndex(r => new { r.CouponId, r.UserId });
        builder.HasIndex(r => new { r.CouponId, r.CreatedAt });

        builder
            .HasOne<Coupon>()
            .WithMany()
            .HasForeignKey(r => r.CouponId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Booking>()
            .WithMany()
            .HasForeignKey(r => r.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
