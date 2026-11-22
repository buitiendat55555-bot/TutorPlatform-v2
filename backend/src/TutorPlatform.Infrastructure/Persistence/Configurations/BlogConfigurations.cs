using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Blog;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class BlogPostConfiguration : IEntityTypeConfiguration<BlogPost>
{
    public const string TableName = "blog_posts";

    public void Configure(EntityTypeBuilder<BlogPost> builder)
    {
        builder.ToTable(
            TableName,
            t =>
                t.HasCheckConstraint(
                    "ck_blog_posts_published_at",
                    "(status = 'Published' AND published_at IS NOT NULL) OR (status = 'Draft' AND published_at IS NULL)"
                )
        );
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Slug).HasMaxLength(BlogPost.SlugMaxLength).IsRequired();
        builder.Property(p => p.Title).HasMaxLength(BlogPost.TitleMaxLength).IsRequired();
        builder.Property(p => p.Summary).HasMaxLength(BlogPost.SummaryMaxLength).IsRequired();
        builder.Property(p => p.BodyMarkdown).IsRequired();
        builder.Property(p => p.CoverImageUrl).HasMaxLength(BlogPost.CoverImageUrlMaxLength);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(p => p.Tags).HasColumnType("text[]").IsRequired();

        builder.HasIndex(p => p.Slug).IsUnique();
        // Danh sách công khai: lọc trạng thái, sắp theo ngày xuất bản mới nhất.
        builder.HasIndex(p => new { p.Status, p.PublishedAt });
        builder.HasIndex(p => p.Tags).HasMethod("gin");

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(p => p.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
