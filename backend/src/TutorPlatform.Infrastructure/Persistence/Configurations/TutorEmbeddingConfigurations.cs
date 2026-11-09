using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pgvector;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class TutorProfileEmbeddingConfiguration
    : IEntityTypeConfiguration<TutorProfileEmbedding>
{
    public const string EmbeddingProperty = "Embedding";

    public void Configure(EntityTypeBuilder<TutorProfileEmbedding> builder)
    {
        builder.ToTable("tutor_profile_embeddings");
        builder.HasKey(e => e.TutorProfileId);
        builder.Property(e => e.TutorProfileId).ValueGeneratedNever();
        builder.Property(e => e.ContentHash).HasMaxLength(TutorProfileEmbedding.HashLength);
        builder.Property(e => e.Model).HasMaxLength(TutorProfileEmbedding.ModelMaxLength);

        builder
            .Property<Vector>(EmbeddingProperty)
            .HasColumnType($"vector({DocumentChunkConfiguration.EmbeddingDimensions})")
            .IsRequired();
        // HNSW cosine như document_chunks (ADR 0013); số hồ sơ nhỏ nhưng giữ chỉ mục để truy vấn không đổi khi lớn lên.
        builder
            .HasIndex(EmbeddingProperty)
            .HasMethod("hnsw")
            .HasOperators("vector_cosine_ops")
            .HasStorageParameter("m", 16)
            .HasStorageParameter("ef_construction", 64);

        builder
            .HasOne<TutorProfile>()
            .WithOne()
            .HasForeignKey<TutorProfileEmbedding>(e => e.TutorProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
