using TutorPlatform.Domain.Withdrawals;

namespace TutorPlatform.Application.Withdrawals.Abstractions;

/// <summary>Nạp <see cref="Withdrawal"/> để đổi trạng thái (theo dõi thay đổi, concurrency token xmin).</summary>
public interface IWithdrawalRepository
{
    /// <summary>
    /// Yêu cầu rút theo id, khoá dòng tới hết giao dịch hiện tại (<c>FOR NO KEY UPDATE</c>) — thứ tự khoá luôn là yêu
    /// cầu rút → tài khoản sổ cái, nên duyệt/từ chối/huỷ song song xử lý tuần tự và bên sau thấy trạng thái đã chốt
    /// (409) thay vì lỗi số dư. Phải gọi trong <c>IUnitOfWork.ExecuteInTransactionAsync</c>.
    /// </summary>
    Task<Withdrawal?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
}
