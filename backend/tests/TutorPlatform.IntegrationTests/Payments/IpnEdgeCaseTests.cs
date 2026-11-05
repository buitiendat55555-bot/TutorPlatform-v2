using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Infrastructure.Payments;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// IPN biên (GD3): tham số thiếu, <c>vnp_Amount</c> lỗi định dạng/âm/tràn, khoá lặp trong query, hoa/thường chữ ký,
/// query quá lớn, IPN cho giao dịch đã thất bại rồi báo thành công (và ngược lại). Sau mỗi kịch bản: không cộng tiền sai
/// và sổ cái nhất quán.
/// </summary>
public class IpnEdgeCaseTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const decimal Amount = PaymentScenario.SessionAmount;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);
    private readonly HttpClient _client = factory.CreateClient();

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Theory]
    [InlineData("vnp_TxnRef")]
    [InlineData("vnp_Amount")]
    public async Task SignedButMissingRequiredParameter_Returns99_NothingChanges(string missing)
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, Amount);
        parameters.Remove(missing);
        Resign(parameters);

        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("99");

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-30000000")]
    [InlineData("+30000000")]
    [InlineData(" 30000000")]
    [InlineData("30000000.00")]
    [InlineData("3e7")]
    [InlineData("30,000,000")]
    [InlineData("99999999999999999999")]
    public async Task SignedAmountNotANonNegativeInteger_Returns99_NothingChanges(string amount)
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, Amount);
        parameters["vnp_Amount"] = amount;
        Resign(parameters);

        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("99");

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("100")]
    [InlineData("3000000000")]
    [InlineData("9223372036854775807")]
    public async Task SignedAmountMismatch_Returns04_ThenCorrectAmountStillAccepted(string amount)
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, Amount);
        parameters["vnp_Amount"] = amount;
        Resign(parameters);

        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("04");
        await ShouldBeUntouchedAsync(student, booking, txnRef);

        (await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(txnRef, Amount))).ShouldBe(
            "00"
        );
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.GatewayClearing, -Amount)
        );
    }

    [Theory]
    [InlineData("vnp_Amount")]
    [InlineData("vnp_TxnRef")]
    [InlineData("vnp_ResponseCode")]
    public async Task DuplicateKeyInQuery_Returns97_NothingChanges(string key)
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, Amount);
        var query =
            $"{TestPayments.ToQuery(parameters)}&{key}={Uri.EscapeDataString(parameters[key])}";

        (await SendRawIpnAsync(query)).ShouldBe("97");

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Fact]
    public async Task EmptyQuery_Or_EmptySignature_Returns97()
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        (await SendRawIpnAsync("")).ShouldBe("97");
        var parameters = TestPayments.IpnParameters(txnRef, Amount);
        parameters[VnPaySigner.SecureHashKey] = "";
        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("97");

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Fact]
    public async Task TooManyParameters_Or_ValueTooLong_Returns97_EvenIfSigned()
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();

        var many = TestPayments.IpnParameters(txnRef, Amount);
        for (var i = 0; many.Count <= VnPayProtocolGateway.MaxParameters; i++)
        {
            many[$"vnp_Extra{i:D2}"] = "x";
        }

        Resign(many);
        (await Factory.SendIpnAsync(_client, many)).ShouldBe("97");

        var longValue = TestPayments.IpnParameters(txnRef, Amount);
        longValue["vnp_OrderInfo"] = new string('a', VnPayProtocolGateway.MaxValueLength + 1);
        Resign(longValue);
        (await Factory.SendIpnAsync(_client, longValue)).ShouldBe("97");

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Fact]
    public async Task UppercaseSignature_IsAccepted_LikeVnPaySample()
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, Amount);
        parameters[VnPaySigner.SecureHashKey] = parameters[VnPaySigner.SecureHashKey]
            .ToUpperInvariant();

        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("00");

        (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.Pending);
        await Factory.ShouldHaveBalancesAsync((LedgerAccountKey.Escrow(student), Amount));
    }

    [Fact]
    public async Task UnsignedExtraParameters_AreIgnored_SignatureStillValid()
    {
        var (student, _, txnRef) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, Amount);
        parameters["utm_source"] = "email";
        parameters[VnPaySigner.SecureHashTypeKey] = "SHA256";

        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("00");
        await Factory.ShouldHaveBalancesAsync((LedgerAccountKey.Escrow(student), Amount));
    }

    [Fact]
    public async Task FailedThenSuccess_SameTxnRef_Returns02_NoMoney_PaymentStaysFailed()
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        (
            await Factory.SendIpnAsync(
                _client,
                TestPayments.IpnParameters(
                    txnRef,
                    Amount,
                    responseCode: "24",
                    transactionStatus: "02"
                )
            )
        ).ShouldBe("00");

        (await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(txnRef, Amount))).ShouldBe(
            "02"
        );

        (await PaymentAsync(txnRef)).Status.ShouldBe(PaymentStatus.Failed);
        (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.AwaitingPayment);
        (await Factory.JournalCountAsync("Deposit")).ShouldBe(0);
        (await Factory.JournalCountAsync("DepositToWallet")).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 0m),
            (LedgerAccountKey.GatewayClearing, 0m)
        );
    }

    [Fact]
    public async Task SuccessThenFailed_SameTxnRef_Returns02_MoneyKept_PaymentStaysSucceeded()
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        (await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(txnRef, Amount))).ShouldBe(
            "00"
        );

        (
            await Factory.SendIpnAsync(
                _client,
                TestPayments.IpnParameters(
                    txnRef,
                    Amount,
                    responseCode: "24",
                    transactionStatus: "02"
                )
            )
        ).ShouldBe("02");

        (await PaymentAsync(txnRef)).Status.ShouldBe(PaymentStatus.Succeeded);
        (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.Pending);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.GatewayClearing, -Amount)
        );
    }

    // Sửa hành vi có chủ đích (review bảo mật GD3): trước đây IPN đúng chữ ký mà thiếu mã kết quả bị coi là thất bại
    // (00, payment Failed) — tức là bất kỳ bộ tham số đã ký nào (vd. chính URL thanh toán) cũng đánh dấu Failed được.
    // Nay thiếu tham số kết quả ⇒ không phải kết quả giao dịch ⇒ 97, payment vẫn Pending.
    [Fact]
    public async Task SignedButMissingResponseCodes_Returns97_PaymentStaysPending()
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, Amount);
        parameters.Remove("vnp_ResponseCode");
        parameters.Remove("vnp_TransactionStatus");
        Resign(parameters);

        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("97");

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Theory]
    [InlineData("vnp_ResponseCode")]
    [InlineData("vnp_TransactionStatus")]
    [InlineData("vnp_TransactionNo")]
    [InlineData("vnp_PayDate")]
    [InlineData("vnp_TmnCode")]
    public async Task SignedButMissingResultParameter_Returns97_NothingChanges(string missing)
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(
            txnRef,
            Amount,
            responseCode: "24",
            transactionStatus: "02"
        );
        parameters.Remove(missing);
        Resign(parameters);

        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("97");

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Fact]
    public async Task SignedWithOtherMerchantTmnCode_Returns97_NothingChanges()
    {
        var (student, booking, txnRef) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, Amount);
        parameters["vnp_TmnCode"] = "KHACTMN1";
        Resign(parameters);

        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("97");

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Fact]
    public async Task PaymentUrlQueryReplayedAsIpn_Returns97_PaymentStaysPending()
    {
        // Học viên (hoặc ai thấy URL) chép nguyên query đã ký của paymentUrl gửi vào IPN/return.
        var student = await _s.StudentAsync();
        var booking = await _s.BookAsync(student);
        var json = await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/payments",
            _s.StudentToken(student)
        );
        var txnRef = json.GetProperty("txnRef").GetString()!;
        var query = new Uri(json.GetProperty("paymentUrl").GetString()!).Query.TrimStart('?');

        (await SendRawIpnAsync(query)).ShouldBe("97");

        using var noRedirect = Factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
            }
        );
        using (var returned = await noRedirect.GetAsync($"{TestPayments.ReturnUrl}?{query}", Ct))
        {
            returned.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            returned.Headers.Location!.ToString().ShouldEndWith("status=invalid");
        }

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Fact]
    public async Task PaymentCreatedThroughOtherProvider_Returns01_NothingChanges()
    {
        // Payment tạo khi Provider=Simulated; sau đó cấu hình chuyển sang VnPay — IPN VNPay (đúng chữ ký) không được
        // chốt giao dịch của cổng giả lập.
        var student = await _s.StudentAsync();
        var booking = await _s.BookAsync(student);
        await using var simulatedHost = Factory.WithWebHostBuilder(b =>
            b.UseSetting("Payments:Provider", "Simulated")
        );
        using var simulatedClient = simulatedHost.CreateClient();
        var (txnRef, amount) = await Factory.CreatePaymentAsync(
            simulatedClient,
            _s.StudentToken(student),
            booking
        );

        (await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(txnRef, amount))).ShouldBe(
            "01"
        );

        await ShouldBeUntouchedAsync(student, booking, txnRef);
    }

    [Fact]
    public async Task LatePaymentForAlreadyPaidBooking_GoesToWallet_NoDoubleCharge()
    {
        // Học viên mở hai tab: tạo giao dịch, giao dịch đầu bị huỷ ở cổng nên tạo giao dịch thứ hai; cổng lại báo
        // cả hai thành công (IPN của giao dịch đầu tới muộn) ⇒ lần trả thứ hai vào ví, không mất tiền, không trả đôi.
        var (student, booking, firstRef) = await PendingPaymentAsync();
        (
            await Factory.SendIpnAsync(
                _client,
                TestPayments.IpnParameters(
                    firstRef,
                    Amount,
                    responseCode: "24",
                    transactionStatus: "02"
                )
            )
        ).ShouldBe("00");
        var (secondRef, _) = await Factory.CreatePaymentAsync(
            _client,
            _s.StudentToken(student),
            booking
        );
        (
            await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(secondRef, Amount))
        ).ShouldBe("00");
        var (thirdRef, _) = await CreateAnotherPaymentDirectlyAsync(student, booking);
        (
            await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(thirdRef, Amount))
        ).ShouldBe("00");

        (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.Pending);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.Available(student), Amount),
            (LedgerAccountKey.GatewayClearing, -2 * Amount)
        );
    }

    // ---------- Hỗ trợ ----------

    private async Task<(Guid Student, Guid Booking, string TxnRef)> PendingPaymentAsync()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookAsync(student);
        var (txnRef, amount) = await Factory.CreatePaymentAsync(
            _client,
            _s.StudentToken(student),
            booking
        );
        amount.ShouldBe(Amount);
        return (student, booking, txnRef);
    }

    /// <summary>
    /// Giao dịch cổng khác cho cùng lịch, tạo qua miền khi lịch còn chờ (mô phỏng tab cũ) — API thì trả lại giao dịch
    /// đang chờ nên không tạo được giao dịch song song.
    /// </summary>
    private async Task<(string TxnRef, decimal Amount)> CreateAnotherPaymentDirectlyAsync(
        Guid student,
        Guid booking
    )
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var payment = Payment.Create(
            booking,
            student,
            PaymentProvider.VnPay,
            Amount,
            Factory.Time.GetUtcNow(),
            TimeSpan.FromMinutes(15)
        );
        db.Payments.Add(payment);
        await db.SaveChangesAsync(Ct);
        return (payment.TxnRef, Amount);
    }

    private static void Resign(Dictionary<string, string> parameters) =>
        parameters[VnPaySigner.SecureHashKey] = VnPaySigner.Sign(
            ApiFactory.TestVnPayHashSecret,
            VnPaySigner.BuildSignData(parameters)
        );

    private async Task<string> SendRawIpnAsync(string query)
    {
        using var response = await _client.GetAsync($"{TestPayments.IpnUrl}?{query}", Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
        using var json = JsonDocument.Parse(body);
        return json.RootElement.GetProperty("RspCode").GetString()!;
    }

    private async Task ShouldBeUntouchedAsync(Guid student, Guid booking, string txnRef)
    {
        (await PaymentAsync(txnRef)).Status.ShouldBe(PaymentStatus.Pending);
        (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.AwaitingPayment);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 0m),
            (LedgerAccountKey.GatewayClearing, 0m)
        );
        (await Factory.JournalCountAsync("Deposit")).ShouldBe(0);
    }

    private async Task<Payment> PaymentAsync(string txnRef)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Payments.AsNoTracking()
            .SingleAsync(p => p.TxnRef == txnRef, Ct);
    }
}
