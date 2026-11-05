using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Ledger;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

/// <summary>Bất biến sổ cái ghi sổ kép (P2).</summary>
public class LedgerTests
{
    private readonly LedgerAccount _gateway = LedgerAccount.ForSystem(
        LedgerAccountType.GatewayClearing
    );
    private readonly LedgerAccount _escrow = LedgerAccount.ForUser(
        Guid.CreateVersion7(),
        LedgerAccountType.Escrow
    );
    private readonly LedgerAccount _available = LedgerAccount.ForUser(
        Guid.CreateVersion7(),
        LedgerAccountType.Available
    );

    [Fact]
    public void Create_Balanced_AppliesBalances_AndRecordsBalanceAfter()
    {
        var bookingId = Guid.CreateVersion7();

        var journal = Journal.Create(
            JournalType.Deposit,
            [new(_gateway, -300_000m), new(_escrow, 300_000m)],
            Now,
            new JournalReferences(BookingId: bookingId),
            "Thanh toán lịch"
        );

        journal.Type.ShouldBe(JournalType.Deposit);
        journal.BookingId.ShouldBe(bookingId);
        journal.CreatedAt.ShouldBe(Now);
        journal.Description.ShouldBe("Thanh toán lịch");
        journal.Entries.Count.ShouldBe(2);
        journal.Entries.Sum(e => e.Amount).ShouldBe(0m);
        journal.Entries.ShouldAllBe(e => e.JournalId == journal.Id);
        _gateway.Balance.ShouldBe(-300_000m);
        _escrow.Balance.ShouldBe(300_000m);
        journal.Entries.Single(e => e.AccountId == _escrow.Id).BalanceAfter.ShouldBe(300_000m);
        journal.Entries.Single(e => e.AccountId == _gateway.Id).BalanceAfter.ShouldBe(-300_000m);
    }

    [Fact]
    public void Create_Unbalanced_Throws_AndChangesNothing()
    {
        ShouldFail(
            () =>
                Journal.Create(JournalType.Deposit, [new(_gateway, -100m), new(_escrow, 99m)], Now),
            "ledger.unbalanced"
        );
        _gateway.Balance.ShouldBe(0m);
        _escrow.Balance.ShouldBe(0m);
    }

    [Fact]
    public void Create_FewerThanTwoEntries_Throws()
    {
        ShouldFail(() => Journal.Create(JournalType.Deposit, [], Now), "ledger.too_few_entries");
        ShouldFail(
            () => Journal.Create(JournalType.Deposit, [new(_gateway, 0m)], Now),
            "ledger.too_few_entries"
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.5)]
    public void Create_ZeroOrFractionalAmount_Throws(double amount)
    {
        var value = (decimal)amount;
        ShouldFail(
            () =>
                Journal.Create(
                    JournalType.Deposit,
                    [new(_gateway, -value), new(_escrow, value), new(_available, 0m)],
                    Now
                ),
            "ledger.invalid_amount"
        );
    }

    [Fact]
    public void Create_SameAccountTwice_Throws()
    {
        ShouldFail(
            () =>
                Journal.Create(
                    JournalType.Deposit,
                    [new(_gateway, -100m), new(_escrow, 50m), new(_escrow, 50m)],
                    Now
                ),
            "ledger.duplicate_account"
        );
    }

    [Fact]
    public void Create_UserAccountWouldGoNegative_InsufficientFunds_AndChangesNothing()
    {
        Journal.Create(JournalType.Deposit, [new(_gateway, -100m), new(_escrow, 100m)], Now);

        ShouldFail(
            () =>
                Journal.Create(
                    JournalType.Refund,
                    [new(_escrow, -101m), new(_available, 101m)],
                    Now
                ),
            "wallet.insufficient_funds"
        );
        _escrow.Balance.ShouldBe(100m);
        _available.Balance.ShouldBe(0m);

        Journal.Create(JournalType.Refund, [new(_escrow, -100m), new(_available, 100m)], Now);
        _escrow.Balance.ShouldBe(0m);
        _available.Balance.ShouldBe(100m);
    }

    [Fact]
    public void SystemAccount_MayGoNegative_UserAccount_Cannot()
    {
        _gateway.CanApply(-1_000_000m).ShouldBeTrue();
        _available.CanApply(-1m).ShouldBeFalse();
        _available.CanApply(0m).ShouldBeTrue();
        _gateway.IsSystem.ShouldBeTrue();
        _available.IsSystem.ShouldBeFalse();
    }

    [Fact]
    public void Accounts_TypeMustMatchOwnership()
    {
        ShouldFail(
            () => LedgerAccount.ForUser(Guid.CreateVersion7(), LedgerAccountType.PlatformRevenue),
            "ledger.invalid_account_type"
        );
        ShouldFail(
            () => LedgerAccount.ForSystem(LedgerAccountType.Available),
            "ledger.invalid_account_type"
        );
        ShouldFail(
            () => LedgerAccount.ForUser(Guid.Empty, LedgerAccountType.Available),
            "ledger.invalid_owner"
        );
        LedgerAccountType.WithdrawalHold.IsUserAccount().ShouldBeTrue();
        LedgerAccountType.PayoutClearing.IsUserAccount().ShouldBeFalse();
    }

    [Fact]
    public void Release_ThreeWaySplit_IsBalanced()
    {
        var tutor = LedgerAccount.ForUser(Guid.CreateVersion7(), LedgerAccountType.Available);
        var revenue = LedgerAccount.ForSystem(LedgerAccountType.PlatformRevenue);
        Journal.Create(
            JournalType.Deposit,
            [new(_gateway, -300_000m), new(_escrow, 300_000m)],
            Now
        );

        Journal.Create(
            JournalType.Release,
            [new(_escrow, -300_000m), new(tutor, 270_000m), new(revenue, 30_000m)],
            Now
        );

        (_gateway.Balance + _escrow.Balance + tutor.Balance + revenue.Balance).ShouldBe(0m);
        tutor.Balance.ShouldBe(270_000m);
    }

    private static void ShouldFail(Action action, string code) =>
        Should.Throw<DomainException>(action).Code.ShouldBe(code);
}
