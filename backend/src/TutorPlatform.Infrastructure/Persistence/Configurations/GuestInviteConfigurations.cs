using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Classroom;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

/// <summary>Đợt 17: lời mời khách lưu bền (ADR 0028). Mã 6 số chỉ duy nhất trong các lời mời CÒN hiệu lực.</summary>
internal sealed class GuestInviteConfiguration : IEntityTypeConfiguration<GuestInvite>
{
    public void Configure(EntityTypeBuilder<GuestInvite> builder)
    {
        builder.ToTable(
            "guest_invites",
            t =>
            {
                t.HasCheckConstraint("ck_guest_invites_max_guests", "max_guests BETWEEN 1 AND 100");
                t.HasCheckConstraint("ck_guest_invites_code", "code ~ '^[0-9]{6}$'");
            }
        );
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Code).HasMaxLength(GuestInvite.CodeLength).IsFixedLength();
        builder.Property(i => i.Title).HasMaxLength(GuestInvite.TitleMaxLength);
        builder.Property(i => i.SubjectName).HasMaxLength(GuestInvite.NameMaxLength);
        builder.Property(i => i.TutorName).HasMaxLength(GuestInvite.NameMaxLength);
        builder.HasIndex(i => i.Code).IsUnique().HasFilter("revoked_at IS NULL");
        builder.HasIndex(i => new { i.SessionId, i.CreatedAt });
        builder.HasIndex(i => i.ExpiresAt);
        builder
            .HasMany(i => i.Guests)
            .WithOne()
            .HasForeignKey(g => g.GuestInviteId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.Guests).HasField("_guests");
    }
}

internal sealed class GuestInviteGuestConfiguration : IEntityTypeConfiguration<GuestInviteGuest>
{
    public void Configure(EntityTypeBuilder<GuestInviteGuest> builder)
    {
        builder.ToTable("guest_invite_guests");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();
        builder.Property(g => g.Name).HasMaxLength(GuestInviteGuest.NameMaxLength);
        builder
            .Property(g => g.TokenHash)
            .HasMaxLength(GuestInviteGuest.TokenHashLength)
            .IsFixedLength();
        builder.HasIndex(g => g.TokenHash).IsUnique();
    }
}
