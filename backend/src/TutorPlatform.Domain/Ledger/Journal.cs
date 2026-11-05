using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Ledger;

/// <summary>Một dòng ghi sổ chưa áp dụng: cộng <paramref name="Amount"/> (âm = trừ) vào <paramref name="Account"/>.</summary>
public sealed record LedgerPosting(LedgerAccount Account, decimal Amount);

/// <summary>Tham chiếu nghiệp vụ của journal (tuỳ chọn).</summary>
public sealed record JournalReferences(
    Guid? BookingId = null,
    Guid? PaymentId = null,
    Guid? WithdrawalId = null
)
{
    public static JournalReferences None { get; } = new();
}

/// <summary>
/// Nhóm bút toán ghi sổ kép (P2) bất biến: ít nhất 2 bút toán, mỗi tài khoản một lần, số tiền VND nguyên khác 0, tổng
/// bằng 0. <see cref="Create"/> kiểm mọi bất biến (kể cả số dư không âm) <b>trước</b> khi đổi số dư nên lỗi không để lại
/// tài khoản sửa dở.
/// </summary>
public sealed class Journal : Entity
{
    public const int DescriptionMaxLength = 500;

    private readonly List<LedgerEntry> _entries = [];

    private Journal() { }

    private Journal(
        JournalType type,
        JournalReferences references,
        string? description,
        DateTimeOffset now
    )
    {
        Type = type;
        BookingId = references.BookingId;
        PaymentId = references.PaymentId;
        WithdrawalId = references.WithdrawalId;
        Description = description;
        CreatedAt = now.ToUniversalTime();
    }

    public JournalType Type { get; private set; }

    public Guid? BookingId { get; private set; }

    public Guid? PaymentId { get; private set; }

    public Guid? WithdrawalId { get; private set; }

    public string? Description { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<LedgerEntry> Entries => _entries.AsReadOnly();

    /// <summary>
    /// Ghi sổ: kiểm bất biến rồi áp dụng từng dòng vào tài khoản (cập nhật <see cref="LedgerAccount.Balance"/>) và tạo
    /// bút toán kèm số dư sau. Tài khoản người dùng sẽ âm ⇒ <c>wallet.insufficient_funds</c> (không đổi gì).
    /// </summary>
    public static Journal Create(
        JournalType type,
        IReadOnlyCollection<LedgerPosting> postings,
        DateTimeOffset now,
        JournalReferences? references = null,
        string? description = null
    )
    {
        ArgumentNullException.ThrowIfNull(postings);
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("ledger.invalid_type", DomainMessages.LedgerInvalidType);
        }

        if (postings.Count < 2)
        {
            throw new DomainException("ledger.too_few_entries", DomainMessages.LedgerTooFewEntries);
        }

        var accounts = new HashSet<Guid>();
        foreach (var posting in postings)
        {
            ArgumentNullException.ThrowIfNull(posting.Account);
            if (posting.Amount == 0 || decimal.Truncate(posting.Amount) != posting.Amount)
            {
                throw new DomainException(
                    "ledger.invalid_amount",
                    DomainMessages.LedgerInvalidAmount
                );
            }

            if (!accounts.Add(posting.Account.Id))
            {
                throw new DomainException(
                    "ledger.duplicate_account",
                    DomainMessages.LedgerDuplicateAccount
                );
            }
        }

        if (postings.Sum(p => p.Amount) != 0)
        {
            throw new DomainException("ledger.unbalanced", DomainMessages.LedgerUnbalanced);
        }

        if (postings.Any(p => !p.Account.CanApply(p.Amount)))
        {
            throw LedgerAccount.InsufficientFunds();
        }

        var journal = new Journal(
            type,
            references ?? JournalReferences.None,
            DomainGuard.OptionalText(
                description,
                DescriptionMaxLength,
                "ledger.invalid_description",
                MessageFormat.Format(DomainMessages.LedgerInvalidDescription, DescriptionMaxLength)
            ),
            now
        );
        foreach (var posting in postings)
        {
            var balanceAfter = posting.Account.Apply(posting.Amount);
            journal._entries.Add(
                new LedgerEntry(journal.Id, posting.Account.Id, posting.Amount, balanceAfter)
            );
        }

        return journal;
    }
}
