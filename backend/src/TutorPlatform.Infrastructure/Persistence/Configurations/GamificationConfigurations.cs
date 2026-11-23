using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class XpEventConfiguration : IEntityTypeConfiguration<XpEvent>
{
    public void Configure(EntityTypeBuilder<XpEvent> builder)
    {
        builder.ToTable(
            "xp_events",
            t => t.HasCheckConstraint("ck_xp_events_points", "points > 0")
        );
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Kind).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(e => e.Score).HasPrecision(4, 2);

        // Idempotent: cùng sự kiện nguồn chỉ cộng một lần cho mỗi người.
        builder
            .HasIndex(e => new
            {
                e.UserId,
                e.Kind,
                e.RefId,
            })
            .IsUnique()
            .HasFilter("ref_id IS NOT NULL");
        // Tổng XP, đếm theo loại, 10 sự kiện gần nhất của tôi.
        builder.HasIndex(e => new { e.UserId, e.CreatedAt });

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class UserBadgeConfiguration : IEntityTypeConfiguration<UserBadge>
{
    public void Configure(EntityTypeBuilder<UserBadge> builder)
    {
        builder.ToTable("user_badges");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Code).HasMaxLength(UserBadge.CodeMaxLength);

        builder.HasIndex(b => new { b.UserId, b.Code }).IsUnique();

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
