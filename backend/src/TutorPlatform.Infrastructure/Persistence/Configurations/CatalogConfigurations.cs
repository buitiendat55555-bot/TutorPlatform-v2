using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Catalog;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> builder)
    {
        builder.ToTable("subjects");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).HasMaxLength(Subject.NameMaxLength);
        builder.Property(s => s.Slug).HasMaxLength(Subject.SlugMaxLength);
        builder.HasIndex(s => s.Slug).IsUnique();
    }
}

internal sealed class GradeLevelConfiguration : IEntityTypeConfiguration<GradeLevel>
{
    public void Configure(EntityTypeBuilder<GradeLevel> builder)
    {
        builder.ToTable("grade_levels");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Name).HasMaxLength(GradeLevel.NameMaxLength);
        builder.Property(g => g.Slug).HasMaxLength(GradeLevel.SlugMaxLength);
        builder.HasIndex(g => g.Slug).IsUnique();
    }
}
