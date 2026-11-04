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

    public async Task<IReadOnlyList<Booking>> GetDueForReminderAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        int max,
        CancellationToken cancellationToken = default
    ) =>
        await db
            .Bookings.Include(b => b.Sessions)
            .Where(b =>
                b.Status == BookingStatus.Confirmed
                && b.Sessions.Any(s =>
                    s.Status == SessionStatus.Scheduled
                    && !s.ReminderSent
                    && s.StartsAt >= from
                    && s.StartsAt <= to
                )
            )
            .OrderBy(b => b.Id)
            .Take(max)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Booking>> GetExpiredPendingAsync(
        DateTimeOffset now,
        int max,
        CancellationToken cancellationToken = default
    ) =>
        await db
            .Bookings.Include(b => b.Sessions)
            .Where(b => b.Status == BookingStatus.Pending && b.Sessions.Any(s => s.StartsAt <= now))
            .OrderBy(b => b.Id)
            .Take(max)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
}
