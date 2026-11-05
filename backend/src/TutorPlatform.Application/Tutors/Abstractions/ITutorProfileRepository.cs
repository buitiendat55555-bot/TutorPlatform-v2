using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Tutors.Abstractions;

/// <summary>
/// Nạp trọn aggregate <see cref="TutorProfile"/> (môn–cấp, bằng cấp, lịch rảnh) để sửa. Application không gọi được
/// <c>Include</c> của EF Core nên việc nạp kèm tập con nằm ở Infrastructure. Entity trả về được theo dõi thay đổi;
/// lưu bằng <c>IAppDbContext.SaveChangesAsync</c>.
/// </summary>
public interface ITutorProfileRepository
{
    Task<TutorProfile?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    Task<TutorProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Nạp hồ sơ (không kèm tập con) và KHOÁ dòng tới hết giao dịch hiện tại (PostgreSQL <c>FOR NO KEY UPDATE</c>) để
    /// tính lại điểm đánh giá tuần tự theo từng gia sư (D8). Phải gọi trong <c>IUnitOfWork.ExecuteInTransactionAsync</c>.
    /// </summary>
    Task<TutorProfile?> GetForRatingUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );
}
