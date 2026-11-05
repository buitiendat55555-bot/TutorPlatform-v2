using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class TutorCertificateConfiguration : IEntityTypeConfiguration<TutorCertificate>
{
    public void Configure(EntityTypeBuilder<TutorCertificate> builder)
    {
        builder.ToTable("tutor_certificates");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Title).HasMaxLength(TutorCertificate.TitleMaxLength);
        builder.Property(c => c.StorageKey).HasMaxLength(TutorCertificate.StorageKeyMaxLength);
        builder.Property(c => c.FileName).HasMaxLength(TutorCertificate.FileNameMaxLength);
        builder.Property(c => c.ContentType).HasMaxLength(TutorCertificate.ContentTypeMaxLength);
        builder.HasIndex(c => c.StorageKey).IsUnique();
        // FK tutor_profile_id (cascade) cấu hình ở TutorProfileConfiguration; EF tự tạo index cho FK.
    }
}

internal sealed class TutorAvailabilityConfiguration : IEntityTypeConfiguration<TutorAvailability>
{
    public void Configure(EntityTypeBuilder<TutorAvailability> builder)
    {
        builder.ToTable("tutor_availabilities");
        builder.HasKey(a => a.Id);
        // DayOfWeek lưu số nguyên 0–6 (0 = Chủ nhật, như System.DayOfWeek); TimeOnly ↔ kiểu time của PostgreSQL.
        builder.Property(a => a.DayOfWeek);
        builder.Property(a => a.StartTime);
        builder.Property(a => a.EndTime);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_tutor_availabilities_day_of_week",
                "day_of_week BETWEEN 0 AND 6"
            );
            t.HasCheckConstraint("ck_tutor_availabilities_time_range", "start_time < end_time");
        });
        builder.HasIndex(a => new { a.TutorProfileId, a.DayOfWeek });
    }
}
