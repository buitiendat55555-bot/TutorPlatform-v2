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
    /// Khoá lịch của gia sư rồi của học viên tới hết giao dịch hiện tại (PostgreSQL advisory lock), để các lệnh đặt
    /// lịch song song cho cùng gia sư/học viên kiểm trùng và lưu tuần tự. Luôn khoá theo thứ tự gia sư → học viên nên
    /// không tạo vòng chờ. Phải gọi trong <c>IUnitOfWork.ExecuteInTransactionAsync</c>.
    /// </summary>
    Task LockSchedulesAsync(
        Guid tutorProfileId,
        Guid studentId,
        CancellationToken cancellationToken = default
    );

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
    /// <paramref name="now"/> hoặc tạo từ <paramref name="createdBefore"/> trở về trước (<see cref="Booking.IsExpiredAt"/>
    /// — job hết hạn lịch chờ).
    /// </summary>
    Task<IReadOnlyList<Booking>> GetExpiredPendingAsync(
        DateTimeOffset now,
        DateTimeOffset createdBefore,
        int max,
        CancellationToken cancellationToken = default
    );
}
