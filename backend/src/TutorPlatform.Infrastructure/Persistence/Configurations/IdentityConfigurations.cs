using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.FullName).HasMaxLength(AppUser.FullNameMaxLength).IsRequired();
        builder.Property(u => u.AvatarKey).HasMaxLength(AppUser.AvatarKeyMaxLength);

        // Đổi tên index mặc định của Identity (UserNameIndex, EmailIndex) theo quy ước ix_<bảng>_<cột>.
        builder
            .HasIndex(u => u.NormalizedUserName)
            .HasDatabaseName("ix_users_normalized_user_name")
            .IsUnique();
        // Unique: chặn ở tầng CSDL hai tài khoản cùng email (đăng ký song song, đăng nhập Google tạo tài khoản song song)
        // — RequireUniqueEmail của Identity chỉ kiểm tra trong ứng dụng. NULL không bị coi là trùng.
        builder
            .HasIndex(u => u.NormalizedEmail)
            .HasDatabaseName("ix_users_normalized_email")
            .IsUnique();
    }
}

internal sealed class AppRoleConfiguration : IEntityTypeConfiguration<AppRole>
{
    public void Configure(EntityTypeBuilder<AppRole> builder)
    {
        builder
            .HasIndex(r => r.NormalizedName)
            .HasDatabaseName("ix_roles_normalized_name")
            .IsUnique();
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.TokenHash).HasMaxLength(RefreshToken.TokenHashMaxLength);
        builder.Property(t => t.CreatedByIp).HasMaxLength(RefreshToken.IpMaxLength);

        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.FamilyId);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
