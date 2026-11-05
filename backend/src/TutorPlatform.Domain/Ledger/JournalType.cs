namespace TutorPlatform.Domain.Ledger;

/// <summary>Loại nghiệp vụ của một journal (nhóm bút toán cân bằng).</summary>
public enum JournalType
{
    /// <summary>Học viên trả lịch qua cổng: GatewayClearing → Escrow học viên.</summary>
    Deposit = 0,

    /// <summary>Tiền vào từ cổng nhưng lịch đã hết hạn/mất chỗ (P7): GatewayClearing → Available học viên.</summary>
    DepositToWallet = 1,

    /// <summary>Học viên trả lịch bằng ví (P6): Available → Escrow.</summary>
    WalletPayment = 2,

    /// <summary>Hoàn tiền buổi huỷ hợp lệ (P5): Escrow → Available học viên.</summary>
    Refund = 3,

    /// <summary>Giải ngân buổi (P3): Escrow học viên → Available gia sư + PlatformRevenue.</summary>
    Release = 4,

    /// <summary>Yêu cầu rút (P11): Available → WithdrawalHold.</summary>
    WithdrawalRequest = 5,

    /// <summary>Admin duyệt rút: WithdrawalHold → PayoutClearing.</summary>
    WithdrawalPaid = 6,

    /// <summary>Rút bị từ chối/huỷ: WithdrawalHold → Available.</summary>
    WithdrawalReturned = 7,
}
