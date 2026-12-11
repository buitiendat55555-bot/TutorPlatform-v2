using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.GroupClasses;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable(
            "conversations",
            t =>
                t.HasCheckConstraint(
                    "ck_conversations_distinct_participants",
                    "student_id <> tutor_id"
                )
        );
        builder.HasKey(c => c.Id);

        // Mỗi cặp (học viên, gia sư) đúng một hội thoại (R1) — mở song song thì bên sau nhận 23505.
        builder.HasIndex(c => new { c.StudentId, c.TutorId }).IsUnique();
        builder.HasIndex(c => c.TutorId);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(c => c.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(c => c.TutorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasMany(c => c.Participants)
            .WithOne()
            .HasForeignKey(p => p.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(c => c.Participants).HasField("_participants");
    }
}

internal sealed class ConversationParticipantConfiguration
    : IEntityTypeConfiguration<ConversationParticipant>
{
    public void Configure(EntityTypeBuilder<ConversationParticipant> builder)
    {
        builder.ToTable("conversation_participants");
        builder.HasKey(p => new { p.ConversationId, p.UserId });

        // Danh sách hội thoại của tôi.
        builder.HasIndex(p => p.UserId);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable(
            "messages",
            t =>
                t.HasCheckConstraint(
                    "ck_messages_type_payload",
                    "(type = 'Text' AND content IS NOT NULL AND attachment_id IS NULL)"
                        + " OR (type IN ('Image', 'File') AND attachment_id IS NOT NULL)"
                )
        );
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Type).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(m => m.Content).HasMaxLength(Message.ContentMaxLength);
        builder.Property(m => m.ClientMessageId).HasMaxLength(Message.ClientMessageIdMaxLength);

        // Lịch sử theo con trỏ (R2): WHERE conversation_id = @id AND (sent_at, id) < (...) ORDER BY sent_at DESC, id DESC.
        builder
            .HasIndex(m => new
            {
                m.ConversationId,
                m.SentAt,
                m.Id,
            })
            .IsDescending(false, true, true);
        builder.HasIndex(m => m.SenderId);
        // Mỗi đính kèm dùng cho tối đa một tin.
        builder.HasIndex(m => m.AttachmentId).IsUnique();
        // Chống gửi trùng khi gửi lại (Đợt 10): một mã client chỉ thành một tin của người gửi trong hội thoại.
        builder
            .HasIndex(m => new
            {
                m.ConversationId,
                m.SenderId,
                m.ClientMessageId,
            })
            .IsUnique()
            .HasFilter("client_message_id IS NOT NULL");

        builder
            .HasOne<Conversation>()
            .WithMany()
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<ChatAttachment>()
            .WithOne()
            .HasForeignKey<Message>(m => m.AttachmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ChatAttachmentConfiguration : IEntityTypeConfiguration<ChatAttachment>
{
    public void Configure(EntityTypeBuilder<ChatAttachment> builder)
    {
        builder.ToTable(
            "chat_attachments",
            t =>
                t.HasCheckConstraint(
                    "ck_chat_attachments_size",
                    $"size_bytes > 0 AND size_bytes <= {ChatAttachment.MaxFileSizeBytes}"
                )
        );
        builder.HasKey(a => a.Id);
        builder.Property(a => a.StorageKey).HasMaxLength(ChatAttachment.StorageKeyMaxLength);
        builder.Property(a => a.FileName).HasMaxLength(ChatAttachment.FileNameMaxLength);
        builder.Property(a => a.ContentType).HasMaxLength(ChatAttachment.ContentTypeMaxLength);
        builder.Ignore(a => a.IsImage);

        builder.HasIndex(a => a.StorageKey).IsUnique();
        builder.HasIndex(a => a.ConversationId);
        builder.HasIndex(a => a.UploaderId);
        // Job dọn tệp mồ côi (chưa gắn tin, quá 24 giờ).
        builder.HasIndex(a => a.UploadedAt).HasFilter("attached_at IS NULL");

        builder
            .HasOne<Conversation>()
            .WithMany()
            .HasForeignKey(a => a.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(a => a.UploaderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Type).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(n => n.Title).HasMaxLength(Notification.TitleMaxLength);
        builder.Property(n => n.Body).HasMaxLength(Notification.BodyMaxLength);
        builder.Property(n => n.Data).HasColumnType("jsonb");
        builder.Ignore(n => n.IsRead);

        // Danh sách/đếm chưa đọc của tôi, mới nhất trước.
        builder
            .HasIndex(n => new
            {
                n.UserId,
                n.ReadAt,
                n.CreatedAt,
            })
            .IsDescending(false, false, true);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class WhiteboardSnapshotConfiguration : IEntityTypeConfiguration<WhiteboardSnapshot>
{
    public void Configure(EntityTypeBuilder<WhiteboardSnapshot> builder)
    {
        builder.ToTable(
            "whiteboard_snapshots",
            t =>
            {
                t.HasCheckConstraint(
                    "ck_whiteboard_snapshots_stroke_count",
                    $"stroke_count BETWEEN 0 AND {WhiteboardSnapshot.MaxStrokes}"
                );
                // Thuộc đúng một phòng: buổi 1-1 hoặc lớp nhóm (Đợt 3).
                t.HasCheckConstraint(
                    "ck_whiteboard_snapshots_room",
                    "num_nonnulls(booking_session_id, group_class_id) = 1"
                );
            }
        );
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Reason).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(s => s.Data).HasColumnType("jsonb");

        builder.HasIndex(s => new { s.BookingSessionId, s.CreatedAt });
        builder.HasIndex(s => new { s.GroupClassId, s.CreatedAt });
        builder.Ignore(s => s.RoomId);
        builder.HasIndex(s => s.CreatedBy);

        builder
            .HasOne<BookingSession>()
            .WithMany()
            .HasForeignKey(s => s.BookingSessionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<GroupClass>()
            .WithMany()
            .HasForeignKey(s => s.GroupClassId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(s => s.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LectureSegmentConfiguration : IEntityTypeConfiguration<LectureSegment>
{
    public void Configure(EntityTypeBuilder<LectureSegment> builder)
    {
        builder.ToTable(
            "lecture_segments",
            t =>
            {
                t.HasCheckConstraint("ck_lecture_segments_time", "ended_at > started_at");
                t.HasCheckConstraint(
                    "ck_lecture_segments_room",
                    "num_nonnulls(booking_session_id, group_class_id) = 1"
                );
            }
        );
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Text).HasMaxLength(LectureSegment.TextMaxLength);

        // "Em chưa hiểu" lấy theo khoảng thời gian; tóm tắt lấy cả buổi theo thứ tự nói.
        builder.HasIndex(s => new { s.BookingSessionId, s.StartedAt });
        builder.HasIndex(s => new { s.GroupClassId, s.StartedAt });
        builder.Ignore(s => s.RoomId);
        builder.HasIndex(s => s.SpeakerUserId);
        builder.HasIndex(s => s.CreatedAt);

        builder
            .HasOne<BookingSession>()
            .WithMany()
            .HasForeignKey(s => s.BookingSessionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<GroupClass>()
            .WithMany()
            .HasForeignKey(s => s.GroupClassId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(s => s.SpeakerUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class DeviceTokenConfiguration : IEntityTypeConfiguration<DeviceToken>
{
    public void Configure(EntityTypeBuilder<DeviceToken> builder)
    {
        builder.ToTable("device_tokens");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Token).HasMaxLength(DeviceToken.TokenMaxLength);
        builder.Property(d => d.TokenHash).HasMaxLength(64).IsFixedLength();
        builder
            .Property(d => d.Platform)
            .HasConversion<string>()
            .HasMaxLength(EnumColumn.MaxLength);

        // Mỗi token đúng một chủ (đăng ký lại ⇒ chuyển chủ). Khoá duy nhất trên hash vì token dài vượt giới hạn index.
        builder.HasIndex(d => d.TokenHash).IsUnique();
        builder.HasIndex(d => d.UserId);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
