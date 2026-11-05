using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Payments.Abstractions;
using TutorPlatform.Application.Payments.Callbacks;
using TutorPlatform.Application.Payments.PayWithWallet;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Payments;
using TutorPlatform.UnitTests.Application.Auth;
using TutorPlatform.UnitTests.Application.Notifications;
using TutorPlatform.UnitTests.Domain;

namespace TutorPlatform.UnitTests.Application.Payments;

/// <summary>
/// Thứ tự khoá (P12): thanh toán lưu UPDATE booking (kiểm <c>xmin</c>, khoá dòng booking) TRƯỚC khi sổ cái khoá tài
/// khoản — mọi giao dịch tiền khoá booking → tài khoản, không tạo vòng chờ.
/// </summary>
public class PaymentLockOrderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly List<string> _calls = [];
    private readonly IAppDbContext _db = Substitute.For<IAppDbContext>();
    private readonly ILedgerService _ledger = Substitute.For<ILedgerService>();
    private readonly IBookingRepository _bookings = Substitute.For<IBookingRepository>();
    private readonly FakeTimeProvider _time = new(DomainTestData.Now);

    public PaymentLockOrderTests()
    {
        _db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                _calls.Add("save");
                return 1;
            });
        _ledger
            .PostAsync(
                Arg.Any<JournalType>(),
                Arg.Any<IReadOnlyCollection<LedgerLine>>(),
                Arg.Any<JournalReferences?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ =>
            {
                _calls.Add("ledger");
                return Result<Guid>.Failure(WalletErrors.InsufficientFunds);
            });
    }

    [Fact]
    public async Task PayWithWallet_SavesBookingBeforeLockingAccounts()
    {
        var booking = DomainTestData.NewBooking();
        _bookings.GetByIdAsync(booking.Id, Arg.Any<CancellationToken>()).Returns(booking);
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns(booking.StudentId);

        await new PayWithWalletCommandHandler(
            _bookings,
            _ledger,
            _db,
            Substitute.For<IUserDirectory>(),
            Substitute.For<IQueryExecutor>(),
            new PassThroughUnitOfWork(),
            currentUser,
            _time,
            BookingSettings.CreateDefault(),
            PayoutSettings.Default,
            new RecordingNotificationService().Notifier()
        ).Handle(new PayWithWalletCommand(booking.Id), Ct);

        _calls.ShouldBe(["save", "ledger"]);
    }

    [Fact]
    public async Task IpnSuccess_SavesPaymentAndBookingBeforeLockingAccounts()
    {
        var booking = DomainTestData.NewBooking();
        var payment = Payment.Create(
            booking.Id,
            booking.StudentId,
            PaymentProvider.VnPay,
            booking.TotalAmount,
            DomainTestData.Now,
            TimeSpan.FromMinutes(15)
        );
        _bookings.GetByIdAsync(booking.Id, Arg.Any<CancellationToken>()).Returns(booking);
        var payments = Substitute.For<IPaymentRepository>();
        payments
            .GetByTxnRefForUpdateAsync(payment.TxnRef, Arg.Any<CancellationToken>())
            .Returns(payment);
        var gateway = Substitute.For<IPaymentGateway>();
        gateway.Provider.Returns(PaymentProvider.VnPay);
        gateway
            .VerifyCallback(Arg.Any<IReadOnlyDictionary<string, string>>())
            .Returns(
                PaymentCallbackVerification.Valid(
                    new PaymentCallback(
                        payment.TxnRef,
                        payment.Amount,
                        "00",
                        "00",
                        "1",
                        new Dictionary<string, string>()
                    )
                )
            );

        await new HandlePaymentIpnCommandHandler(
            gateway,
            payments,
            _bookings,
            _ledger,
            _db,
            new PassThroughUnitOfWork(),
            _time,
            PayoutSettings.Default,
            new RecordingNotificationService().Notifier(),
            NullLogger<HandlePaymentIpnCommandHandler>.Instance
        ).Handle(new HandlePaymentIpnCommand(new Dictionary<string, string>()), Ct);

        _calls.ShouldBe(["save", "ledger"]);
        booking.Status.ShouldBe(BookingStatus.Pending);
    }
}
