using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Ledger;

/// <summary>
/// Bút toán bất biến (chỉ thêm) của một <see cref="Journal"/>: cộng <see cref="Amount"/> (âm = trừ) vào tài khoản
/// <see cref="AccountId"/>; <see cref="BalanceAfter"/> là số dư ngay sau bút toán (đối soát).
/// </summary>
public sealed class LedgerEntry : Entity
{
    private LedgerEntry() { }

    internal LedgerEntry(Guid journalId, Guid accountId, decimal amount, decimal balanceAfter)
    {
        JournalId = journalId;
        AccountId = accountId;
        Amount = amount;
        BalanceAfter = balanceAfter;
    }

    public Guid JournalId { get; private set; }

    public Guid AccountId { get; private set; }

    /// <summary>Số tiền (VND nguyên, khác 0); tổng các bút toán của một journal bằng 0.</summary>
    public decimal Amount { get; private set; }

    public decimal BalanceAfter { get; private set; }
}
