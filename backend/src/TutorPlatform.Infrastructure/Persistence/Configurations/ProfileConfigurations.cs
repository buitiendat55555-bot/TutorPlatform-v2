using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

/// <summary>Độ dài cột lưu enum dạng chuỗi.</summary>
internal static class EnumColumn
{
    public const int MaxLength = 32;
}

internal sealed class StudentProfileConfiguration : IEntityTypeConfiguration<StudentProfile>
{
    public void Configure(EntityTypeBuilder<StudentProfile> builder)
    {
        builder.ToTable("student_profiles");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.LearningGoals).HasMaxLength(StudentProfile.LearningGoalsMaxLength);

        // Mỗi tài khoản tối đa một hồ sơ học viên.
        builder.HasIndex(p => p.UserId).IsUnique();
        builder
            .HasOne<AppUser>()
            .WithOne()
            .HasForeignKey<StudentProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<GradeLevel>()
            .WithMany()
            .HasForeignKey(p => p.GradeLevelId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TutorProfileConfiguration : IEntityTypeConfiguration<TutorProfile>
{
    /// <summary>Shadow property ánh xạ cột hệ thống <c>xmin</c> (concurrency token).</summary>
    public const string RowVersionProperty = "Version";

    public void Configure(EntityTypeBuilder<TutorProfile> builder)
    {
        builder.ToTable("tutor_profiles");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Bio).HasMaxLength(TutorProfile.BioMaxLength);
        builder.Property(p => p.HourlyRate).HasPrecision(18, 2);
        builder
            .Property(p => p.TeachingMode)
            .HasConversion<string>()
            .HasMaxLength(EnumColumn.MaxLength);
        builder.Property(p => p.Area).HasMaxLength(TutorProfile.AreaMaxLength);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder
            .Property(p => p.RejectionReason)
            .HasMaxLength(TutorProfile.RejectionReasonMaxLength);

        // Concurrency token = cột hệ thống xmin (như bookings): hai lần sửa song song hồ sơ hoặc tập con (AppDbContext
        // "chạm" hồ sơ cha khi đổi môn/bằng cấp/lịch rảnh) → bên đến sau nhận 409 thay vì ghi đè hay vượt giới hạn.
        builder.Property<uint>(RowVersionProperty).IsRowVersion();

        builder.HasIndex(p => p.UserId).IsUnique();
        // Tìm kiếm chỉ lấy hồ sơ đã duyệt; admin lọc hồ sơ chờ duyệt.
        builder.HasIndex(p => p.Status);
        // Worker đồng bộ embedding chỉ quét các hồ sơ đang chờ (chỉ mục từng phần nên nhỏ).
        builder.HasIndex(p => p.EmbeddingStale).HasFilter("embedding_stale");
        builder.Property(p => p.EmbeddingClaimedUntil);

        builder
            .HasOne<AppUser>()
            .WithOne()
            .HasForeignKey<TutorProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasMany(p => p.Subjects)
            .WithOne()
            .HasForeignKey(s => s.TutorProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Subjects).HasField("_subjects");

        builder.Property(p => p.IntroVideoUrl).HasMaxLength(TutorProfile.IntroVideoUrlMaxLength);
        builder.Property(p => p.RatingAverage).HasPrecision(3, 2);
        // Sắp xếp/lọc tìm kiếm (D13).
        builder.HasIndex(p => p.HourlyRate);
        builder.HasIndex(p => p.RatingAverage);

        builder
            .HasMany(p => p.Certificates)
            .WithOne()
            .HasForeignKey(c => c.TutorProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Certificates).HasField("_certificates");

        builder
            .HasMany(p => p.Availability)
            .WithOne()
            .HasForeignKey(a => a.TutorProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Availability).HasField("_availability");
    }
}

internal sealed class TutorSubjectConfiguration : IEntityTypeConfiguration<TutorSubject>
{
    public void Configure(EntityTypeBuilder<TutorSubject> builder)
    {
        builder.ToTable("tutor_subjects");
        builder.HasKey(s => new
        {
            s.TutorProfileId,
            s.SubjectId,
            s.GradeLevelId,
        });

        // Khoá chính đã phủ tutor_profile_id; index riêng cho lọc theo môn và cấp học.
        builder.HasIndex(s => s.SubjectId);
        builder.HasIndex(s => s.GradeLevelId);

        builder
            .HasOne<Subject>()
            .WithMany()
            .HasForeignKey(s => s.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<GradeLevel>()
            .WithMany()
            .HasForeignKey(s => s.GradeLevelId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
