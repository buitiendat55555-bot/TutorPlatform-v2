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
    /// <summary>
    /// Chỉ khoá lịch của gia sư (cùng khoá với <see cref="LockSchedulesAsync"/>) — dùng khi mở lớp học nhóm để không chen giờ
    /// với một lệnh đặt lịch 1-1 song song. Phải gọi trong <c>IUnitOfWork.ExecuteInTransactionAsync</c>.
    /// </summary>
    Task LockTutorScheduleAsync(Guid tutorProfileId, CancellationToken cancellationToken = default);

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
    /// Id của tối đa <paramref name="max"/> booking cần hết hạn (cùng điều kiện với <see cref="Booking.IsExpiredAt"/> — job
    /// hết hạn), chỉ project Id, không theo dõi: buổi đầu đã tới giờ ở <paramref name="now"/>, HOẶC
    /// <see cref="BookingStatus.AwaitingPayment"/> tạo từ <paramref name="unpaidCreatedBefore"/> trở về trước (quá hạn thanh
    /// toán), HOẶC <see cref="BookingStatus.Pending"/> trả từ <paramref name="paidBefore"/> trở về trước (gia sư không phản
    /// hồi). Bỏ qua <paramref name="exclude"/> (phần tử đang lỗi liên tiếp); thứ tự theo id ổn định.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetExpiredUnconfirmedIdsAsync(
        DateTimeOffset now,
        DateTimeOffset unpaidCreatedBefore,
        DateTimeOffset paidBefore,
        IReadOnlyCollection<Guid> exclude,
        int max,
        CancellationToken cancellationToken = default
    );
}
