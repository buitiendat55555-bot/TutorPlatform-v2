using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pgvector;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class LearningDocumentConfiguration : IEntityTypeConfiguration<LearningDocument>
{
    public void Configure(EntityTypeBuilder<LearningDocument> builder)
    {
        builder.ToTable("learning_documents");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Kind).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(d => d.Title).HasMaxLength(LearningDocument.TitleMaxLength);
        builder.Property(d => d.FileName).HasMaxLength(LearningDocument.FileNameMaxLength);
        builder.Property(d => d.ContentType).HasMaxLength(100);
        builder.Property(d => d.Sha256).HasMaxLength(64);
        builder.Property(d => d.StorageKey).HasMaxLength(300);
        builder.Property(d => d.NoteText).HasMaxLength(200_000);
        builder.Property(d => d.ErrorCode).HasMaxLength(64);

        // Danh sách của tôi; tìm bản trùng; tài liệu của một buổi học; worker nhận việc.
        builder.HasIndex(d => new { d.OwnerId, d.CreatedAt }).IsDescending(false, true);
        // Chống trùng nội dung (cùng chủ + cùng buổi học + cùng SHA-256); NULLS NOT DISTINCT để bookingId = null cũng được kiểm.
        builder
            .HasIndex(d => new
            {
                d.OwnerId,
                d.BookingId,
                d.Sha256,
            })
            .IsUnique()
            .AreNullsDistinct(false);
        builder.HasIndex(d => d.BookingId);
        builder.HasIndex(d => new { d.Status, d.NextAttemptAt });

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(d => d.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
        // Buổi học bị xoá không xoá tài liệu của người dùng; tài liệu trở về riêng tư của người tải.
        builder
            .HasOne<Booking>()
            .WithMany()
            .HasForeignKey(d => d.BookingId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class DocumentChunkConfiguration : IEntityTypeConfiguration<DocumentChunk>
{
    /// <summary>Số chiều embedding (nomic-embed-text); đổi model ⇒ migration mới (ADR 0013).</summary>
    public const int EmbeddingDimensions = 768;

    public const string EmbeddingProperty = "Embedding";

    public void Configure(EntityTypeBuilder<DocumentChunk> builder)
    {
        builder.ToTable("document_chunks");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Content).HasMaxLength(DocumentChunk.ContentMaxLength);
        builder.Property(c => c.Section).HasMaxLength(DocumentChunk.SectionMaxLength);

        // Vector là thuộc tính bóng: Domain không phụ thuộc thư viện vector.
        builder
            .Property<Vector>(EmbeddingProperty)
            .HasColumnType($"vector({EmbeddingDimensions})")
            .IsRequired();

        builder.HasIndex(c => c.DocumentId);
        builder.HasIndex(c => c.OwnerId);
        builder.HasIndex(c => c.BookingId);
        // HNSW cosine (m=16, ef_construction=64) — truy vấn dùng toán tử <=> (ADR 0013).
        builder
            .HasIndex(EmbeddingProperty)
            .HasMethod("hnsw")
            .HasOperators("vector_cosine_ops")
            .HasStorageParameter("m", 16)
            .HasStorageParameter("ef_construction", 64);

        builder
            .HasOne<LearningDocument>()
            .WithMany()
            .HasForeignKey(c => c.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
