using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Focus;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class FocusSessionConfiguration : IEntityTypeConfiguration<FocusSession>
{
    public void Configure(EntityTypeBuilder<FocusSession> builder)
    {
        builder.ToTable(
            "focus_sessions",
            t =>
            {
                t.HasCheckConstraint("ck_focus_sessions_duration", "duration_seconds > 0");
                t.HasCheckConstraint("ck_focus_sessions_xp", "xp_awarded >= 0");
            }
        );
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Ignore(s => s.EndsAt);

        // Xác nhận song song / héo cùng lúc: bên sau nhận ConcurrencyConflict.
        builder.Property<uint>(BookingConfiguration.RowVersionProperty).IsRowVersion();

        // Mỗi người tối đa một phiên đang chạy.
        builder
            .HasIndex(s => s.UserId)
            .IsUnique()
            .HasFilter("status = 'Running'")
            .HasDatabaseName("ux_focus_sessions_running_user");
        // Khu vườn, đếm phiên trong ngày.
        builder.HasIndex(s => new { s.UserId, s.StartedAt });

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
