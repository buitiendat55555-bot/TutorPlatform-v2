using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Payments.Abstractions;
using TutorPlatform.Application.Payments.Callbacks;
using TutorPlatform.Application.Payouts;
using TutorPlatform.UnitTests.Application.Auth;
using TutorPlatform.UnitTests.Application.Notifications;

namespace TutorPlatform.UnitTests.Application.Payments;

/// <summary>Nhánh không cần CSDL của IPN/return: sai chữ ký, thiếu tham số, lỗi bất ngờ (luôn trả mã VNPay).</summary>
public class PaymentCallbackHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Dictionary<string, string> AnyParameters = new()
    {
        ["vnp_TxnRef"] = "x",
    };

    private readonly IPaymentGateway _gateway = Substitute.For<IPaymentGateway>();
    private readonly Mediator.ISender _sender = Substitute.For<Mediator.ISender>();
    private readonly IPaymentRepository _payments = Substitute.For<IPaymentRepository>();

    private HandlePaymentIpnCommandHandler Ipn(IUnitOfWork? unitOfWork = null) =>
        new(
            _gateway,
            _payments,
            Substitute.For<IBookingRepository>(),
            Substitute.For<ILedgerService>(),
            Substitute.For<IAppDbContext>(),
            unitOfWork ?? new PassThroughUnitOfWork(),
            new FakeTimeProvider(),
            PayoutSettings.Default,
            new RecordingNotificationService().Notifier(),
            NullLogger<HandlePaymentIpnCommandHandler>.Instance
        );

    private static PaymentCallback Callback(string responseCode = "00") =>
        new(
            "0123456789abcdef0123456789abcdef",
            300_000m,
            responseCode,
            "00",
            "1",
            new Dictionary<string, string>()
        );

    [Fact]
    public async Task Ipn_InvalidSignature_Returns97_WithoutLoadingPayment()
    {
        _gateway
            .VerifyCallback(AnyParameters)
            .Returns(PaymentCallbackVerification.InvalidSignature);

        var response = await Ipn().Handle(new HandlePaymentIpnCommand(AnyParameters), Ct);

        response.ShouldBe(IpnResponse.InvalidSignature);
        await _payments.DidNotReceiveWithAnyArgs().GetByTxnRefForUpdateAsync(default!, Ct);
    }

    [Fact]
    public async Task Ipn_SignedButNotACallback_Returns97_WithoutLoadingPayment()
    {
        _gateway.VerifyCallback(AnyParameters).Returns(PaymentCallbackVerification.NotACallback);

        var response = await Ipn().Handle(new HandlePaymentIpnCommand(AnyParameters), Ct);

        response.ShouldBe(IpnResponse.InvalidSignature);
        await _payments.DidNotReceiveWithAnyArgs().GetByTxnRefForUpdateAsync(default!, Ct);
    }

    [Fact]
    public async Task Return_NotACallback_IsInvalid()
    {
        _gateway.VerifyCallback(AnyParameters).Returns(PaymentCallbackVerification.NotACallback);

        var result = await new VerifyPaymentReturnQueryHandler(_gateway, _sender).Handle(
            new VerifyPaymentReturnQuery(AnyParameters),
            Ct
        );

        result.ShouldBe(new PaymentReturnResult(null, PaymentReturnStatus.Invalid));
    }

    [Fact]
    public async Task Ipn_Malformed_Returns99()
    {
        _gateway.VerifyCallback(AnyParameters).Returns(PaymentCallbackVerification.Malformed);

        (await Ipn().Handle(new HandlePaymentIpnCommand(AnyParameters), Ct)).RspCode.ShouldBe("99");
    }

    [Fact]
    public async Task Ipn_UnexpectedDatabaseError_Returns99_NeverThrows()
    {
        _gateway
            .VerifyCallback(AnyParameters)
            .Returns(PaymentCallbackVerification.Valid(Callback()));
        _payments
            .GetByTxnRefForUpdateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("mất kết nối"));

        (await Ipn().Handle(new HandlePaymentIpnCommand(AnyParameters), Ct)).ShouldBe(
            IpnResponse.UnknownError
        );
    }

    [Fact]
    public async Task Ipn_UnknownTxnRef_Returns01()
    {
        _gateway
            .VerifyCallback(AnyParameters)
            .Returns(PaymentCallbackVerification.Valid(Callback()));

        (await Ipn().Handle(new HandlePaymentIpnCommand(AnyParameters), Ct)).ShouldBe(
            IpnResponse.OrderNotFound
        );
    }

    [Theory]
    [InlineData("00", PaymentReturnStatus.Success)]
    [InlineData("24", PaymentReturnStatus.Failed)]
    public async Task Return_ValidSignature_MapsStatus(string code, PaymentReturnStatus expected)
    {
        _gateway
            .VerifyCallback(AnyParameters)
            .Returns(PaymentCallbackVerification.Valid(Callback(code)));

        var result = await new VerifyPaymentReturnQueryHandler(_gateway, _sender).Handle(
            new VerifyPaymentReturnQuery(AnyParameters),
            Ct
        );

        result.ShouldBe(new PaymentReturnResult("0123456789abcdef0123456789abcdef", expected));
        // Chỉ khi cổng báo thành công mới chốt giao dịch qua luồng IPN.
        await _sender
            .Received(code == "00" ? 1 : 0)
            .Send(Arg.Any<HandlePaymentIpnCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Return_InvalidSignature_NoTxnRef()
    {
        _gateway
            .VerifyCallback(AnyParameters)
            .Returns(PaymentCallbackVerification.InvalidSignature);

        var result = await new VerifyPaymentReturnQueryHandler(_gateway, _sender).Handle(
            new VerifyPaymentReturnQuery(AnyParameters),
            Ct
        );

        result.ShouldBe(new PaymentReturnResult(null, PaymentReturnStatus.Invalid));
    }
}
