using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.GroupClasses;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class GroupClassConfiguration : IEntityTypeConfiguration<GroupClass>
{
    public void Configure(EntityTypeBuilder<GroupClass> builder)
    {
        builder.ToTable(
            "group_classes",
            t =>
            {
                t.HasCheckConstraint("ck_group_classes_time", "ends_at > starts_at");
                t.HasCheckConstraint(
                    "ck_group_classes_capacity",
                    $"capacity BETWEEN {GroupClass.MinCapacity} AND {GroupClass.MaxCapacity}"
                );
                t.HasCheckConstraint(
                    "ck_group_classes_price",
                    $"price_per_student >= 0 AND price_per_student <= {GroupClass.MaxPricePerStudent}"
                );
            }
        );
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Title).HasMaxLength(GroupClass.TitleMaxLength);
        builder.Property(g => g.Description).HasMaxLength(GroupClass.DescriptionMaxLength);
        builder.Property(g => g.PricePerStudent).HasPrecision(18, 2);
        builder.Property(g => g.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Ignore(g => g.ActiveCount);
        builder.Ignore(g => g.ActiveStudentIds);

        // Concurrency token = xmin: hai học viên tranh chỗ cuối cùng không vượt sức chứa (bên sau nhận 409).
        builder.Property<uint>(BookingConfiguration.RowVersionProperty).IsRowVersion();

        builder
            .HasMany(g => g.Enrollments)
            .WithOne()
            .HasForeignKey(e => e.GroupClassId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(g => g.Enrollments).HasField("_enrollments");

        // Danh sách lớp sắp mở theo giờ; kiểm trùng lịch gia sư theo hồ sơ + giờ.
        builder.HasIndex(g => new { g.Status, g.StartsAt });
        builder.HasIndex(g => new { g.TutorProfileId, g.StartsAt });
        builder.HasIndex(g => g.TutorUserId);
        builder.HasIndex(g => g.SubjectId);

        builder
            .HasOne<TutorProfile>()
            .WithMany()
            .HasForeignKey(g => g.TutorProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(g => g.TutorUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Subject>()
            .WithMany()
            .HasForeignKey(g => g.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class GroupClassEnrollmentConfiguration
    : IEntityTypeConfiguration<GroupClassEnrollment>
{
    public void Configure(EntityTypeBuilder<GroupClassEnrollment> builder)
    {
        builder.ToTable("group_class_enrollments");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);

        // Mỗi học viên một bản ghi mỗi lớp (huỷ rồi đặt lại thì kích hoạt lại bản ghi cũ).
        builder.HasIndex(e => new { e.GroupClassId, e.StudentId }).IsUnique();
        builder.HasIndex(e => e.StudentId);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
