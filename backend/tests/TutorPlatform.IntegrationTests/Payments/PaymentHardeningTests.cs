using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using TutorPlatform.Infrastructure.Payments;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Gia cố sau review GD3: cổng giả lập chỉ ở Development/Testing trừ khi bật rõ
/// <c>Payments:Simulator:AllowInNonDevelopment</c> (khi đó cảnh báo + chặn duyệt rút tiền); rate limit theo IP cho
/// IPN/return/cổng giả lập và theo người dùng cho mở khiếu nại.
/// </summary>
public class PaymentHardeningTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    private WebApplicationFactory<Program> Staging(params (string Key, string Value)[] settings) =>
        Factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Staging");
            // Ngoài Development/Testing, App:WebBaseUrl bắt buộc https.
            b.UseSetting("App:WebBaseUrl", "https://web.test");
            foreach (var (key, value) in settings)
            {
                b.UseSetting(key, value);
            }
        });

    // ---------- Cổng giả lập ngoài Development/Testing ----------

    [Fact]
    public async Task Simulator_InNonDevelopmentWithoutFlag_HostRefusesToStart()
    {
        await using var host = Staging(("Payments:Provider", "Simulated"));

        var error = Should.Throw<OptionsValidationException>(() => host.CreateClient());

        error.Message.ShouldContain("AllowInNonDevelopment");
    }

    [Fact]
    public async Task Simulator_InNonDevelopmentWithVnPay_NotMapped()
    {
        await using var host = Staging();
        using var client = host.CreateClient();

        // Rơi vào GET /api/payments/{txnRef} (cần đăng nhập) — không có trang giả lập.
        using var page = await client.GetAsync(SimulatedPaymentGateway.SimulatorPath, Ct);

        page.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Simulator_InNonDevelopmentWithFlag_Mapped_WarnsAtStartup_AndBlocksWithdrawalApproval()
    {
        Factory.Logs.Clear();
        await using var host = Staging(
            ("Payments:Provider", "Simulated"),
            ("Payments:Simulator:AllowInNonDevelopment", "true")
        );
        using var client = host.CreateClient();

        using (var page = await client.GetAsync(SimulatedPaymentGateway.SimulatorPath, Ct))
        {
            // Trang giả lập có map: đơn sai chữ ký → 400 HTML.
            page.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            page.Content.Headers.ContentType!.MediaType.ShouldBe("text/html");
        }

        Factory.Logs.Events.ShouldContain(e =>
            e.Level == Serilog.Events.LogEventLevel.Warning
            && e.RenderMessage(CultureInfo.InvariantCulture).Contains("GIẢ LẬP")
        );

        var student = await _s.StudentAsync();
        await Factory.CreditWalletAsync(student, 100_000m);
        using var created = await SendAsync(
            client,
            HttpMethod.Post,
            "/api/withdrawals",
            _s.StudentToken(student),
            new
            {
                amount = 60_000m,
                bankName = "Vietcombank",
                bankAccount = "0123456789",
                accountHolder = "NGUYEN VAN A",
            }
        );
        created.StatusCode.ShouldBe(
            HttpStatusCode.Created,
            await PaymentScenario.TextAsync(created)
        );
        var withdrawalId = (await Tutors.TutorApi.ReadAsync(created)).GetProperty("id").GetGuid();
        var admin = await _s.AdminAsync();

        await PaymentScenario.ShouldBeProblemAsync(
            await SendAsync(
                client,
                HttpMethod.Post,
                $"/api/admin/withdrawals/{withdrawalId}/approve",
                _s.AdminToken(admin),
                new { }
            ),
            HttpStatusCode.Conflict,
            "withdrawal.simulated_funds"
        );

        // Từ chối vẫn được — tiền giữ trả về ví, sổ cái nhất quán.
        await PaymentScenario.ShouldSucceedAsync(
            await SendAsync(
                client,
                HttpMethod.Post,
                $"/api/admin/withdrawals/{withdrawalId}/reject",
                _s.AdminToken(admin),
                new { reason = "Tiền giả lập" }
            )
        );
        await Factory.ShouldHaveBalancesAsync(
            (Application.Ledger.LedgerAccountKey.Available(student), 100_000m),
            (Application.Ledger.LedgerAccountKey.WithdrawalHold(student), 0m)
        );
    }

    // ---------- Rate limit ----------

    [Theory]
    [InlineData(TestPayments.IpnUrl)]
    [InlineData(TestPayments.ReturnUrl)]
    public async Task PaymentCallbacks_OverIpLimit_Return429(string path)
    {
        await using var host = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:PaymentCallback:PermitLimit", "2")
        );
        using var client = host.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }
        );

        for (var i = 0; i < 2; i++)
        {
            using var ok = await client.GetAsync(path, Ct);
            ok.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
        }

        await PaymentScenario.ShouldBeProblemAsync(
            await client.GetAsync(path, Ct),
            HttpStatusCode.TooManyRequests,
            "rate_limited"
        );
    }

    [Fact]
    public async Task OpenDispute_OverUserLimit_Returns429()
    {
        await using var host = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:DisputeCreate:PermitLimit", "1")
        );
        using var client = host.CreateClient();
        var token = _s.StudentToken(await _s.StudentAsync());
        var url = $"/api/bookings/{Guid.NewGuid()}/sessions/{Guid.NewGuid()}/dispute";

        await PaymentScenario.ShouldBeProblemAsync(
            await SendAsync(client, HttpMethod.Post, url, token, new { reason = "Không học" }),
            HttpStatusCode.NotFound
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await SendAsync(client, HttpMethod.Post, url, token, new { reason = "Không học" }),
            HttpStatusCode.TooManyRequests,
            "rate_limited"
        );
    }

    private static Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        string token,
        object body
    )
    {
        var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request, Ct);
    }
}
