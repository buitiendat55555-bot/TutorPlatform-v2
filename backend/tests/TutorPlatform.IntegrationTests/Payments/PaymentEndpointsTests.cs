using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mediator;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Payments;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Thanh toán qua HTTP thật (GD3 Task 3): tạo giao dịch VNPay, IPN (97/01/04/00/02, thất bại, đến trễ, song song),
/// return URL, xem giao dịch (IDOR), trả bằng ví, cổng giả lập.
/// </summary>
public class PaymentEndpointsTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly HttpClient _client = factory.CreateClient(
        new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }
    );
    private readonly AuthApi _auth = new(factory, factory.CreateClient());

    private Subject _math = null!;
    private GradeLevel _grade = null!;
    private TutorProfile _tutor = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _math = Subject.Create("Toán", "toan");
        _grade = GradeLevel.Create("Lớp 10", "lop-10", 10);
        await SaveAsync(_math, _grade);
        var tutorUser = await Factory.CreateUserAsync(
            $"gs-{Guid.NewGuid():N}@example.com",
            "Tutor",
            "Gia sư Toán"
        );
        _tutor = TutorProfile.Create(tutorUser, 200_000m, TeachingMode.Online);
        _tutor.AddSubject(_math.Id, _grade.Id);
        _tutor.ReplaceAvailability(
            Enum.GetValues<DayOfWeek>().Select(d => (d, new TimeOnly(6, 0), new TimeOnly(22, 0)))
        );
        _tutor.Approve();
        await SaveAsync(_tutor);
    }

    // ---------- Tạo thanh toán ----------

    [Fact]
    public async Task Create_ReturnsSignedVnPayUrl_SamePaymentOnDoubleClick_NewTxnRefOnLaterRetry()
    {
        var student = await StudentAsync();
        var bookingId = await BookAsync(student.Token);

        using var response = await PostAsync(student.Token, $"/api/bookings/{bookingId}/payments");
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(response));
        var json = await TutorApi.ReadAsync(response);
        var txnRef = json.GetProperty("txnRef").GetString()!;
        txnRef.Length.ShouldBe(32);
        var url = new Uri(json.GetProperty("paymentUrl").GetString()!);
        url.GetLeftPart(UriPartial.Path).ShouldBe(VnPayOptions.SandboxPayUrl);
        var query = QueryHelpers
            .ParseQuery(url.Query)
            .ToDictionary(q => q.Key, q => q.Value.ToString(), StringComparer.Ordinal);
        query["vnp_TxnRef"].ShouldBe(txnRef);
        // 200.000 × 90 / 60 = 300.000 VND → × 100.
        query["vnp_Amount"].ShouldBe("30000000");
        query["vnp_TmnCode"].ShouldBe(ApiFactory.TestVnPayTmnCode);
        query["vnp_ReturnUrl"].ShouldBe(ApiFactory.TestVnPayReturnUrl);
        VnPaySigner.Verify(ApiFactory.TestVnPayHashSecret, query).ShouldBeTrue();
        // Hạn = hết giữ chỗ của lịch (15 phút sau khi đặt).
        json.GetProperty("expiresAt")
            .GetDateTimeOffset()
            .ShouldBe(Factory.Time.GetUtcNow().AddMinutes(15), TimeSpan.FromSeconds(1));

        using var again = await PostAsync(student.Token, $"/api/bookings/{bookingId}/payments");
        again.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await TutorApi.ReadAsync(again)).GetProperty("txnRef").GetString().ShouldBe(txnRef);
        (await PaymentsAsync(bookingId)).Count.ShouldBe(1);

        // Bấm lại sau cửa sổ chống bấm đúp: lượt trước có thể đã vào trang ngân hàng/OTP, VNPay từ chối cùng TxnRef (mã 01)
        // ⇒ phải có TxnRef mới; giao dịch cũ vẫn Pending để IPN đến trễ còn chốt được.
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        using var later = await PostAsync(student.Token, $"/api/bookings/{bookingId}/payments");
        later.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await TutorApi.ReadAsync(later)).GetProperty("txnRef").GetString().ShouldNotBe(txnRef);
        (await PaymentsAsync(bookingId)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Create_OtherStudent404_Tutor403_Paid409_HoldExpired409()
    {
        var owner = await StudentAsync();
        var other = await StudentAsync();
        var bookingId = await BookAsync(owner.Token);
        var url = $"/api/bookings/{bookingId}/payments";

        using (var response = await PostAsync(other.Token, url))
        {
            await ShouldBeProblem(response, HttpStatusCode.NotFound, "booking.not_found");
        }

        using (var tutorClient = Factory.CreateAuthenticatedClient("Tutor"))
        using (var response = await tutorClient.PostAsync(url, null, Ct))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        var expiring = await BookAsync(owner.Token, Start().AddDays(1));
        await Factory.MarkBookingPaidAsync(bookingId);
        using (var response = await PostAsync(owner.Token, url))
        {
            await ShouldBeProblem(response, HttpStatusCode.Conflict, "payment.booking_not_payable");
        }

        Factory.Time.Advance(TimeSpan.FromMinutes(16));
        using (
            var response = await PostAsync(
                Factory.StudentToken(owner.Id),
                $"/api/bookings/{expiring}/payments"
            )
        )
        {
            await ShouldBeProblem(response, HttpStatusCode.Conflict, "payment.booking_expired");
        }
    }

    [Fact]
    public async Task Create_RateLimitedPerUser_Returns429()
    {
        await using var host = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:PaymentCreate:PermitLimit", "1")
        );
        using var client = host.CreateClient();
        var student = await StudentAsync();
        var url = $"/api/bookings/{Guid.NewGuid()}/payments";

        using (var first = await SendAsync(client, HttpMethod.Post, url, student.Token))
        {
            first.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        using var second = await SendAsync(client, HttpMethod.Post, url, student.Token);
        second.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    // ---------- IPN ----------

    [Fact]
    public async Task Ipn_TamperedSignature_Returns97_NothingChanges()
    {
        var (student, bookingId, txnRef, amount) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, amount);
        parameters["vnp_Amount"] = VnPayProtocolGateway.ToVnPayAmount(amount + 1);

        (await Factory.SendIpnAsync(_client, parameters)).ShouldBe("97");
        (
            await Factory.SendIpnAsync(
                _client,
                TestPayments.IpnParameters(txnRef, amount, hashSecret: "khoa-sai")
            )
        ).ShouldBe("97");
        var unsigned = TestPayments.IpnParameters(txnRef, amount);
        unsigned.Remove(VnPaySigner.SecureHashKey);
        (await Factory.SendIpnAsync(_client, unsigned)).ShouldBe("97");

        (await PaymentAsync(txnRef)).Status.ShouldBe(PaymentStatus.Pending);
        (await BookingStatusAsync(bookingId)).ShouldBe(BookingStatus.AwaitingPayment);
        (await Factory.BalanceAsync(LedgerAccountKey.Escrow(student.Id))).ShouldBe(0m);
    }

    [Fact]
    public async Task Ipn_UnknownTxnRef_Returns01()
    {
        (
            await Factory.SendIpnAsync(
                _client,
                TestPayments.IpnParameters(Guid.NewGuid().ToString("N"), 300_000m)
            )
        ).ShouldBe("01");
    }

    [Fact]
    public async Task Ipn_WrongAmount_Returns04_PaymentStaysPending()
    {
        var (_, _, txnRef, amount) = await PendingPaymentAsync();

        (
            await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(txnRef, amount - 1_000))
        ).ShouldBe("04");

        (await PaymentAsync(txnRef)).Status.ShouldBe(PaymentStatus.Pending);
    }

    [Fact]
    public async Task Ipn_Success_Returns00_BookingPendingEscrowCredited_RetryReturns02()
    {
        var (student, bookingId, txnRef, amount) = await PendingPaymentAsync();

        (await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(txnRef, amount))).ShouldBe(
            "00"
        );

        (await BookingStatusAsync(bookingId)).ShouldBe(BookingStatus.Pending);
        (await Factory.BalanceAsync(LedgerAccountKey.Escrow(student.Id))).ShouldBe(amount);
        (await Factory.BalanceAsync(LedgerAccountKey.GatewayClearing)).ShouldBe(-amount);
        var payment = await PaymentAsync(txnRef);
        payment.Status.ShouldBe(PaymentStatus.Succeeded);
        payment.ProviderTxnNo.ShouldBe("14000000");
        payment.ResponseCode.ShouldBe("00");
        payment.ProviderResponse.ShouldNotBeNull();
        payment.ProviderResponse.ShouldContain("vnp_TransactionNo");
        payment.ProviderResponse.ShouldNotContain("vnp_SecureHash");
        (await JournalsAsync(payment.Id)).ShouldBe([JournalType.Deposit]);

        // VNPay gọi lại: đã xử lý, không cộng tiền lần 2.
        (await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(txnRef, amount))).ShouldBe(
            "02"
        );
        (await Factory.BalanceAsync(LedgerAccountKey.Escrow(student.Id))).ShouldBe(amount);
        (await JournalsAsync(payment.Id)).Count.ShouldBe(1);

        // Chủ giao dịch xem trạng thái thật.
        using var get = await SendAsync(
            _client,
            HttpMethod.Get,
            $"/api/payments/{txnRef}",
            student.Token
        );
        get.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dto = await TutorApi.ReadAsync(get);
        dto.GetProperty("status").GetString().ShouldBe("Succeeded");
        dto.GetProperty("bookingId").GetGuid().ShouldBe(bookingId);
        dto.GetProperty("amount").GetDecimal().ShouldBe(amount);
        dto.GetProperty("outcome").GetString().ShouldBe("BookingPaid");
        dto.GetProperty("bookingStatus").GetString().ShouldBe("Pending");
        dto.GetProperty("tutorId").GetGuid().ShouldBe(_tutor.Id);
    }

    [Fact]
    public async Task GetPayment_PendingOrFailed_HasNoOutcome_ButHasBookingStatus()
    {
        var (student, _, txnRef, amount) = await PendingPaymentAsync();
        var pending = await GetPaymentJsonAsync(student, txnRef);
        pending.GetProperty("outcome").ValueKind.ShouldBe(JsonValueKind.Null);
        pending.GetProperty("bookingStatus").GetString().ShouldBe("AwaitingPayment");
        pending.GetProperty("tutorId").GetGuid().ShouldBe(_tutor.Id);

        (
            await Factory.SendIpnAsync(
                _client,
                TestPayments.IpnParameters(
                    txnRef,
                    amount,
                    responseCode: "24",
                    transactionStatus: "02"
                )
            )
        ).ShouldBe("00");
        var failed = await GetPaymentJsonAsync(student, txnRef);
        failed.GetProperty("status").GetString().ShouldBe("Failed");
        failed.GetProperty("outcome").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    private async Task<JsonElement> GetPaymentJsonAsync(StudentAccount student, string txnRef)
    {
        using var get = await SendAsync(
            _client,
            HttpMethod.Get,
            $"/api/payments/{txnRef}",
            Factory.TokenFor(student.Id, "Student") // token mới: các test tua đồng hồ làm token cũ hết hạn
        );
        get.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await TutorApi.ReadAsync(get);
    }

    [Fact]
    public async Task Ipn_GatewayFailure_MarksPaymentFailed_BookingStillAwaiting_NewPaymentAllowed()
    {
        var (student, bookingId, txnRef, amount) = await PendingPaymentAsync();

        (
            await Factory.SendIpnAsync(
                _client,
                TestPayments.IpnParameters(
                    txnRef,
                    amount,
                    responseCode: "24",
                    transactionStatus: "02"
                )
            )
        ).ShouldBe("00");

        var payment = await PaymentAsync(txnRef);
        payment.Status.ShouldBe(PaymentStatus.Failed);
        payment.ResponseCode.ShouldBe("24");
        (await BookingStatusAsync(bookingId)).ShouldBe(BookingStatus.AwaitingPayment);
        (await JournalsAsync(payment.Id)).ShouldBeEmpty();

        var (retryRef, _) = await Factory.CreatePaymentAsync(_client, student.Token, bookingId);
        retryRef.ShouldNotBe(txnRef);

        // Mã phản hồi 00 nhưng trạng thái giao dịch khác 00 vẫn là thất bại.
        (
            await Factory.SendIpnAsync(
                _client,
                TestPayments.IpnParameters(retryRef, amount, transactionStatus: "02")
            )
        ).ShouldBe("00");
        (await PaymentAsync(retryRef)).Status.ShouldBe(PaymentStatus.Failed);
        (await Factory.BalanceAsync(LedgerAccountKey.Escrow(student.Id))).ShouldBe(0m);
    }

    [Fact]
    public async Task Ipn_LateAfterBookingExpired_CreditsAvailable_BookingStaysExpired()
    {
        var (student, bookingId, txnRef, amount) = await PendingPaymentAsync();
        Factory.Time.Advance(TimeSpan.FromMinutes(16));
        await using (var scope = Factory.CreateScope())
        {
            (
                await scope
                    .ServiceProvider.GetRequiredService<ISender>()
                    .Send(new ExpirePendingBookingsCommand(), Ct)
            ).ShouldBe(1);
        }

        (await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(txnRef, amount))).ShouldBe(
            "00"
        );

        (await BookingStatusAsync(bookingId)).ShouldBe(BookingStatus.Expired);
        (await Factory.BalanceAsync(LedgerAccountKey.Available(student.Id))).ShouldBe(amount);
        (await Factory.BalanceAsync(LedgerAccountKey.Escrow(student.Id))).ShouldBe(0m);
        var payment = await PaymentAsync(txnRef);
        payment.Status.ShouldBe(PaymentStatus.Succeeded);
        (await JournalsAsync(payment.Id)).ShouldBe([JournalType.DepositToWallet]);
        (await Factory.BalanceAsync(LedgerAccountKey.GatewayClearing)).ShouldBe(-amount);

        var dto = await GetPaymentJsonAsync(student, txnRef);
        dto.GetProperty("status").GetString().ShouldBe("Succeeded");
        dto.GetProperty("outcome").GetString().ShouldBe("CreditedToWallet");
        dto.GetProperty("bookingStatus").GetString().ShouldBe("Expired");

        // IPN lặp: idempotent, không nạp thêm.
        (await Factory.SendIpnAsync(_client, TestPayments.IpnParameters(txnRef, amount))).ShouldBe(
            "02"
        );
        (await Factory.BalanceAsync(LedgerAccountKey.Available(student.Id))).ShouldBe(amount);
        (await JournalsAsync(payment.Id)).Count.ShouldBe(1);
        (await GetPaymentJsonAsync(student, txnRef))
            .GetProperty("outcome")
            .GetString()
            .ShouldBe("CreditedToWallet");
    }

    [Fact]
    public async Task Ipn_TwoInParallel_SameTxnRef_PostsLedgerOnce()
    {
        var (student, _, txnRef, amount) = await PendingPaymentAsync();
        var parameters = TestPayments.IpnParameters(txnRef, amount);
        using var other = Factory.CreateClient();

        var codes = await Task.WhenAll(
            Factory.SendIpnAsync(_client, parameters),
            Factory.SendIpnAsync(other, parameters)
        );

        codes.ShouldBe(["00", "02"], ignoreOrder: true);
        (await JournalsAsync((await PaymentAsync(txnRef)).Id)).Count.ShouldBe(1);
        (await Factory.BalanceAsync(LedgerAccountKey.Escrow(student.Id))).ShouldBe(amount);
    }

    // ---------- Return URL ----------

    [Fact]
    public async Task Return_RedirectsToWebResult_FailedAndTamperedDoNotChangeData_SuccessConfirmsOnce()
    {
        var (_, bookingId, txnRef, amount) = await PendingPaymentAsync();

        var failed = await ReturnLocationAsync(
            TestPayments.IpnParameters(txnRef, amount, responseCode: "24", transactionStatus: "02")
        );
        failed.ShouldBe($"http://localhost:5173/payments/result?txnRef={txnRef}&status=failed");

        var tampered = TestPayments.IpnParameters(txnRef, amount);
        tampered["vnp_ResponseCode"] = "00";
        tampered["vnp_TxnRef"] = Guid.NewGuid().ToString("N");
        (await ReturnLocationAsync(tampered)).ShouldBe(
            "http://localhost:5173/payments/result?status=invalid"
        );

        // Thất bại hoặc sai chữ ký: không đổi dữ liệu.
        (await PaymentAsync(txnRef)).Status.ShouldBe(PaymentStatus.Pending);
        (await BookingStatusAsync(bookingId)).ShouldBe(BookingStatus.AwaitingPayment);

        // Thành công + chữ ký đúng: return URL tự chốt giao dịch (IPN có thể không bao giờ gọi về).
        var success = await ReturnLocationAsync(TestPayments.IpnParameters(txnRef, amount));
        success.ShouldBe($"http://localhost:5173/payments/result?txnRef={txnRef}&status=success");
        (await PaymentAsync(txnRef)).Status.ShouldBe(PaymentStatus.Succeeded);
        (await BookingStatusAsync(bookingId)).ShouldBe(BookingStatus.Pending);

        // Return lặp / IPN đến sau: idempotent, chỉ một bút toán.
        _ = await ReturnLocationAsync(TestPayments.IpnParameters(txnRef, amount));
        (await JournalsAsync((await PaymentAsync(txnRef)).Id)).Count.ShouldBe(1);
    }

    // ---------- Xem giao dịch ----------

    [Fact]
    public async Task GetPayment_OtherUserOrUnknown_Returns404_Anonymous401()
    {
        var (_, _, txnRef, _) = await PendingPaymentAsync();
        var other = await StudentAsync();

        using (
            var response = await SendAsync(
                _client,
                HttpMethod.Get,
                $"/api/payments/{txnRef}",
                other.Token
            )
        )
        {
            await ShouldBeProblem(response, HttpStatusCode.NotFound, "payment.not_found");
        }

        using (
            var response = await SendAsync(
                _client,
                HttpMethod.Get,
                $"/api/payments/{Guid.NewGuid():N}",
                other.Token
            )
        )
        {
            await ShouldBeProblem(response, HttpStatusCode.NotFound, "payment.not_found");
        }

        using var anonymous = await _client.GetAsync($"/api/payments/{txnRef}", Ct);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---------- Trả bằng ví ----------

    [Fact]
    public async Task PayWithWallet_InsufficientFunds_Returns400_BookingStillAwaiting()
    {
        var student = await StudentAsync();
        var bookingId = await BookAsync(student.Token);
        await Factory.CreditWalletAsync(student.Id, 100_000m);

        using var response = await PostAsync(
            student.Token,
            $"/api/bookings/{bookingId}/pay-with-wallet"
        );

        await ShouldBeProblem(response, HttpStatusCode.BadRequest, "wallet.insufficient_funds");
        (await BookingStatusAsync(bookingId)).ShouldBe(BookingStatus.AwaitingPayment);
        (await Factory.BalanceAsync(LedgerAccountKey.Available(student.Id))).ShouldBe(100_000m);
    }

    [Fact]
    public async Task PayWithWallet_EnoughFunds_MovesAvailableToEscrow_BookingPending()
    {
        var student = await StudentAsync();
        var other = await StudentAsync();
        var bookingId = await BookAsync(student.Token);
        await Factory.CreditWalletAsync(student.Id, 500_000m);
        var url = $"/api/bookings/{bookingId}/pay-with-wallet";

        using (var response = await PostAsync(other.Token, url))
        {
            await ShouldBeProblem(response, HttpStatusCode.NotFound, "booking.not_found");
        }

        using (var response = await PostAsync(student.Token, url))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(response));
            (await TutorApi.ReadAsync(response))
                .GetProperty("status")
                .GetString()
                .ShouldBe("Pending");
        }

        (await Factory.BalanceAsync(LedgerAccountKey.Available(student.Id))).ShouldBe(200_000m);
        (await Factory.BalanceAsync(LedgerAccountKey.Escrow(student.Id))).ShouldBe(300_000m);
        (await PaymentsAsync(bookingId)).ShouldBeEmpty();

        using var again = await PostAsync(student.Token, url);
        await ShouldBeProblem(again, HttpStatusCode.Conflict, "payment.booking_not_payable");
    }

    // ---------- Cổng giả lập ----------

    [Fact]
    public async Task Simulator_NotMappedWhenProviderIsVnPay()
    {
        var student = await StudentAsync();

        // "simulator" rơi vào GET /api/payments/{txnRef} (cần đăng nhập) — không có trang giả lập.
        using (var anonymous = await _client.GetAsync(SimulatedPaymentGateway.SimulatorPath, Ct))
        {
            anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        using (
            var response = await SendAsync(
                _client,
                HttpMethod.Get,
                SimulatedPaymentGateway.SimulatorPath,
                student.Token
            )
        )
        {
            await ShouldBeProblem(response, HttpStatusCode.NotFound, "payment.not_found");
        }

        using var post = await _client.PostAsync(
            SimulatedPaymentGateway.SimulatorPath + "?result=success",
            null,
            Ct
        );
        post.IsSuccessStatusCode.ShouldBeFalse();
        post.StatusCode.ShouldNotBe(HttpStatusCode.Redirect);
    }

    [Fact]
    public async Task Simulator_SuccessButton_RunsIpnHandler_AndRedirectsToWeb()
    {
        await using var host = Factory.WithWebHostBuilder(b =>
            b.UseSetting("Payments:Provider", "Simulated")
                .UseSetting("Payments:Simulator:BaseUrl", "http://localhost")
        );
        using var client = host.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }
        );
        var student = await StudentAsync();
        var bookingId = await BookAsync(student.Token);

        using var created = await SendAsync(
            client,
            HttpMethod.Post,
            $"/api/bookings/{bookingId}/payments",
            student.Token
        );
        created.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(created));
        var json = await TutorApi.ReadAsync(created);
        var txnRef = json.GetProperty("txnRef").GetString()!;
        var paymentUrl = new Uri(json.GetProperty("paymentUrl").GetString()!);
        paymentUrl.AbsolutePath.ShouldBe(SimulatedPaymentGateway.SimulatorPath);

        using (var page = await client.GetAsync(paymentUrl.PathAndQuery, Ct))
        {
            page.StatusCode.ShouldBe(HttpStatusCode.OK);
            page.Content.Headers.ContentType!.MediaType.ShouldBe("text/html");
            var html = await Text(page);
            html.ShouldContain("Cổng thanh toán giả lập");
            html.ShouldContain(txnRef);
            html.ShouldContain("result=success");
            page.Headers.GetValues("Content-Security-Policy")
                .Single()
                .ShouldContain("default-src 'none'");
            page.Headers.GetValues("Content-Security-Policy")
                .Single()
                .ShouldMatch(@"form-action 'self' https?://[^ ;]+");
        }

        // URL bị sửa số tiền → chữ ký sai.
        using (
            var tampered = await client.GetAsync(
                paymentUrl.PathAndQuery.Replace(
                    "vnp_Amount=",
                    "vnp_Amount=1",
                    StringComparison.Ordinal
                ),
                Ct
            )
        )
        {
            tampered.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        using var pay = await client.PostAsync(
            paymentUrl.PathAndQuery + "&result=success",
            null,
            Ct
        );
        pay.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        pay.Headers.Location!.ToString()
            .ShouldBe($"http://localhost:5173/payments/result?txnRef={txnRef}&status=success");

        (await BookingStatusAsync(bookingId)).ShouldBe(BookingStatus.Pending);
        var payment = await PaymentAsync(txnRef);
        payment.Provider.ShouldBe(PaymentProvider.Simulated);
        payment.Status.ShouldBe(PaymentStatus.Succeeded);
        (await Factory.BalanceAsync(LedgerAccountKey.Escrow(student.Id))).ShouldBe(300_000m);
    }

    [Fact]
    public async Task Simulator_FailureButton_MarksPaymentFailed()
    {
        await using var host = Factory.WithWebHostBuilder(b =>
            b.UseSetting("Payments:Provider", "Simulated")
        );
        using var client = host.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }
        );
        var student = await StudentAsync();
        var bookingId = await BookAsync(student.Token);
        using var created = await SendAsync(
            client,
            HttpMethod.Post,
            $"/api/bookings/{bookingId}/payments",
            student.Token
        );
        var json = await TutorApi.ReadAsync(created);
        var paymentUrl = new Uri(json.GetProperty("paymentUrl").GetString()!);

        using var pay = await client.PostAsync(
            paymentUrl.PathAndQuery + "&result=failure",
            null,
            Ct
        );

        pay.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        pay.Headers.Location!.ToString().ShouldEndWith("&status=failed");
        (await PaymentAsync(json.GetProperty("txnRef").GetString()!)).Status.ShouldBe(
            PaymentStatus.Failed
        );
        (await BookingStatusAsync(bookingId)).ShouldBe(BookingStatus.AwaitingPayment);
    }

    // ---------- Hỗ trợ ----------

    private sealed record StudentAccount(Guid Id, string Token);

    private async Task<(
        StudentAccount Student,
        Guid BookingId,
        string TxnRef,
        decimal Amount
    )> PendingPaymentAsync()
    {
        var student = await StudentAsync();
        var bookingId = await BookAsync(student.Token);
        var (txnRef, amount) = await Factory.CreatePaymentAsync(_client, student.Token, bookingId);
        amount.ShouldBe(300_000m);
        return (student, bookingId, txnRef, amount);
    }

    private async Task<string> ReturnLocationAsync(IReadOnlyDictionary<string, string> parameters)
    {
        using var response = await _client.GetAsync(
            $"{TestPayments.ReturnUrl}?{TestPayments.ToQuery(parameters)}",
            Ct
        );
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        return response.Headers.Location!.ToString();
    }

    private async Task<Guid> BookAsync(string token, DateTimeOffset? start = null)
    {
        using var response = await SendAsync(
            _client,
            HttpMethod.Post,
            "/api/bookings",
            token,
            JsonContent.Create(
                new
                {
                    tutorId = _tutor.Id,
                    subjectId = _math.Id,
                    gradeLevelId = _grade.Id,
                    mode = "Online",
                    startsAt = start ?? Start(),
                    durationMinutes = 90,
                }
            )
        );
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(response));
        return (await TutorApi.ReadAsync(response)).GetProperty("id").GetGuid();
    }

    /// <summary>18:00 giờ VN, ít nhất 2 ngày sau "bây giờ" của đồng hồ giả.</summary>
    private DateTimeOffset Start()
    {
        var local = TimeZoneInfo.ConvertTime(Factory.Time.GetUtcNow(), Vn).Date.AddDays(2);
        return new DateTimeOffset(local.AddHours(18), TimeSpan.FromHours(7)).ToUniversalTime();
    }

    private async Task<StudentAccount> StudentAsync()
    {
        var email = $"hv-{Guid.NewGuid():N}@example.com";
        var id = await Factory.CreateUserAsync(email, "Student", "Học viên");
        using var login = await _auth.LoginAsync(email);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        return new StudentAccount(
            id,
            (await TutorApi.ReadAsync(login)).GetProperty("accessToken").GetString()!
        );
    }

    private Task<HttpResponseMessage> PostAsync(string token, string url) =>
        SendAsync(_client, HttpMethod.Post, url, token);

    private static Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        string token,
        HttpContent? content = null
    )
    {
        var request = new HttpRequestMessage(method, url) { Content = content };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer",
            token
        );
        return client.SendAsync(request, Ct);
    }

    private async Task<Payment> PaymentAsync(string txnRef)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Payments.AsNoTracking()
            .SingleAsync(p => p.TxnRef == txnRef, Ct);
    }

    private async Task<List<Payment>> PaymentsAsync(Guid bookingId)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Payments.AsNoTracking()
            .Where(p => p.BookingId == bookingId)
            .ToListAsync(Ct);
    }

    private async Task<List<JournalType>> JournalsAsync(Guid paymentId)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Journals.AsNoTracking()
            .Where(j => j.PaymentId == paymentId)
            .Select(j => j.Type)
            .ToListAsync(Ct);
    }

    private async Task<BookingStatus> BookingStatusAsync(Guid bookingId)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Bookings.AsNoTracking()
            .Where(b => b.Id == bookingId)
            .Select(b => b.Status)
            .SingleAsync(Ct);
    }

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }

    private static async Task ShouldBeProblem(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code
    )
    {
        response.StatusCode.ShouldBe(status, await Text(response));
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe(code);
    }

    private static Task<string> Text(HttpResponseMessage response) =>
        response.Content.ReadAsStringAsync(Ct);
}
