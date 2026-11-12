using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class StudyItemConfiguration : IEntityTypeConfiguration<StudyItem>
{
    public void Configure(EntityTypeBuilder<StudyItem> builder)
    {
        builder.ToTable("ai_study_items");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Kind).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(i => i.Title).HasMaxLength(StudyItem.TitleMaxLength);
        builder.Property(i => i.Payload).HasColumnType("jsonb");
        builder.Property(i => i.SourceDocumentIds).HasColumnType("uuid[]");
        builder.Property(i => i.PromptVersion).HasMaxLength(100);
        builder.Property(i => i.Model).HasMaxLength(100);

        // Danh sách của tôi: WHERE owner_id = @me [AND kind = @k] ORDER BY created_at DESC.
        builder.HasIndex(i => new { i.OwnerId, i.CreatedAt }).IsDescending(false, true);
        // Nội dung được chia sẻ cho học viên của buổi học.
        builder.HasIndex(i => i.BookingId);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(i => i.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
        // Buổi học bị xoá không kéo theo nội dung riêng của người dùng; chỉ bỏ liên kết (và hết chia sẻ).
        builder
            .HasOne<Booking>()
            .WithMany()
            .HasForeignKey(i => i.BookingId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class QuizAttemptConfiguration : IEntityTypeConfiguration<QuizAttempt>
{
    public void Configure(EntityTypeBuilder<QuizAttempt> builder)
    {
        builder.ToTable("ai_quiz_attempts");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Answers).HasColumnType("jsonb");

        builder.HasIndex(a => new
        {
            a.StudyItemId,
            a.UserId,
            a.CreatedAt,
        });

        builder
            .HasOne<StudyItem>()
            .WithMany()
            .HasForeignKey(a => a.StudyItemId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
