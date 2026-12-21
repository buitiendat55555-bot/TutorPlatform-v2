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

    public async Task LockTutorScheduleAsync(
        Guid tutorProfileId,
        CancellationToken cancellationToken = default
    )
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "LockTutorScheduleAsync phải chạy trong giao dịch (IUnitOfWork.ExecuteInTransactionAsync)."
            );
        }

        var tutorKey = $"booking:tutor:{tutorProfileId}";
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({tutorKey}, 0))",
            cancellationToken
        );
    }

    /// <summary>
    /// <c>pg_advisory_xact_lock</c> theo khoá băm từ id (tiền tố tách không gian gia sư/học viên); tự nhả khi giao dịch
    /// commit/rollback. Không khoá dòng <c>tutor_profiles</c> để không tranh với khoá tính điểm đánh giá (D8).
    /// </summary>
    public async Task LockSchedulesAsync(
        Guid tutorProfileId,
        Guid studentId,
        CancellationToken cancellationToken = default
    )
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "LockSchedulesAsync phải chạy trong giao dịch (IUnitOfWork.ExecuteInTransactionAsync)."
            );
        }

        var tutorKey = $"booking:tutor:{tutorProfileId}";
        var studentKey = $"booking:student:{studentId}";
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({tutorKey}, 0))",
            cancellationToken
        );
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({studentKey}, 0))",
            cancellationToken
        );
    }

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
            // Lô theo buổi đến hạn sớm nhất: khi tồn đọng nhiều hơn max, buổi gần giờ nhất được nhắc trước.
            .OrderBy(b =>
                b.Sessions.Where(s =>
                        s.Status == SessionStatus.Scheduled
                        && !s.ReminderSent
                        && s.StartsAt >= from
                        && s.StartsAt <= to
                    )
                    .Min(s => s.StartsAt)
            )
            .ThenBy(b => b.Id)
            .Take(max)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetExpiredUnconfirmedIdsAsync(
        DateTimeOffset now,
        DateTimeOffset unpaidCreatedBefore,
        DateTimeOffset paidBefore,
        IReadOnlyCollection<Guid> exclude,
        int max,
        CancellationToken cancellationToken = default
    ) =>
        await db
            .Bookings.AsNoTracking()
            .Where(b =>
                !exclude.Contains(b.Id)
                && (b.Status == BookingStatus.AwaitingPayment || b.Status == BookingStatus.Pending)
                && (
                    b.Sessions.Any(s => s.StartsAt <= now)
                    || (
                        b.Status == BookingStatus.AwaitingPayment
                        && b.CreatedAt <= unpaidCreatedBefore
                    )
                    || (
                        b.Status == BookingStatus.Pending && (b.PaidAt ?? b.CreatedAt) <= paidBefore
                    )
                )
            )
            .OrderBy(b => b.Id)
            .Select(b => b.Id)
            .Take(max)
            .ToListAsync(cancellationToken);
}
