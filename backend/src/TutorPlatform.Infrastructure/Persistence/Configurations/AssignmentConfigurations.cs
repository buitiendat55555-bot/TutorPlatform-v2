using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Assignments;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable(
            "assignments",
            t =>
            {
                t.HasCheckConstraint(
                    "ck_assignments_ai_score",
                    $"ai_score IS NULL OR (ai_score >= 0 AND ai_score <= {Assignment.MaxScore})"
                );
                t.HasCheckConstraint(
                    "ck_assignments_final_score",
                    $"final_score IS NULL OR (final_score >= 0 AND final_score <= {Assignment.MaxScore})"
                );
            }
        );
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(a => a.Title).HasMaxLength(Assignment.TitleMaxLength);
        builder.Property(a => a.Instructions).HasMaxLength(Assignment.InstructionsMaxLength);
        builder.Property(a => a.SubmissionText).HasMaxLength(Assignment.SubmissionMaxLength);
        builder.Property(a => a.AiFeedback).HasMaxLength(Assignment.FeedbackMaxLength);
        builder.Property(a => a.TutorFeedback).HasMaxLength(Assignment.FeedbackMaxLength);
        builder.Property(a => a.AiScore).HasPrecision(4, 2);
        builder.Property(a => a.FinalScore).HasPrecision(4, 2);

        // Concurrency token = xmin: nộp song song với chấm/AI chấm không ghi đè lẫn nhau (bên sau nhận 409).
        builder.Property<uint>(BookingConfiguration.RowVersionProperty).IsRowVersion();

        // Danh sách của học viên / của gia sư, lọc trạng thái, mới nhất trước.
        builder.HasIndex(a => new
        {
            a.StudentId,
            a.Status,
            a.CreatedAt,
        });
        builder.HasIndex(a => new
        {
            a.TutorUserId,
            a.Status,
            a.CreatedAt,
        });
        // Đếm bài chưa chấm xong của một lịch đặt (giới hạn 20).
        builder.HasIndex(a => new { a.BookingId, a.Status });

        builder
            .HasOne<Booking>()
            .WithMany()
            .HasForeignKey(a => a.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<TutorProfile>()
            .WithMany()
            .HasForeignKey(a => a.TutorProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(a => a.TutorUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
