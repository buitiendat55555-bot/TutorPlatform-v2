using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Ledger;

/// <summary>
/// Tài khoản sổ cái ghi sổ kép (P2). <see cref="Balance"/> chỉ đổi qua <see cref="Journal.Create"/> (luôn kèm bút
/// toán <see cref="LedgerEntry"/>), nên bất biến "balance = tổng entries" kiểm được. Tài khoản người dùng không bao giờ
/// âm (kiểm ở đây + CHECK ở CSDL). Mỗi (chủ, loại) có đúng một tài khoản.
/// </summary>
public sealed class LedgerAccount : Entity
{
    private LedgerAccount() { }

    private LedgerAccount(Guid? ownerUserId, LedgerAccountType type)
    {
        OwnerUserId = ownerUserId;
        Type = type;
    }

    /// <summary>Id người dùng sở hữu; <c>null</c> với tài khoản hệ thống.</summary>
    public Guid? OwnerUserId { get; private set; }

    public LedgerAccountType Type { get; private set; }

    /// <summary>Số dư (VND), dương = bên có.</summary>
    public decimal Balance { get; private set; }

    public bool IsSystem => OwnerUserId is null;

    /// <summary>Tài khoản <paramref name="type"/> (loại người dùng) của <paramref name="ownerUserId"/>, số dư 0.</summary>
    public static LedgerAccount ForUser(Guid ownerUserId, LedgerAccountType type)
    {
        DomainGuard.NotEmpty(
            ownerUserId,
            "ledger.invalid_owner",
            DomainMessages.LedgerInvalidOwner
        );
        if (!type.IsUserAccount())
        {
            throw new DomainException(
                "ledger.invalid_account_type",
                DomainMessages.LedgerInvalidAccountType
            );
        }

        return new LedgerAccount(ownerUserId, type);
    }

    /// <summary>Tài khoản hệ thống (không chủ) loại <paramref name="type"/>, số dư 0.</summary>
    public static LedgerAccount ForSystem(LedgerAccountType type)
    {
        if (type.IsUserAccount() || !Enum.IsDefined(type))
        {
            throw new DomainException(
                "ledger.invalid_account_type",
                DomainMessages.LedgerInvalidAccountType
            );
        }

        return new LedgerAccount(null, type);
    }

    /// <summary>Cộng <paramref name="amount"/> (âm = trừ) không làm tài khoản người dùng âm.</summary>
    public bool CanApply(decimal amount) => IsSystem || Balance + amount >= 0;

    /// <summary>Cộng <paramref name="amount"/> vào số dư, trả về số dư sau; tài khoản người dùng âm ⇒ <c>wallet.insufficient_funds</c>.</summary>
    internal decimal Apply(decimal amount)
    {
        if (!CanApply(amount))
        {
            throw InsufficientFunds();
        }

        Balance += amount;
        return Balance;
    }

    internal static DomainException InsufficientFunds() =>
        new("wallet.insufficient_funds", DomainMessages.WalletInsufficientFunds);
}
