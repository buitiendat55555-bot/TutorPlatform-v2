using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Wallet;
using TutorPlatform.Application.Withdrawals;
using TutorPlatform.Application.Withdrawals.Abstractions;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Withdrawals;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.UnitTests.Application.Auth;
using TutorPlatform.UnitTests.Application.Bookings;
using TutorPlatform.UnitTests.Application.Notifications;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Payments;

/// <summary>
/// Handler ví/rút tiền với sổ cái giả (GD3 Task 5): journal đúng loại và chiều tiền, chạy trong giao dịch,
/// lỗi số dư/trạng thái/IDOR, che số tài khoản, validator.
/// </summary>
public class WalletWithdrawalHandlerTests
{
    private const string Account = "0123456789";

    private readonly Guid _userId = Guid.CreateVersion7();
    private readonly Guid _adminId = Guid.CreateVersion7();
    private readonly List<Withdrawal> _withdrawals = [];
    private readonly List<LedgerAccount> _accounts = [];
    private readonly List<PostedJournal> _posted = [];
    private readonly IAppDbContext _db = Substitute.For<IAppDbContext>();
    private readonly IUserDirectory _users = Substitute.For<IUserDirectory>();
    private readonly ILedgerService _ledger = Substitute.For<ILedgerService>();
    private readonly IWithdrawalRepository _repository = Substitute.For<IWithdrawalRepository>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly PassThroughUnitOfWork _unitOfWork = new();
    private readonly IQueryExecutor _executor = new EfQueryExecutor();
    private readonly FakeTimeProvider _time = new(Now);
    private Result<Guid>? _postResult;

