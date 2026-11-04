using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>Nạp trọn aggregate <see cref="Booking"/> kèm buổi học (theo dõi thay đổi, có concurrency token xmin).</summary>
public sealed class BookingRepository(AppDbContext db) : IBookingRepository
{
    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db
            .Bookings.Include(b => b.Sessions)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
}
