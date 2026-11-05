using TutorPlatform.Domain.Withdrawals;

namespace TutorPlatform.Application.Wallet;

/// <summary>
/// Cấu hình ví/rút tiền (singleton, P11): số tiền rút tối thiểu <c>Payments:MinWithdrawal</c> (VND nguyên, mặc định
/// 50.000). Infrastructure dựng từ cấu hình.
/// </summary>
public sealed class WalletSettings
{
    public const int BankAccountMinLength = 6;
    public const int BankAccountMaxLength = 20;

    public WalletSettings(
        decimal minWithdrawal = Withdrawal.DefaultMinAmount,
        bool payoutsBlocked = false
    )
    {
        PayoutsBlocked = payoutsBlocked;
        if (!IsValidMinWithdrawal(minWithdrawal))
        {
            throw new ArgumentOutOfRangeException(
                nameof(minWithdrawal),
                minWithdrawal,
                "Số tiền rút tối thiểu phải là số nguyên VND > 0."
            );
        }

        MinWithdrawal = minWithdrawal;
    }

    public static WalletSettings Default { get; } = new();

    /// <summary>Số tiền rút tối thiểu (VND).</summary>
    public decimal MinWithdrawal { get; }

    /// <summary>
    /// Admin không được duyệt (chi) yêu cầu rút tiền: bật khi cổng giả lập chạy ngoài Development/Testing
    /// (<c>Payments:Simulator:AllowInNonDevelopment</c>) — tiền vào hệ thống là tiền giả lập và tiền trong sổ cái hoán đổi
    /// được (tiền giả của học viên thành tiền giải ngân của gia sư), nên chặn mọi lần chi thay vì lần vết từng đồng.
    /// </summary>
    public bool PayoutsBlocked { get; }

    public static bool IsValidMinWithdrawal(decimal amount) =>
        amount > 0 && decimal.Truncate(amount) == amount;
}
