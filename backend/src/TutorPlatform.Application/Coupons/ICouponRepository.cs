using TutorPlatform.Domain.Coupons;

namespace TutorPlatform.Application.Coupons;

/// <summary>
/// Nạp <see cref="Coupon"/> để đổi (theo dõi thay đổi, concurrency token xmin) và khoá dòng tới hết giao dịch hiện tại
/// (<c>FOR NO KEY UPDATE</c>): mọi lượt giữ/trả lượt và sửa mã cho cùng một mã chạy tuần tự nên không vượt tổng lượt.
/// Phải gọi trong <c>IUnitOfWork.ExecuteInTransactionAsync</c>.
/// </summary>
public interface ICouponRepository
{
    /// <summary>Mã theo <paramref name="normalizedCode"/> (đã <see cref="Coupon.NormalizeCode"/>); <c>null</c> nếu không có.</summary>
    Task<Coupon?> GetByCodeForUpdateAsync(
        string normalizedCode,
        CancellationToken cancellationToken = default
    );

    Task<Coupon?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
}
