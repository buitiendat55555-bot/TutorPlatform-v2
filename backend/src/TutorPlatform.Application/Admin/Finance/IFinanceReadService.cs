using TutorPlatform.Application.Common.Paging;

namespace TutorPlatform.Application.Admin.Finance;

/// <summary>
/// Truy vấn đối soát tài chính cho admin (P13). Infrastructure cài bằng SQL aggregate trên <c>ledger_*</c>,
/// <c>payments</c>, <c>booking_sessions</c> — chỉ đọc, không khoá.
/// </summary>
public interface IFinanceReadService
{
    /// <summary>Số mục tối đa liệt kê trong mỗi kiểm tra toàn vẹn bị lỗi.</summary>
    const int MaxListedItems = 20;

    /// <summary>Giao dịch cổng mới nhất trước, kèm lịch, học viên, gia sư.</summary>
    Task<PagedResult<AdminPaymentDto>> ListPaymentsAsync(
        PaymentListCriteria criteria,
        PageRequest page,
        CancellationToken cancellationToken = default
    );

    /// <summary>Tổng hợp tài chính cho journal tạo trong [<paramref name="fromUtc"/>, <paramref name="toUtc"/>).</summary>
    Task<FinanceTotals> GetTotalsAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Dòng tiền cho biểu đồ xu hướng (mỗi bút toán một dòng) trong [<paramref name="fromUtc"/>,
    /// <paramref name="toUtc"/>): tiền vào qua cổng, giải ngân cho gia sư, phí nền tảng. Số tiền luôn dương.
    /// </summary>
    Task<IReadOnlyList<FinanceMovement>> ListMovementsAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default
    );

    /// <summary>Dữ kiện các bất biến sổ cái trên dữ liệu hiện tại.</summary>
    Task<IntegrityFacts> GetIntegrityFactsAsync(CancellationToken cancellationToken = default);
}
