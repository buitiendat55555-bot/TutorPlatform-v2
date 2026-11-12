using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class AiConversationConfiguration : IEntityTypeConfiguration<AiConversation>
{
    public void Configure(EntityTypeBuilder<AiConversation> builder)
    {
        builder.ToTable("ai_conversations");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Title).HasMaxLength(AiConversation.TitleMaxLength);

        // Danh sách của tôi, mới hoạt động nhất trước.
        builder.HasIndex(c => new { c.OwnerId, c.LastMessageAt }).IsDescending(false, true);
        // Job dọn hội thoại không hoạt động.
        builder.HasIndex(c => c.LastMessageAt);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(c => c.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<Subject>()
            .WithMany()
            .HasForeignKey(c => c.SubjectId)
            .OnDelete(DeleteBehavior.SetNull);
        // Buổi học bị xoá không kéo theo hội thoại riêng tư của người dùng; chỉ bỏ liên kết.
        builder
            .HasOne<TutorPlatform.Domain.Bookings.Booking>()
            .WithMany()
            .HasForeignKey(c => c.BookingId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class AiMessageConfiguration : IEntityTypeConfiguration<AiMessage>
{
    public void Configure(EntityTypeBuilder<AiMessage> builder)
    {
        builder.ToTable("ai_messages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(m => m.Mode).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(m => m.Content).HasMaxLength(AiMessage.AssistantContentMaxLength);
        builder.Property(m => m.Citations).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
        builder.Property(m => m.PromptVersion).HasMaxLength(100);
        builder.Property(m => m.Model).HasMaxLength(100);

        // Lịch sử theo con trỏ: WHERE conversation_id = @id ORDER BY created_at DESC, id DESC.
        builder
            .HasIndex(m => new
            {
                m.ConversationId,
                m.CreatedAt,
                m.Id,
            })
            .IsDescending(false, true, true);

        builder
            .HasOne<AiConversation>()
            .WithMany()
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AiUsageDailyConfiguration : IEntityTypeConfiguration<AiUsageDaily>
{
    public void Configure(EntityTypeBuilder<AiUsageDaily> builder)
    {
        builder.ToTable("ai_usage_daily");
        builder.HasKey(u => new { u.UserId, u.Day });

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(u => u.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
