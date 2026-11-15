using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Coupons;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    /// <summary>Shadow property ánh xạ cột hệ thống <c>xmin</c> (concurrency token).</summary>
    public const string RowVersionProperty = "Version";

    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable(
            "bookings",
            t =>
                t.HasCheckConstraint(
                    "ck_bookings_discount_range",
                    "discount_amount >= 0 AND discount_amount <= total_amount"
                )
        );
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Type).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(b => b.Mode).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder
            .Property(b => b.CancelledBy)
            .HasConversion<string>()
            .HasMaxLength(EnumColumn.MaxLength);
        builder.Property(b => b.HourlyRate).HasPrecision(18, 2);
        builder.Property(b => b.TotalAmount).HasPrecision(18, 2);
        builder.Property(b => b.DiscountAmount).HasPrecision(18, 2);
        builder.Property(b => b.CouponCode).HasMaxLength(Coupon.CodeMaxLength);
        builder.HasIndex(b => b.CouponId);
        builder.Property(b => b.PlatformFeePercent).HasPrecision(5, 2);
        builder.Property(b => b.RejectionReason).HasMaxLength(BookingPolicy.ReasonMaxLength);
        builder.Property(b => b.CancelReason).HasMaxLength(BookingPolicy.ReasonMaxLength);

        // Concurrency token = cột hệ thống xmin của PostgreSQL (uint + IsRowVersion → xid "xmin", không thêm cột thật).
        // Hai thao tác song song (vd. xác nhận và huỷ) trên cùng booking: UPDATE của bên đến sau không khớp xmin → 409.
        builder.Property<uint>(RowVersionProperty).IsRowVersion();

        // Danh sách "của tôi" lọc theo học viên/gia sư + trạng thái.
        builder.HasIndex(b => new { b.StudentId, b.Status });
        builder.HasIndex(b => new { b.TutorProfileId, b.Status });
        builder.HasIndex(b => b.Status);

        // Lịch đặt là dữ liệu giao dịch (tiền ở giai đoạn 3): không xoá dây chuyền khi xoá người dùng/hồ sơ/danh mục.
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(b => b.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<TutorProfile>()
            .WithMany()
            .HasForeignKey(b => b.TutorProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Coupon>()
            .WithMany()
            .HasForeignKey(b => b.CouponId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Subject>()
            .WithMany()
            .HasForeignKey(b => b.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<GradeLevel>()
            .WithMany()
            .HasForeignKey(b => b.GradeLevelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasMany(b => b.Sessions)
            .WithOne()
            .HasForeignKey(s => s.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(b => b.Sessions).HasField("_sessions");
    }
}

internal sealed class BookingSessionConfiguration : IEntityTypeConfiguration<BookingSession>
{
    /// <summary>Tên exclusion constraint chống trùng giờ (D1), tạo bằng SQL trong migration Phase2TutorBusiness.</summary>
    public const string NoOverlapConstraint = "ex_booking_sessions_tutor_no_overlap";

    public void Configure(EntityTypeBuilder<BookingSession> builder)
    {
        builder.ToTable(
            "booking_sessions",
            t =>
            {
                t.HasCheckConstraint("ck_booking_sessions_time_range", "starts_at < ends_at");
                t.HasCheckConstraint(
                    "ck_booking_sessions_discount_range",
                    "discount_amount >= 0 AND discount_amount <= amount"
                );
            }
        );
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(s => s.Amount).HasPrecision(18, 2);
        builder.Property(s => s.DiscountAmount).HasPrecision(18, 2);
        builder.Property(s => s.MeetingUrl).HasMaxLength(BookingSession.MeetingUrlMaxLength);
        builder.Ignore(s => s.DurationMinutes);
        builder
            .Property(s => s.PayoutStatus)
            .HasConversion<string>()
            .HasMaxLength(EnumColumn.MaxLength);

        // Job giải ngân quét buổi chờ giải ngân đã hết cửa sổ khiếu nại (P3).
        builder.HasIndex(s => new { s.PayoutStatus, s.ReleaseAfter });

        // Job tự hoàn thành quét buổi chờ học đã trả tiền theo giờ kết thúc.
        builder
            .HasIndex(s => s.EndsAt)
            .HasDatabaseName("ix_booking_sessions_ends_at_scheduled_held")
            .HasFilter("status = 'Scheduled' AND payout_status = 'Held'");

        // Job nhắc lịch / tìm buổi sắp tới chỉ quét buổi còn chờ học.
        builder
            .HasIndex(s => s.StartsAt)
            .HasDatabaseName("ix_booking_sessions_starts_at_scheduled")
            .HasFilter("status = 'Scheduled'");

        builder
            .HasOne<TutorProfile>()
            .WithMany()
            .HasForeignKey(s => s.TutorProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