    public WalletWithdrawalHandlerTests()
    {
        _currentUser.UserId.Returns(_userId);
        _db.Withdrawals.Returns(_ => _withdrawals.AsQueryable());
        _db.LedgerAccounts.Returns(_ => _accounts.AsQueryable());
        _db.When(d => d.Add(Arg.Any<Withdrawal>()))
            .Do(ci => _withdrawals.Add(ci.Arg<Withdrawal>()));
        _users.Users.Returns(_ =>
            new[]
            {
                new DirectoryUser
                {
                    Id = _userId,
                    FullName = "Gia sư A",
                    Email = "a@example.com",
                },
            }.AsQueryable()
        );
        _repository
            .GetForUpdateAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                _unitOfWork.Observe("repository.GetForUpdateAsync");
                return _withdrawals.Find(w => w.Id == ci.Arg<Guid>());
            });
        _ledger
            .PostAsync(
                Arg.Any<JournalType>(),
                Arg.Any<IReadOnlyCollection<LedgerLine>>(),
                Arg.Any<JournalReferences?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(ci =>
            {
                _posted.Add(
                    new PostedJournal(
                        ci.ArgAt<JournalType>(0),
                        [.. ci.ArgAt<IReadOnlyCollection<LedgerLine>>(1)],
                        ci.ArgAt<JournalReferences?>(2)
                    )
                );
                _unitOfWork.Observe("ledger.PostAsync");
                return _postResult ?? Result<Guid>.Success(Guid.CreateVersion7());
            });
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---------- Ví ----------

    [Fact]
    public async Task GetWallet_SumsOwnAccountsOnly_ZeroWhenMissing()
    {
        var handler = new GetWalletQueryHandler(_db, _executor, _currentUser);
        (await handler.Handle(new GetWalletQuery(), Ct)).Value.ShouldBe(new WalletDto(0, 0, 0));

        _accounts.Add(LedgerAccount.ForUser(Guid.CreateVersion7(), LedgerAccountType.Available));
        var escrow = LedgerAccount.ForUser(_userId, LedgerAccountType.Escrow);
        Journal.Create(
            JournalType.Deposit,
            [
                new LedgerPosting(
                    LedgerAccount.ForSystem(LedgerAccountType.GatewayClearing),
                    -500m
                ),
                new LedgerPosting(escrow, 500m),
            ],
            Now
        );
        _accounts.Add(escrow);
        var result = await handler.Handle(new GetWalletQuery(), Ct);

        result.Value.ShouldBe(new WalletDto(0, 500m, 0));
    }

    [Theory]
    [InlineData(JournalType.Deposit, 1, "Thanh toán lịch học qua cổng thanh toán")]
    [InlineData(JournalType.Release, 1, "Nhận tiền buổi học (đã trừ phí nền tảng)")]
    [InlineData(JournalType.Release, -1, "Giải ngân tiền buổi học cho gia sư")]
    [InlineData(JournalType.WithdrawalPaid, -1, "Rút tiền về tài khoản ngân hàng")]
    public void JournalDescriptions_AreVietnamese(JournalType type, int sign, string expected)
    {
        JournalDescriptions.For(type, sign * 1000m).ShouldBe(expected);
    }

    [Fact]
    public void JournalDescriptions_CoverEveryJournalType()
    {
        foreach (var type in Enum.GetValues<JournalType>())
        {
            JournalDescriptions.For(type, 1m).ShouldNotBe(type.ToString());
        }
    }

    // ---------- Tạo yêu cầu ----------

    [Fact]
    public async Task Create_PostsAvailableToHold_InTransaction_AndMasksAccount()
    {
        var result = await CreateHandler().Handle(Create(100_000m), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        result.Value.MaskedBankAccount.ShouldBe("******6789");
        result.Value.Status.ShouldBe(WithdrawalStatus.Requested);
        var journal = _posted.ShouldHaveSingleItem();
        journal.Type.ShouldBe(JournalType.WithdrawalRequest);
        journal.AmountOf(LedgerAccountKey.Available(_userId)).ShouldBe(-100_000m);
        journal.AmountOf(LedgerAccountKey.WithdrawalHold(_userId)).ShouldBe(100_000m);
        journal.References!.WithdrawalId.ShouldBe(result.Value.Id);
        _unitOfWork.ShouldHaveRunInTransaction("ledger.PostAsync");
    }

    [Fact]
    public async Task Create_InsufficientFunds_ReturnsLedgerError()
    {
        _postResult = WalletErrors.InsufficientFunds;

        var result = await CreateHandler().Handle(Create(100_000m), Ct);

        result.Error!.Code.ShouldBe("wallet.insufficient_funds");
    }

    [Fact]
    public async Task Create_WithPendingRequest_Returns409_WithoutPosting()
    {
        _withdrawals.Add(NewWithdrawal(50_000m));

        var result = await CreateHandler().Handle(Create(100_000m), Ct);

        result.Error!.Code.ShouldBe("withdrawal.already_pending");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        _posted.ShouldBeEmpty();
    }

    [Fact]
    public async Task Create_UniqueViolationFromParallelRequest_Returns409()
    {
        _ledger
            .PostAsync(
                Arg.Any<JournalType>(),
                Arg.Any<IReadOnlyCollection<LedgerLine>>(),
                Arg.Any<JournalReferences?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>()
            )
            .ThrowsAsync(
                new UniqueConstraintViolationException("ux_withdrawals_user_requested", "x", null)
            );

        var result = await CreateHandler().Handle(Create(100_000m), Ct);

        result.Error!.Code.ShouldBe("withdrawal.already_pending");
    }

    [Theory]
    [InlineData(49_999, Account, true)]
    [InlineData(50_000.5, Account, true)]
    [InlineData(50_000, "12345", true)]
    [InlineData(50_000, "123456789012345678901", true)]
    [InlineData(50_000, "12345678a", true)]
    [InlineData(50_000, "123456", false)]
    [InlineData(50_000, "12345678901234567890", false)]
    public void CreateValidator_AmountAndAccountRules(double amount, string account, bool invalid)
    {
        var validator = new CreateWithdrawalCommandValidator(WalletSettings.Default);

        var result = validator.Validate(
            new CreateWithdrawalCommand((decimal)amount, "Vietcombank", account, "NGUYEN VAN A")
        );

        result.IsValid.ShouldBe(!invalid);
    }

    // ---------- Chuyển trạng thái ----------

    [Fact]
    public async Task Cancel_OtherUsersRequest_Returns404_WithoutPosting()
    {
        var other = NewWithdrawal(50_000m, Guid.CreateVersion7());
        _withdrawals.Add(other);

        var result = await new CancelWithdrawalCommandHandler(
            Transitions(),
            _db,
            _executor,
            _currentUser,
            _time
        ).Handle(new CancelWithdrawalCommand(other.Id), Ct);

        result.Error!.Code.ShouldBe("withdrawal.not_found");
        other.Status.ShouldBe(WithdrawalStatus.Requested);
        _posted.ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancel_Own_ReturnsHoldToAvailable()
    {
        var mine = NewWithdrawal(70_000m);
        _withdrawals.Add(mine);

        var result = await new CancelWithdrawalCommandHandler(
            Transitions(),
            _db,
            _executor,
            _currentUser,
            _time
        ).Handle(new CancelWithdrawalCommand(mine.Id), Ct);

        result.Value.Status.ShouldBe(WithdrawalStatus.Cancelled);
        var journal = _posted.ShouldHaveSingleItem();
        journal.Type.ShouldBe(JournalType.WithdrawalReturned);
        journal.AmountOf(LedgerAccountKey.WithdrawalHold(_userId)).ShouldBe(-70_000m);
        journal.AmountOf(LedgerAccountKey.Available(_userId)).ShouldBe(70_000m);
        _unitOfWork.ShouldHaveRunInTransaction("repository.GetForUpdateAsync", "ledger.PostAsync");
    }

    [Fact]
    public async Task Approve_MovesHoldToPayoutClearing_RecordsAdminAndReference()
    {
        var request = NewWithdrawal(90_000m);
        _withdrawals.Add(request);
        _currentUser.UserId.Returns(_adminId);

        var result = await ApproveHandler()
            .Handle(new ApproveWithdrawalCommand(request.Id, "FT1"), Ct);

        result.Value.Status.ShouldBe(WithdrawalStatus.Paid);
        result.Value.ProcessedBy.ShouldBe(_adminId);
        result.Value.PayoutReference.ShouldBe("FT1");
        result.Value.UserName.ShouldBe("Gia sư A");
        result.Value.MaskedBankAccount.ShouldBe("******6789");
        var journal = _posted.ShouldHaveSingleItem();
        journal.Type.ShouldBe(JournalType.WithdrawalPaid);
        journal.AmountOf(LedgerAccountKey.WithdrawalHold(_userId)).ShouldBe(-90_000m);
        journal.AmountOf(LedgerAccountKey.PayoutClearing).ShouldBe(90_000m);
        var sent = _notifications.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_userId);
        sent.Type.ShouldBe(TutorPlatform.Domain.Notifications.NotificationType.WithdrawalPaid);
        sent.Args.Amount.ShouldBe(90_000m);
        sent.Args.WithdrawalId.ShouldBe(request.Id);
    }

    [Fact]
    public async Task Approve_AlreadyProcessed_Returns409_WithoutPosting()
    {
        var request = NewWithdrawal(90_000m);
        request.Cancel(Now);
        _withdrawals.Add(request);

        var result = await ApproveHandler()
            .Handle(new ApproveWithdrawalCommand(request.Id, null), Ct);

        result.Error!.Code.ShouldBe("withdrawal.invalid_status");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        _posted.ShouldBeEmpty();
        _notifications.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task Approve_WhenSimulatedFundsOnly_Returns409SimulatedFunds_WithoutPosting()
    {
        var request = NewWithdrawal(90_000m);
        _withdrawals.Add(request);
        _currentUser.UserId.Returns(_adminId);

        var result = await ApproveHandler(new WalletSettings(payoutsBlocked: true))
            .Handle(new ApproveWithdrawalCommand(request.Id, null), Ct);

        result.Error!.Code.ShouldBe("withdrawal.simulated_funds");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        request.Status.ShouldBe(WithdrawalStatus.Requested);
        _posted.ShouldBeEmpty();
    }

    [Fact]
    public async Task Reject_ReturnsHoldToAvailable()
    {
        var request = NewWithdrawal(60_000m);
        _withdrawals.Add(request);
        _currentUser.UserId.Returns(_adminId);

        var result = await new RejectWithdrawalCommandHandler(
            Transitions(),
            _db,
            _users,
            _executor,
            _currentUser,
            _time,
            _notifications
        ).Handle(new RejectWithdrawalCommand(request.Id, "Sai tên"), Ct);

        result.Value.Status.ShouldBe(WithdrawalStatus.Rejected);
        var sent = _notifications.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_userId);
        sent.Type.ShouldBe(TutorPlatform.Domain.Notifications.NotificationType.WithdrawalRejected);
        sent.Args.Reason.ShouldBe("Sai tên");
        _posted.ShouldHaveSingleItem().Type.ShouldBe(JournalType.WithdrawalReturned);
        new RejectWithdrawalCommandValidator()
            .Validate(new RejectWithdrawalCommand(request.Id, " "))
            .IsValid.ShouldBeFalse();
    }

    // ---------- Hỗ trợ ----------

    private CreateWithdrawalCommandHandler CreateHandler() =>
        new(_db, _executor, _ledger, _unitOfWork, _currentUser, _time, WalletSettings.Default);

    private ApproveWithdrawalCommandHandler ApproveHandler(WalletSettings? settings = null) =>
        new(
            Transitions(),
            _db,
            _users,
            _executor,
            _currentUser,
            _time,
            settings ?? WalletSettings.Default,
            _notifications
        );

    private readonly RecordingNotificationService _notifications = new();

    private WithdrawalTransitions Transitions() => new(_repository, _ledger, _unitOfWork);

    private static CreateWithdrawalCommand Create(decimal amount) =>
        new(amount, "Vietcombank", Account, "NGUYEN VAN A");

    private Withdrawal NewWithdrawal(decimal amount, Guid? owner = null) =>
        Withdrawal.Create(
            owner ?? _userId,
            amount,
            "Vietcombank",
            Account,
            "NGUYEN VAN A",
            Withdrawal.DefaultMinAmount,
            Now
        );
}
