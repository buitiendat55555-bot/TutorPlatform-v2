using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable(
            "reviews",
            t =>
                t.HasCheckConstraint(
                    "ck_reviews_rating",
                    $"rating BETWEEN {Review.MinRating} AND {Review.MaxRating}"
                )
        );
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Comment).HasMaxLength(Review.CommentMaxLength);

        // Một đánh giá cho mỗi lịch đặt (D8).
        builder.HasIndex(r => r.BookingId).IsUnique();
        // Danh sách đánh giá công khai của gia sư, mới nhất trước.
        builder.HasIndex(r => new { r.TutorProfileId, r.CreatedAt });

        builder
            .HasOne<Booking>()
            .WithOne()
            .HasForeignKey<Review>(r => r.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(r => r.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<TutorProfile>()
            .WithMany()
            .HasForeignKey(r => r.TutorProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
