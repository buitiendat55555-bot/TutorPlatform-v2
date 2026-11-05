using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Withdrawals;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

public class PaymentWithdrawalTests
{
    private static readonly Guid BookingId = Guid.CreateVersion7();
    private static readonly Guid UserId = Guid.CreateVersion7();

    // ---------- Payment ----------

    [Fact]
    public void Payment_Create_IsPending_WithUniqueAlphanumericTxnRef()
    {
        var payment = NewPayment();
        var other = NewPayment();

        payment.Status.ShouldBe(PaymentStatus.Pending);
        payment.Amount.ShouldBe(300_000m);
        payment.ExpiresAt.ShouldBe(Now.AddMinutes(15));
        payment.CreatedAt.ShouldBe(Now);
        payment.TxnRef.Length.ShouldBe(32);
        payment.TxnRef.ShouldAllBe(c => char.IsAsciiLetterOrDigit(c));
        payment.TxnRef.ShouldNotBe(other.TxnRef);
        payment.IsExpiredAt(Now.AddMinutes(15).AddSeconds(-1)).ShouldBeFalse();
        payment.IsExpiredAt(Now.AddMinutes(15)).ShouldBeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100.5)]
    public void Payment_InvalidAmount_Throws(double amount)
    {
        ShouldFail(
            () =>
                Payment.Create(
                    BookingId,
                    UserId,
                    PaymentProvider.VnPay,
                    (decimal)amount,
                    Now,
                    TimeSpan.FromMinutes(15)
                ),
            "payment.invalid_amount"
        );
    }

    [Fact]
    public void Payment_Succeeded_IsFinal_AndLateIpnStillAccepted()
    {
        var payment = NewPayment();

        payment.MarkSucceeded("14000001", "00", Now.AddHours(1));

        payment.Status.ShouldBe(PaymentStatus.Succeeded);
        payment.ProviderTxnNo.ShouldBe("14000001");
        payment.ResponseCode.ShouldBe("00");
        payment.ProcessedAt.ShouldBe(Now.AddHours(1));
        payment.IsExpiredAt(Now.AddHours(2)).ShouldBeFalse();
        ShouldFail(() => payment.MarkSucceeded("x", "00", Now), "payment.already_processed");
        ShouldFail(() => payment.MarkFailed("x", "24", Now), "payment.already_processed");
    }

    [Fact]
    public void Payment_Failed_IsFinal()
    {
        var payment = NewPayment();

        payment.MarkFailed(null, "24", Now);

        payment.Status.ShouldBe(PaymentStatus.Failed);
        ShouldFail(() => payment.MarkSucceeded("x", "00", Now), "payment.already_processed");
    }

    // ---------- Withdrawal ----------

    [Fact]
    public void Withdrawal_Create_IsRequested_AndMasksAccount()
    {
        var withdrawal = NewWithdrawal();

        withdrawal.Status.ShouldBe(WithdrawalStatus.Requested);
        withdrawal.Amount.ShouldBe(50_000m);
        withdrawal.BankName.ShouldBe("Vietcombank");
        withdrawal.AccountHolder.ShouldBe("NGUYEN VAN A");
        withdrawal.BankAccount.ShouldBe("0123456789");
        withdrawal.MaskedBankAccount.ShouldBe("******6789");
    }

    [Theory]
    [InlineData(49_999)]
    [InlineData(50_000.5)]
    public void Withdrawal_BelowMinimumOrFractional_Throws(double amount)
    {
        ShouldFail(() => NewWithdrawal((decimal)amount), "withdrawal.invalid_amount");
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("12345a789")]
    [InlineData("")]
    public void Withdrawal_InvalidBankAccount_Throws(string account)
    {
        ShouldFail(() => NewWithdrawal(account: account), "withdrawal.invalid_bank_account");
    }

    [Fact]
    public void Withdrawal_MarkPaid_ThenFinal()
    {
        var withdrawal = NewWithdrawal();
        var adminId = Guid.CreateVersion7();

        withdrawal.MarkPaid(adminId, Now);

        withdrawal.Status.ShouldBe(WithdrawalStatus.Paid);
        withdrawal.ProcessedBy.ShouldBe(adminId);
        ShouldFail(() => withdrawal.Cancel(Now), "withdrawal.invalid_status");
    }

    [Fact]
    public void Withdrawal_MarkPaid_StoresTrimmedReference_AndRejectsTooLong()
    {
        var withdrawal = NewWithdrawal();
        ShouldFail(
            () => withdrawal.MarkPaid(Guid.CreateVersion7(), Now, new string('x', 101)),
            "withdrawal.invalid_reference"
        );
        withdrawal.Status.ShouldBe(WithdrawalStatus.Requested);

        withdrawal.MarkPaid(Guid.CreateVersion7(), Now, "  FT2611050001 ");

        withdrawal.PayoutReference.ShouldBe("FT2611050001");
    }

    [Theory]
    [InlineData("0123456789", "******6789")]
    [InlineData("1234", "****")]
    [InlineData("123456", "**3456")]
    public void Withdrawal_Mask_KeepsLast4Digits(string account, string expected)
    {
        Withdrawal.Mask(account).ShouldBe(expected);
    }

    [Fact]
    public void Withdrawal_Reject_RequiresReason()
    {
        var withdrawal = NewWithdrawal();

        ShouldFail(
            () => withdrawal.Reject(Guid.CreateVersion7(), " ", Now),
            "withdrawal.reason_required"
        );
        withdrawal.Reject(Guid.CreateVersion7(), "Sai tên chủ tài khoản", Now);

        withdrawal.Status.ShouldBe(WithdrawalStatus.Rejected);
        withdrawal.RejectionReason.ShouldBe("Sai tên chủ tài khoản");
    }

    [Fact]
    public void Withdrawal_Cancel_WhenRequested()
    {
        var withdrawal = NewWithdrawal();

        withdrawal.Cancel(Now);

        withdrawal.Status.ShouldBe(WithdrawalStatus.Cancelled);
        ShouldFail(
            () => withdrawal.MarkPaid(Guid.CreateVersion7(), Now),
            "withdrawal.invalid_status"
        );
    }

    private static Payment NewPayment() =>
        Payment.Create(
            BookingId,
            UserId,
            PaymentProvider.Simulated,
            300_000m,
            Now,
            TimeSpan.FromMinutes(15)
        );

    private static Withdrawal NewWithdrawal(
        decimal amount = 50_000m,
        string account = "0123456789"
    ) =>
        Withdrawal.Create(
            UserId,
            amount,
            " Vietcombank ",
            account,
            "NGUYEN VAN A",
            Withdrawal.DefaultMinAmount,
            Now
        );

    private static void ShouldFail(Action action, string code) =>
        Should.Throw<DomainException>(action).Code.ShouldBe(code);

    private static void ShouldFail(Func<object> action, string code) =>
        Should.Throw<DomainException>(() => action()).Code.ShouldBe(code);
}
