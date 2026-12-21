using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Application.Admin.Finance;

/// <summary>Giao dịch cổng thanh toán cho admin đối soát: kèm lịch đặt, học viên, gia sư, mã giao dịch phía cổng.</summary>
public sealed record AdminPaymentDto(
    Guid Id,
    string TxnRef,
    Guid BookingId,
    Guid StudentId,
    string StudentName,
    string StudentEmail,
    Guid TutorId,
    string TutorName,
    decimal Amount,
    PaymentProvider Provider,
    PaymentStatus Status,
    string? ProviderTxnNo,
    string? ResponseCode,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? ProcessedAt
);

/// <summary>
/// Tổng hợp tài chính (VND). Các số theo khoảng ngày tính trên journal tạo trong khoảng; <see cref="EscrowHeld"/>,
/// <see cref="PendingWithdrawals"/>, <see cref="PendingWithdrawalCount"/> là số hiện tại.
/// </summary>
/// <param name="From">Từ ngày (giờ Việt Nam, gồm cả ngày này).</param>
/// <param name="To">Đến ngày (giờ Việt Nam, gồm cả ngày này).</param>
/// <param name="GatewayInflow">Tiền vào qua cổng thanh toán (journal Deposit + DepositToWallet).</param>
/// <param name="WalletPayments">Lịch trả bằng số dư ví (journal WalletPayment).</param>
/// <param name="EscrowHeld">Tổng số dư Escrow đang giữ hiện tại.</param>
/// <param name="ReleasedToTutors">Đã giải ngân cho gia sư (sau phí).</param>
/// <param name="PlatformFees">Phí nền tảng thu được khi giải ngân.</param>
/// <param name="Refunded">Đã hoàn về ví học viên.</param>
/// <param name="Withdrawn">Đã chuyển khoản cho người rút (admin duyệt).</param>
/// <param name="PendingWithdrawals">Tiền đang giữ chờ duyệt rút hiện tại.</param>
/// <param name="PendingWithdrawalCount">Số yêu cầu rút đang chờ duyệt.</param>
/// <param name="PromotionsFunded">Chi phí khuyến mãi nền tảng chịu khi giải ngân buổi có mã giảm giá (journal Release, dương = chi).</param>
public sealed record FinanceSummaryDto(
    DateOnly From,
    DateOnly To,
    decimal GatewayInflow,
    decimal WalletPayments,
    decimal EscrowHeld,
    decimal ReleasedToTutors,
    decimal PlatformFees,
    decimal Refunded,
    decimal Withdrawn,
    decimal PendingWithdrawals,
    int PendingWithdrawalCount,
    decimal PromotionsFunded = 0m
);

/// <summary>Một ngày (giờ Việt Nam) của biểu đồ xu hướng; ngày không có giao dịch vẫn có mặt với số 0.</summary>
/// <param name="Date">Ngày theo giờ Việt Nam.</param>
/// <param name="GatewayInflow">Tiền vào qua cổng trong ngày.</param>
/// <param name="ReleasedToTutors">Đã giải ngân cho gia sư (sau phí) trong ngày.</param>
/// <param name="PlatformFees">Phí nền tảng thu trong ngày.</param>
public sealed record FinanceTrendPointDto(
    DateOnly Date,
    decimal GatewayInflow,
    decimal ReleasedToTutors,
    decimal PlatformFees
);

/// <summary>Xu hướng tài chính theo ngày cho trang tổng quan admin.</summary>
public sealed record FinanceTrendDto(
    DateOnly From,
    DateOnly To,
    IReadOnlyList<FinanceTrendPointDto> Days
);

/// <summary>Loại dòng tiền vẽ trên biểu đồ xu hướng.</summary>
public enum FinanceMovementKind
{
    GatewayInflow,
    ReleasedToTutors,
    PlatformFees,
}

/// <summary>Một bút toán thô (thời điểm UTC của journal, số tiền dương) để Application gom theo ngày giờ VN.</summary>
public sealed record FinanceMovement(DateTimeOffset At, FinanceMovementKind Kind, decimal Amount);

/// <summary>Kết quả kiểm tra toàn vẹn sổ cái: <see cref="Ok"/> khi mọi kiểm tra đạt.</summary>
public sealed record IntegrityReportDto(
    bool Ok,
    IReadOnlyList<IntegrityCheckDto> Checks,
    DateTimeOffset CheckedAt
);

/// <summary>Một kiểm tra: <see cref="Name"/> là mã máy đọc ổn định, <see cref="Detail"/> mô tả tiếng Việt.</summary>
public sealed record IntegrityCheckDto(string Name, bool Ok, string Detail);

/// <summary>Số liệu tài chính theo khoảng thời gian (Infrastructure tính bằng SQL aggregate).</summary>
public sealed record FinanceTotals(
    decimal GatewayInflow,
    decimal WalletPayments,
    decimal EscrowHeld,
    decimal ReleasedToTutors,
    decimal PlatformFees,
    decimal Refunded,
    decimal Withdrawn,
    decimal PendingWithdrawals,
    int PendingWithdrawalCount,
    decimal PromotionsFunded = 0m
);

/// <summary>Tài khoản có số dư khác tổng bút toán.</summary>
public sealed record AccountMismatch(
    Guid AccountId,
    Guid? OwnerUserId,
    LedgerAccountType Type,
    decimal Balance,
    decimal EntriesTotal
);

/// <summary>
/// Dữ kiện thô cho kiểm tra toàn vẹn (Infrastructure truy vấn; danh sách tối đa
/// <see cref="IFinanceReadService.MaxListedItems"/> mục, số đếm là tổng thật).
/// </summary>
public sealed record IntegrityFacts(
    decimal TotalBalance,
    int MismatchedAccountCount,
    IReadOnlyList<AccountMismatch> MismatchedAccounts,
    int UnbalancedJournalCount,
    IReadOnlyList<Guid> UnbalancedJournals,
    int PaymentsWithoutDepositCount,
    IReadOnlyList<string> PaymentsWithoutDeposit,
    int NegativeUserAccountCount,
    IReadOnlyList<Guid> NegativeUserAccounts,
    decimal EscrowBalance,
    decimal HeldSessionAmount
);

/// <summary>Điều kiện lọc giao dịch: trạng thái và khoảng thời gian tạo [FromUtc, ToUtc).</summary>
public sealed record PaymentListCriteria(
    PaymentStatus? Status,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc
);
