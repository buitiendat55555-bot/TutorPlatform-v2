using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using TutorPlatform.Application.Ledger;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Flows;

/// <summary>
/// Tiêu chí xong giai đoạn 3 (ROADMAP): luồng tiền trọn vẹn qua HTTP API — thanh toán (IPN VNPay ký HMAC-SHA512 bằng
/// khoá test, hoặc trang cổng giả lập) → escrow → xác nhận → hoàn thành → giải ngân sau cửa sổ khiếu nại → rút tiền →
/// admin duyệt → đối soát. Dữ liệu nền (môn, gia sư đã duyệt, tài khoản) dựng bằng <see cref="PaymentScenario"/>; job
/// giải ngân gọi qua <c>ISender</c> như <c>BookingMaintenanceWorker</c>. Sau mỗi kịch bản: số dư từng tài khoản, bất
/// biến sổ cái và <c>GET /api/admin/finance/integrity</c>.
/// </summary>
public class Phase3FlowTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const decimal Amount = PaymentScenario.SessionAmount;
    private const decimal TutorShare = PaymentScenario.TutorShare;
    private const decimal Fee = PaymentScenario.Fee;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Fact]
    public async Task Book_PayViaSignedIpn_Confirm_Complete_Release_Withdraw_AdminApproves_IntegrityOk()
    {
        var student = await _s.StudentAsync();
        var tutorUser = _s.Tutor.UserId;

        // 1. Đặt lịch ⇒ chờ thanh toán.
        var booking = await _s.BookAsync(student);
        (await BookingStatusAsync(student, booking)).ShouldBe("AwaitingPayment");

        // 2. Tạo thanh toán ⇒ URL VNPay (đúng số tiền) + mã giao dịch, payment Pending.
        using var client = Factory.CreateClient();
        var (txnRef, amount) = await Factory.CreatePaymentAsync(
            client,
            _s.StudentToken(student),
            booking
        );
        amount.ShouldBe(Amount);
        (await PaymentStatusAsync(student, txnRef)).ShouldBe("Pending");

        // 3. IPN ký bằng khoá test ⇒ 00; gọi lại ⇒ 02, không ghi sổ lần hai.
        var ipn = TestPayments.IpnParameters(txnRef, amount);
        (await Factory.SendIpnAsync(client, ipn)).ShouldBe("00");
        (await Factory.SendIpnAsync(client, ipn)).ShouldBe("02");
        (await PaymentStatusAsync(student, txnRef)).ShouldBe("Succeeded");
        (await BookingStatusAsync(student, booking)).ShouldBe("Pending");
        await ShouldHaveWalletAsync(_s.StudentToken(student), available: 0m, escrow: Amount);
        (await Factory.JournalCountAsync("Deposit", booking)).ShouldBe(1);

        // 4. Gia sư xác nhận; 5. tiến đồng hồ qua giờ kết thúc rồi hoàn thành buổi.
        await _s.ConfirmAsync(booking);
        (await BookingStatusAsync(student, booking)).ShouldBe("Confirmed");
        await _s.CompleteSingleSessionAsync(booking);
        (await BookingStatusAsync(student, booking)).ShouldBe("Completed");

        // 6. Chưa hết cửa sổ khiếu nại 24h ⇒ chưa giải ngân; tiến đủ 24h ⇒ job giải ngân đúng một buổi.
        Factory.Time.Advance(TimeSpan.FromHours(23));
        (await _s.ReleaseAsync()).ShouldBe(0);
        Factory.Time.Advance(TimeSpan.FromHours(1));
        (await _s.ReleaseAsync()).ShouldBe(1);
        (await _s.ReleaseAsync()).ShouldBe(0);

        // 7. Ví gia sư nhận 90%, nền tảng 10%, escrow học viên về 0.
        await ShouldHaveWalletAsync(_s.TutorToken(), available: TutorShare, escrow: 0m);
        await ShouldHaveWalletAsync(_s.StudentToken(student), available: 0m, escrow: 0m);

        // 8. Gia sư rút 200.000đ ⇒ tiền chuyển sang tạm giữ chờ duyệt.
        var withdrawal = await _s.SendOkAsync(
            HttpMethod.Post,
            "/api/withdrawals",
            _s.TutorToken(),
            new
            {
                amount = 200_000m,
                bankName = "Vietcombank",
                bankAccount = "0011223344556",
                accountHolder = "NGUYEN THI LAN",
            },
            HttpStatusCode.Created
        );
        withdrawal.GetProperty("status").GetString().ShouldBe("Requested");
        withdrawal.GetProperty("maskedBankAccount").GetString()!.ShouldNotContain("0011223344556");
        var withdrawalId = withdrawal.GetProperty("id").GetGuid();
        await ShouldHaveWalletAsync(
            _s.TutorToken(),
            available: TutorShare - 200_000m,
            escrow: 0m,
            hold: 200_000m
        );

        // 9. Admin thấy yêu cầu đang chờ và duyệt (đã chuyển khoản thủ công).
        var admin = _s.AdminToken(await _s.AdminAsync());
        var requested = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/admin/withdrawals?status=Requested",
            admin
        );
        requested.GetProperty("totalCount").GetInt32().ShouldBe(1);
        requested.GetProperty("items")[0].GetProperty("id").GetGuid().ShouldBe(withdrawalId);
        var approved = await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/admin/withdrawals/{withdrawalId}/approve",
            admin,
            new { reference = "FT26110500001" }
        );
        approved.GetProperty("status").GetString().ShouldBe("Paid");
        (await _s.SendOkAsync(HttpMethod.Get, "/api/withdrawals", _s.TutorToken()))
            .GetProperty("items")[0]
            .GetProperty("status")
            .GetString()
            .ShouldBe("Paid");
        await ShouldHaveWalletAsync(
            _s.TutorToken(),
            available: TutorShare - 200_000m,
            escrow: 0m,
            hold: 0m
        );

        // 10. Sổ cái từng tài khoản + đối soát admin.
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.GatewayClearing, -Amount),
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(tutorUser), TutorShare - 200_000m),
            (LedgerAccountKey.WithdrawalHold(tutorUser), 0m),
            (LedgerAccountKey.PlatformRevenue, Fee),
            (LedgerAccountKey.PayoutClearing, 200_000m)
        );
        await ShouldPassIntegrityAsync(admin);
        var summary = await _s.SendOkAsync(HttpMethod.Get, "/api/admin/finance/summary", admin);
        summary.GetProperty("gatewayInflow").GetDecimal().ShouldBe(Amount);
        summary.GetProperty("walletPayments").GetDecimal().ShouldBe(0m);
        summary.GetProperty("escrowHeld").GetDecimal().ShouldBe(0m);
        summary.GetProperty("releasedToTutors").GetDecimal().ShouldBe(TutorShare);
        summary.GetProperty("platformFees").GetDecimal().ShouldBe(Fee);
        summary.GetProperty("refunded").GetDecimal().ShouldBe(0m);
        summary.GetProperty("withdrawn").GetDecimal().ShouldBe(200_000m);
        summary.GetProperty("pendingWithdrawals").GetDecimal().ShouldBe(0m);
        summary.GetProperty("pendingWithdrawalCount").GetInt32().ShouldBe(0);
    }

    [Fact]
    public async Task StudentCancels24hAhead_RefundedToWallet_PaysAnotherBookingWithWallet_IntegrityOk()
    {
        var student = await _s.StudentAsync();

        // Lịch A trả qua IPN rồi học viên huỷ khi còn ≥ 24h ⇒ hoàn 100% vào ví (Available).
        var first = await _s.BookAsync(student, _s.Start(0));
        using var client = Factory.CreateClient();
        var (txnRef, amount) = await Factory.CreatePaymentAsync(
            client,
            _s.StudentToken(student),
            first
        );
        (await Factory.SendIpnAsync(client, TestPayments.IpnParameters(txnRef, amount))).ShouldBe(
            "00"
        );
        await _s.ConfirmAsync(first);
        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{first}/cancel",
                _s.StudentToken(student),
                new { reason = "Đổi lịch học ở trường" }
            )
        );
        (await BookingStatusAsync(student, first)).ShouldBe("Cancelled");
        await ShouldHaveWalletAsync(_s.StudentToken(student), available: Amount, escrow: 0m);

        // Lịch B trả bằng số dư ví ⇒ chờ gia sư, tiền về lại escrow (journal WalletPayment, không qua cổng).
        var second = await _s.BookAsync(student, _s.Start(1));
        var paid = await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/bookings/{second}/pay-with-wallet",
            _s.StudentToken(student),
            new { }
        );
        paid.GetProperty("status").GetString().ShouldBe("Pending");
        await ShouldHaveWalletAsync(_s.StudentToken(student), available: 0m, escrow: Amount);
        (await Factory.JournalCountAsync("WalletPayment", second)).ShouldBe(1);
        (await Factory.JournalCountAsync("Deposit", second)).ShouldBe(0);

        // Ví đã hết tiền ⇒ lịch thứ ba không trả bằng ví được.
        var third = await _s.BookAsync(student, _s.Start(2));
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{third}/pay-with-wallet",
                _s.StudentToken(student),
                new { }
            ),
            HttpStatusCode.BadRequest,
            "wallet.insufficient_funds"
        );

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.GatewayClearing, -Amount),
            (LedgerAccountKey.Available(student), 0m),
            (LedgerAccountKey.Escrow(student), Amount)
        );
        var admin = _s.AdminToken(await _s.AdminAsync());
        await ShouldPassIntegrityAsync(admin);
        var summary = await _s.SendOkAsync(HttpMethod.Get, "/api/admin/finance/summary", admin);
        summary.GetProperty("gatewayInflow").GetDecimal().ShouldBe(Amount);
        summary.GetProperty("refunded").GetDecimal().ShouldBe(Amount);
        summary.GetProperty("walletPayments").GetDecimal().ShouldBe(Amount);
        summary.GetProperty("escrowHeld").GetDecimal().ShouldBe(Amount);
    }

    [Fact]
    public async Task PayThroughSimulatorPage_InsteadOfSignedIpn_ThenCompleteAndRelease_IntegrityOk()
    {
        await using var host = Factory.WithWebHostBuilder(b =>
            b.UseSetting("Payments:Provider", "Simulated")
                .UseSetting("Payments:Simulator:BaseUrl", "http://localhost")
        );
        using var client = host.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }
        );
        var student = await _s.StudentAsync();
        var booking = await _s.BookAsync(student);

        // Tạo thanh toán ⇒ URL trỏ tới trang cổng giả lập của chính API.
        using var created = await SendAsync(
            client,
            HttpMethod.Post,
            $"/api/bookings/{booking}/payments",
            _s.StudentToken(student)
        );
        created.StatusCode.ShouldBe(HttpStatusCode.OK, await PaymentScenario.TextAsync(created));
        var json = await TutorApi.ReadAsync(created);
        var txnRef = json.GetProperty("txnRef").GetString()!;
        var paymentUrl = new Uri(json.GetProperty("paymentUrl").GetString()!);

        // Học viên mở trang giả lập (HTML) rồi bấm "thanh toán thành công" ⇒ cùng handler IPN ⇒ về trang kết quả web.
        using (var page = await client.GetAsync(paymentUrl.PathAndQuery, Ct))
        {
            page.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await PaymentScenario.TextAsync(page)).ShouldContain(txnRef);
        }

        using (
            var pay = await client.PostAsync(paymentUrl.PathAndQuery + "&result=success", null, Ct)
        )
        {
            pay.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            pay.Headers.Location!.ToString().ShouldEndWith($"txnRef={txnRef}&status=success");
        }

        using (
            var status = await SendAsync(
                client,
                HttpMethod.Get,
                $"/api/payments/{txnRef}",
                _s.StudentToken(student)
            )
        )
        {
            status.StatusCode.ShouldBe(HttpStatusCode.OK);
            var dto = await TutorApi.ReadAsync(status);
            dto.GetProperty("status").GetString().ShouldBe("Succeeded");
            dto.GetProperty("provider").GetString().ShouldBe("Simulated");
        }

        await ShouldHaveWalletAsync(_s.StudentToken(student), available: 0m, escrow: Amount);

        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);
        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await _s.ReleaseAsync()).ShouldBe(1);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.GatewayClearing, -Amount),
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee)
        );
        await ShouldPassIntegrityAsync(_s.AdminToken(await _s.AdminAsync()));
    }

    // ---------- Hỗ trợ ----------

    private async Task<string> BookingStatusAsync(Guid student, Guid booking) =>
        (await _s.SendOkAsync(HttpMethod.Get, $"/api/bookings/{booking}", _s.StudentToken(student)))
            .GetProperty("status")
            .GetString()!;

    private async Task<string> PaymentStatusAsync(Guid student, string txnRef) =>
        (await _s.SendOkAsync(HttpMethod.Get, $"/api/payments/{txnRef}", _s.StudentToken(student)))
            .GetProperty("status")
            .GetString()!;

    private async Task ShouldHaveWalletAsync(
        string token,
        decimal available,
        decimal escrow,
        decimal hold = 0m
    )
    {
        var wallet = await _s.SendOkAsync(HttpMethod.Get, "/api/wallet", token);
        wallet.GetProperty("available").GetDecimal().ShouldBe(available);
        wallet.GetProperty("escrow").GetDecimal().ShouldBe(escrow);
        wallet.GetProperty("withdrawalHold").GetDecimal().ShouldBe(hold);
    }

    private async Task ShouldPassIntegrityAsync(string adminToken)
    {
        var report = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/admin/finance/integrity",
            adminToken
        );
        report.GetProperty("ok").GetBoolean().ShouldBeTrue(report.ToString());
        report
            .GetProperty("checks")
            .EnumerateArray()
            .ShouldAllBe(c => c.GetProperty("ok").GetBoolean());
        await Factory.ShouldHaveConsistentLedgerAsync();
    }

    private static Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        string token
    )
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request, Ct);
    }
}
