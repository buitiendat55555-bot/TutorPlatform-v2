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
}
