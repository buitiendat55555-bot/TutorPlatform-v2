using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Withdrawals;

/// <summary>Trạng thái yêu cầu rút: <see cref="Requested"/> → <see cref="Paid"/> / <see cref="Rejected"/> / <see cref="Cancelled"/>.</summary>
public enum WithdrawalStatus
{
    Requested = 0,

    /// <summary>Admin đã chuyển khoản thủ công và duyệt.</summary>
    Paid = 1,
    Rejected = 2,

    /// <summary>Chủ yêu cầu tự huỷ khi còn <see cref="Requested"/>.</summary>
    Cancelled = 3,
}

/// <summary>
/// Yêu cầu rút tiền từ số dư Available (P11). Tiền bị giữ ở tài khoản WithdrawalHold tới khi admin duyệt/từ chối hoặc
/// chủ huỷ. Số tài khoản ngân hàng trả ra ngoài qua <see cref="MaskedBankAccount"/>.
/// </summary>
public sealed class Withdrawal : AuditableEntity
{
    public const decimal DefaultMinAmount = 50_000m;
    public const int BankNameMaxLength = 100;
    public const int BankAccountMaxLength = 30;
    public const int AccountHolderMaxLength = 100;
    public const int ReasonMaxLength = 1000;
    public const int PayoutReferenceMaxLength = 100;

    private Withdrawal() { }

    private Withdrawal(
        Guid userId,
        decimal amount,
        string bankName,
        string bankAccount,
        string accountHolder
    )
    {
        UserId = userId;
        Amount = amount;
        BankName = bankName;
        BankAccount = bankAccount;
        AccountHolder = accountHolder;
        Status = WithdrawalStatus.Requested;
    }

    public Guid UserId { get; private set; }

    public decimal Amount { get; private set; }

    public string BankName { get; private set; } = string.Empty;

    /// <summary>Số tài khoản đầy đủ — chỉ admin xem; người dùng xem <see cref="MaskedBankAccount"/>.</summary>
    public string BankAccount { get; private set; } = string.Empty;

    public string AccountHolder { get; private set; } = string.Empty;

    public WithdrawalStatus Status { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    /// <summary>Admin xử lý (<c>users.id</c>).</summary>
    public Guid? ProcessedBy { get; private set; }

    public string? RejectionReason { get; private set; }

    /// <summary>Mã giao dịch chuyển khoản admin ghi khi duyệt (tuỳ chọn, để đối soát với sao kê ngân hàng).</summary>
    public string? PayoutReference { get; private set; }

    /// <summary>Số tài khoản che bớt, chỉ giữ 4 số cuối (vd. <c>******6789</c>).</summary>
    public string MaskedBankAccount => Mask(BankAccount);

    /// <summary>Che số tài khoản <paramref name="bankAccount"/>, chỉ giữ 4 ký tự cuối (≤ 4 ký tự ⇒ che hết).</summary>
    public static string Mask(string bankAccount)
    {
        ArgumentNullException.ThrowIfNull(bankAccount);
        return bankAccount.Length <= 4
            ? new string('*', bankAccount.Length)
            : new string('*', bankAccount.Length - 4) + bankAccount[^4..];
    }

    /// <summary>
    /// Tạo yêu cầu: số tiền VND nguyên ≥ <paramref name="minAmount"/>; ngân hàng, số tài khoản (chữ số, 6–30 ký tự), chủ
    /// tài khoản bắt buộc. Kiểm đủ số dư nằm ở sổ cái (<c>wallet.insufficient_funds</c>).
    /// </summary>
    public static Withdrawal Create(
        Guid userId,
        decimal amount,
        string? bankName,
        string? bankAccount,
        string? accountHolder,
        decimal minAmount,
        DateTimeOffset now
    )
    {
        DomainGuard.NotEmpty(
            userId,
            "withdrawal.invalid_user",
            DomainMessages.WithdrawalInvalidUser
        );
        if (amount < minAmount || decimal.Truncate(amount) != amount)
        {
            throw new DomainException(
                "withdrawal.invalid_amount",
                MessageFormat.Format(
                    DomainMessages.WithdrawalInvalidAmount,
                    MessageFormat.Vnd(minAmount)
                )
            );
        }

        var name = DomainGuard.RequiredText(
            bankName,
            BankNameMaxLength,
            "withdrawal.invalid_bank",
            DomainMessages.WithdrawalInvalidBank
        );
        var account = DomainGuard.RequiredText(
            bankAccount,
            BankAccountMaxLength,
            "withdrawal.invalid_bank_account",
            DomainMessages.WithdrawalInvalidBankAccount
        );
        if (account.Length < 6 || !account.All(char.IsAsciiDigit))
        {
            throw new DomainException(
                "withdrawal.invalid_bank_account",
                DomainMessages.WithdrawalInvalidBankAccount
            );
        }

        var holder = DomainGuard.RequiredText(
            accountHolder,
            AccountHolderMaxLength,
            "withdrawal.invalid_account_holder",
            DomainMessages.WithdrawalInvalidAccountHolder
        );

        var withdrawal = new Withdrawal(userId, amount, name, account, holder);
        withdrawal.CreatedAt = now.ToUniversalTime();
        return withdrawal;
    }

    /// <summary>
    /// Admin xác nhận đã chuyển khoản, tuỳ chọn kèm mã giao dịch chuyển khoản <paramref name="reference"/> (≤ 100 ký
    /// tự).
    /// </summary>
    public void MarkPaid(Guid adminId, DateTimeOffset now, string? reference = null)
    {
        EnsureRequested();
        PayoutReference = DomainGuard.OptionalText(
            reference,
            PayoutReferenceMaxLength,
            "withdrawal.invalid_reference",
            MessageFormat.Format(
                DomainMessages.WithdrawalInvalidReference,
                PayoutReferenceMaxLength
            )
        );
        ProcessedBy = adminId;
        ProcessedAt = now.ToUniversalTime();
        Status = WithdrawalStatus.Paid;
    }

    /// <summary>Admin từ chối (bắt buộc lý do); tiền trả lại Available.</summary>
    public void Reject(Guid adminId, string? reason, DateTimeOffset now)
    {
        EnsureRequested();
        RejectionReason = DomainGuard.RequiredText(
            reason,
            ReasonMaxLength,
            "withdrawal.reason_required",
            MessageFormat.Format(DomainMessages.WithdrawalReasonRequired, ReasonMaxLength)
        );
        ProcessedBy = adminId;
        ProcessedAt = now.ToUniversalTime();
        Status = WithdrawalStatus.Rejected;
    }

    /// <summary>Chủ yêu cầu huỷ khi còn chờ duyệt; tiền trả lại Available.</summary>
    public void Cancel(DateTimeOffset now)
    {
        EnsureRequested();
        ProcessedAt = now.ToUniversalTime();
        Status = WithdrawalStatus.Cancelled;
    }

    private void EnsureRequested()
    {
        if (Status != WithdrawalStatus.Requested)
        {
            throw new DomainException(
                "withdrawal.invalid_status",
                DomainMessages.WithdrawalInvalidStatus
            );
        }
    }
}
