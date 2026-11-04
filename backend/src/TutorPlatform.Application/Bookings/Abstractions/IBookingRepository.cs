using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Bookings.Abstractions;

/// <summary>
/// Nạp trọn aggregate <see cref="Booking"/> (kèm mọi buổi học) để đổi trạng thái. Entity trả về được theo dõi thay
/// đổi (kèm concurrency token); lưu bằng <c>IAppDbContext.SaveChangesAsync</c>.
/// </summary>
public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
