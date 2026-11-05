using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Application.Payments.Abstractions;

/// <summary>Nạp <see cref="Payment"/> để đổi trạng thái (theo dõi thay đổi, có concurrency token xmin).</summary>
public interface IPaymentRepository
{
    /// <summary>
    /// Giao dịch theo <paramref name="txnRef"/>, khoá dòng tới hết giao dịch hiện tại (<c>FOR NO KEY UPDATE</c>) để hai IPN
    /// song song cùng mã xử lý tuần tự — bên sau thấy trạng thái đã chốt (P7). Phải gọi trong
    /// <c>IUnitOfWork.ExecuteInTransactionAsync</c>.
    /// </summary>
    Task<Payment?> GetByTxnRefForUpdateAsync(
        string txnRef,
        CancellationToken cancellationToken = default
    );
}
