using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Bookings.Abstractions;

/// <summary>
/// Nạp trọn aggregate <see cref="Booking"/> (kèm mọi buổi học) để đổi trạng thái. Entity trả về được theo dõi thay
/// đổi (kèm concurrency token); lưu bằng <c>IAppDbContext.SaveChangesAsync</c>.
/// </summary>
public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tối đa <paramref name="max"/> booking <see cref="BookingStatus.Confirmed"/> có buổi
    /// <see cref="SessionStatus.Scheduled"/> chưa nhắc, bắt đầu trong [<paramref name="from"/>, <paramref name="to"/>]
    /// (job nhắc lịch — D9).
    /// </summary>
    Task<IReadOnlyList<Booking>> GetDueForReminderAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        int max,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Tối đa <paramref name="max"/> booking <see cref="BookingStatus.Pending"/> có buổi đầu đã tới giờ ở
    /// <paramref name="now"/> (<see cref="Booking.IsExpiredAt"/> — job hết hạn lịch chờ).
    /// </summary>
    Task<IReadOnlyList<Booking>> GetExpiredPendingAsync(
        DateTimeOffset now,
        int max,
        CancellationToken cancellationToken = default
    );
}
