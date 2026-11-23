namespace TutorPlatform.Domain.Ledger;

/// <summary>
/// Loại tài khoản sổ cái (P2). Tài khoản người dùng (<see cref="Available"/>, <see cref="Escrow"/>,
/// <see cref="WithdrawalHold"/>) có chủ và số dư không bao giờ âm; tài khoản hệ thống không có chủ và có thể âm
/// (vd. <see cref="GatewayClearing"/> âm đúng bằng tiền đã vào từ VNPay) — tổng mọi tài khoản luôn bằng 0.
/// </summary>
public enum LedgerAccountType
{
    /// <summary>Số dư dùng được của người dùng (trả lịch bằng ví, rút tiền).</summary>
    Available = 0,

    /// <summary>Tiền học viên đã trả đang giữ chờ buổi học (escrow).</summary>
    Escrow = 1,

    /// <summary>Tiền đang chờ admin duyệt rút (P11).</summary>
    WithdrawalHold = 2,

    /// <summary>Phí nền tảng thu được (hệ thống).</summary>
    PlatformRevenue = 3,

    /// <summary>Đối ứng tiền vào từ cổng thanh toán (hệ thống, âm).</summary>
    GatewayClearing = 4,

    /// <summary>Đối ứng tiền đã chuyển khoản ra ngân hàng khi rút (hệ thống, dương).</summary>
    PayoutClearing = 5,

    /// <summary>
    /// Chi phí khuyến mãi nền tảng chịu (hệ thống, âm): mỗi lần giải ngân buổi có mã giảm giá ghi −(phần giảm), để học
    /// viên trả ít hơn mà gia sư vẫn nhận đủ (ADR 0016). Không phải tài khoản của người dùng nào.
    /// </summary>
    PromotionExpense = 6,
}

public static class LedgerAccountTypeExtensions
{
    /// <summary>Loại tài khoản thuộc về một người dùng (có chủ, số dư ≥ 0).</summary>
    public static bool IsUserAccount(this LedgerAccountType type) =>
        type
            is LedgerAccountType.Available
                or LedgerAccountType.Escrow
                or LedgerAccountType.WithdrawalHold;
}
