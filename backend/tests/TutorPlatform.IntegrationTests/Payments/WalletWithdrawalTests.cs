using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Npgsql;
using TutorPlatform.Application.Ledger;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Ví + rút tiền qua API (GD3 Task 5, P11): số dư, lịch sử bút toán, tạo/huỷ yêu cầu rút, admin duyệt/từ chối; số dư
/// không đủ/dưới tối thiểu, yêu cầu song song, sai trạng thái, IDOR, che số tài khoản. Sau mỗi kịch bản kiểm số dư và
/// bất biến sổ cái (<see cref="LedgerAssertions"/>).
/// </summary>
public class WalletWithdrawalTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string BankAccount = "0123456789";
    private const string Masked = "******6789";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    // ---------- Ví ----------

    [Fact]
    public async Task Wallet_WithoutAccounts_ReturnsZeros_AndCreatesNoAccount()
    {
        var student = await _s.StudentAsync();

        var wallet = await _s.SendOkAsync(HttpMethod.Get, "/api/wallet", _s.StudentToken(student));

        wallet.GetProperty("available").GetDecimal().ShouldBe(0m);
        wallet.GetProperty("escrow").GetDecimal().ShouldBe(0m);
        wallet.GetProperty("withdrawalHold").GetDecimal().ShouldBe(0m);
        (await CountAsync("SELECT count(*) FROM ledger_accounts")).ShouldBe(0);
    }

    [Fact]
    public async Task Wallet_ShowsBalances_AndTransactionsNewestFirst_WithVietnameseDescriptions()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        await Factory.CreditWalletAsync(student, 200_000m);
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        await CreateAsync(student, 100_000m);

        var token = _s.StudentToken(student);
        var wallet = await _s.SendOkAsync(HttpMethod.Get, "/api/wallet", token);
        wallet.GetProperty("available").GetDecimal().ShouldBe(100_000m);
        wallet.GetProperty("escrow").GetDecimal().ShouldBe(PaymentScenario.SessionAmount);
        wallet.GetProperty("withdrawalHold").GetDecimal().ShouldBe(100_000m);

        var page = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/wallet/transactions?page=1&pageSize=10",
            token
        );
        page.GetProperty("totalCount").GetInt32().ShouldBe(4);
        var items = page.GetProperty("items").EnumerateArray().ToList();
        // Mới nhất trước: yêu cầu rút (2 bút toán), nạp ví, thanh toán lịch.
        items[0].GetProperty("journalType").GetString().ShouldBe("WithdrawalRequest");
        items[1].GetProperty("journalType").GetString().ShouldBe("WithdrawalRequest");
        items[2].GetProperty("journalType").GetString().ShouldBe("DepositToWallet");
        items[3].GetProperty("journalType").GetString().ShouldBe("Deposit");
        items[3].GetProperty("bookingId").GetGuid().ShouldBe(booking);
        items[3].GetProperty("account").GetString().ShouldBe("Escrow");
        items[3].GetProperty("amount").GetDecimal().ShouldBe(PaymentScenario.SessionAmount);
        items[3]
            .GetProperty("description")
            .GetString()
            .ShouldBe("Thanh toán lịch học qua cổng thanh toán");
        var hold = items
            .Take(2)
            .Single(i => i.GetProperty("account").GetString() == "WithdrawalHold");
        hold.GetProperty("amount").GetDecimal().ShouldBe(100_000m);
        hold.GetProperty("balanceAfter").GetDecimal().ShouldBe(100_000m);
        hold.GetProperty("withdrawalId").GetGuid().ShouldNotBe(Guid.Empty);
        var available = items
            .Take(2)
            .Single(i => i.GetProperty("account").GetString() == "Available");
        available.GetProperty("amount").GetDecimal().ShouldBe(-100_000m);
        available.GetProperty("balanceAfter").GetDecimal().ShouldBe(100_000m);
        items.ShouldAllBe(i =>
            !string.IsNullOrWhiteSpace(i.GetProperty("description").GetString())
        );

        // Người khác không thấy bút toán của học viên này.
        var other = await _s.StudentAsync();
        (await _s.SendOkAsync(HttpMethod.Get, "/api/wallet/transactions", _s.StudentToken(other)))
            .GetProperty("totalCount")
            .GetInt32()
            .ShouldBe(0);
        await Factory.ShouldHaveConsistentLedgerAsync();
    }

    // ---------- Tạo yêu cầu ----------

    [Fact]
    public async Task Create_HoldsFunds_MasksAccount_AndDoesNotLogAccountNumber()
    {
        var student = await _s.StudentAsync();
        await Factory.CreditWalletAsync(student, 200_000m);
        Factory.Logs.Clear();

        using var response = await _s.SendAsync(
            HttpMethod.Post,
            "/api/withdrawals",
            _s.StudentToken(student),
            Body(150_000m)
        );
        var text = await PaymentScenario.TextAsync(response);
        response.StatusCode.ShouldBe(HttpStatusCode.Created, text);
        text.ShouldNotContain(BankAccount);
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        var dto = await Tutors.TutorApi.ReadAsync(response);
        dto.GetProperty("maskedBankAccount").GetString().ShouldBe(Masked);
        dto.GetProperty("status").GetString().ShouldBe("Requested");
        dto.GetProperty("amount").GetDecimal().ShouldBe(150_000m);
        dto.GetProperty("bankName").GetString().ShouldBe("Vietcombank");

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(student), 50_000m),
            (LedgerAccountKey.WithdrawalHold(student), 150_000m)
        );
        (await Factory.JournalCountAsync("WithdrawalRequest")).ShouldBe(1);

        var mine = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/withdrawals",
            _s.StudentToken(student)
        );
        mine.GetProperty("totalCount").GetInt32().ShouldBe(1);
        mine.GetProperty("items")[0].GetProperty("maskedBankAccount").GetString().ShouldBe(Masked);
        mine.ToString().ShouldNotContain(BankAccount);

        Factory
            .Logs.Events.Select(e =>
                e.RenderMessage(CultureInfo.InvariantCulture)
                + string.Join(' ', e.Properties.Values)
            )
            .ShouldAllBe(m => !m.Contains(BankAccount));
    }

    [Fact]
    public async Task Create_Validation_InsufficientFunds_BelowMinimum_BadAccount()
    {
        var student = await _s.StudentAsync();
        await Factory.CreditWalletAsync(student, 100_000m);
        var token = _s.StudentToken(student);

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, "/api/withdrawals", token, Body(100_001m)),
            HttpStatusCode.BadRequest,
            "wallet.insufficient_funds"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, "/api/withdrawals", token, Body(49_999m)),
            HttpStatusCode.BadRequest,
            "validation_failed"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, "/api/withdrawals", token, Body(50_000.5m)),
            HttpStatusCode.BadRequest
        );
        foreach (var account in new[] { "12345", "12345a789", new string('1', 21), "" })
        {
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(
                    HttpMethod.Post,
                    "/api/withdrawals",
                    token,
                    Body(50_000m, account: account)
                ),
                HttpStatusCode.BadRequest,
                "validation_failed"
            );
        }

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                "/api/withdrawals",
                token,
                Body(50_000m, bankName: " ")
            ),
            HttpStatusCode.BadRequest
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                "/api/withdrawals",
                token,
                Body(50_000m, holder: new string('A', 101))
            ),
            HttpStatusCode.BadRequest
        );

        (await CountAsync("SELECT count(*) FROM withdrawals")).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(student), 100_000m),
            (LedgerAccountKey.WithdrawalHold(student), 0m)
        );
    }

    [Fact]
    public async Task Create_WhilePending_Returns409()
    {
        var student = await _s.StudentAsync();
        await Factory.CreditWalletAsync(student, 200_000m);
        await CreateAsync(student, 50_000m);

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                "/api/withdrawals",
                _s.StudentToken(student),
                Body(50_000m)
            ),
            HttpStatusCode.Conflict,
            "withdrawal.already_pending"
        );
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(student), 150_000m),
            (LedgerAccountKey.WithdrawalHold(student), 50_000m)
        );
    }

    [Fact]
    public async Task Create_TwoInParallel_ExactlyOneSucceeds()
    {
        var student = await _s.StudentAsync();
        await Factory.CreditWalletAsync(student, 500_000m);
        var token = _s.StudentToken(student);

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 2)
                .Select(_ =>
                    _s.SendAsync(HttpMethod.Post, "/api/withdrawals", token, Body(100_000m))
                )
        );
        try
        {
            responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
            var loser = responses.Single(r => r.StatusCode != HttpStatusCode.Created);
            loser.StatusCode.ShouldBe(
                HttpStatusCode.Conflict,
                await PaymentScenario.TextAsync(loser)
            );
        }
        finally
        {
            foreach (var r in responses)
            {
                r.Dispose();
            }
        }

        (await CountAsync("SELECT count(*) FROM withdrawals")).ShouldBe(1);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(student), 400_000m),
            (LedgerAccountKey.WithdrawalHold(student), 100_000m)
        );
    }

    [Fact]
    public async Task Create_IsRateLimitedPerUser()
    {
        using var limited = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:WithdrawalCreate:PermitLimit", "2")
        );
        using var client = limited.CreateClient();
        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            _s.StudentToken(Guid.CreateVersion7())
        );

        for (var i = 0; i < 2; i++)
        {
            using var ok = await client.PostAsJsonAsync("/api/withdrawals", Body(1m), Ct);
            ok.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        using var rejected = await client.PostAsJsonAsync("/api/withdrawals", Body(1m), Ct);
        rejected.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    // ---------- Admin duyệt / từ chối, chủ huỷ ----------

    [Fact]
    public async Task Approve_TutorWithdrawal_MovesHoldToPayoutClearing_AndIsFinal()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);
        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await _s.ReleaseAsync()).ShouldBe(1);
        var tutorUser = _s.Tutor.UserId;

        var created = await _s.SendOkAsync(
            HttpMethod.Post,
            "/api/withdrawals",
            _s.TutorToken(),
            Body(200_000m),
            HttpStatusCode.Created
        );
        var id = created.GetProperty("id").GetGuid();

        var admin = await _s.AdminAsync();
        var adminToken = _s.AdminToken(admin);
        var list = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/admin/withdrawals?status=Requested&page=1&pageSize=10",
            adminToken
        );
        list.GetProperty("totalCount").GetInt32().ShouldBe(1);
        var item = list.GetProperty("items")[0];
        item.GetProperty("userId").GetGuid().ShouldBe(tutorUser);
        item.GetProperty("userName").GetString().ShouldBe("Gia sư Toán");
        item.GetProperty("userEmail").GetString().ShouldEndWith("@example.com");
        item.GetProperty("maskedBankAccount").GetString().ShouldBe(Masked);
        list.ToString().ShouldNotContain(BankAccount);

        var detail = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/admin/withdrawals/{id}",
            adminToken
        );
        detail.GetProperty("bankAccount").GetString().ShouldBe(BankAccount);
        detail
            .GetProperty("withdrawal")
            .GetProperty("maskedBankAccount")
            .GetString()
            .ShouldBe(Masked);

        var approved = await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/admin/withdrawals/{id}/approve",
            adminToken,
            new { reference = " FT26110500001 " }
        );
        approved.GetProperty("status").GetString().ShouldBe("Paid");
        approved.GetProperty("processedBy").GetGuid().ShouldBe(admin);
        approved.GetProperty("payoutReference").GetString().ShouldBe("FT26110500001");
        approved.ToString().ShouldNotContain(BankAccount);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(tutorUser), PaymentScenario.TutorShare - 200_000m),
            (LedgerAccountKey.WithdrawalHold(tutorUser), 0m),
            (LedgerAccountKey.PayoutClearing, 200_000m)
        );
        (await Factory.JournalCountAsync("WithdrawalPaid")).ShouldBe(1);

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, $"/api/admin/withdrawals/{id}/approve", adminToken),
            HttpStatusCode.Conflict,
            "withdrawal.invalid_status"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/admin/withdrawals/{id}/reject",
                adminToken,
                new { reason = "Muộn" }
            ),
            HttpStatusCode.Conflict,
            "withdrawal.invalid_status"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, $"/api/withdrawals/{id}/cancel", _s.TutorToken()),
            HttpStatusCode.Conflict,
            "withdrawal.invalid_status"
        );
        await Factory.ShouldHaveBalancesAsync((LedgerAccountKey.PayoutClearing, 200_000m));
        (await Factory.JournalCountAsync("WithdrawalPaid")).ShouldBe(1);

        // Đã xử lý ⇒ được tạo yêu cầu mới.
        await _s.SendOkAsync(
            HttpMethod.Post,
            "/api/withdrawals",
            _s.TutorToken(),
            Body(50_000m),
            HttpStatusCode.Created
        );
    }

    [Fact]
    public async Task Reject_ReturnsFundsToAvailable_RequiresReason_ThenFinal()
    {
        var student = await _s.StudentAsync();
        await Factory.CreditWalletAsync(student, 100_000m);
        var id = await CreateAsync(student, 80_000m);
        var adminToken = _s.AdminToken(await _s.AdminAsync());

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/admin/withdrawals/{id}/reject",
                adminToken,
                new { reason = "  " }
            ),
            HttpStatusCode.BadRequest
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/admin/withdrawals/{Guid.NewGuid()}/reject",
                adminToken,
                new { reason = "x" }
            ),
            HttpStatusCode.NotFound,
            "withdrawal.not_found"
        );

        var rejected = await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/admin/withdrawals/{id}/reject",
            adminToken,
            new { reason = "Sai tên chủ tài khoản" }
        );
        rejected.GetProperty("status").GetString().ShouldBe("Rejected");
        rejected.GetProperty("rejectionReason").GetString().ShouldBe("Sai tên chủ tài khoản");

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(student), 100_000m),
            (LedgerAccountKey.WithdrawalHold(student), 0m),
            (LedgerAccountKey.PayoutClearing, 0m)
        );
        (await Factory.JournalCountAsync("WithdrawalReturned")).ShouldBe(1);
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, $"/api/admin/withdrawals/{id}/approve", adminToken),
            HttpStatusCode.Conflict,
            "withdrawal.invalid_status"
        );
    }

    [Fact]
    public async Task Cancel_ByOwner_ReturnsFunds_OtherUser404_AndRolesEnforced()
    {
        var student = await _s.StudentAsync();
        await Factory.CreditWalletAsync(student, 100_000m);
        var id = await CreateAsync(student, 60_000m);

        var stranger = await _s.StudentAsync();
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/withdrawals/{id}/cancel",
                _s.StudentToken(stranger)
            ),
            HttpStatusCode.NotFound,
            "withdrawal.not_found"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, $"/api/withdrawals/{id}/cancel", _s.TutorToken()),
            HttpStatusCode.NotFound,
            "withdrawal.not_found"
        );
        (await _s.SendOkAsync(HttpMethod.Get, "/api/withdrawals", _s.StudentToken(stranger)))
            .GetProperty("totalCount")
            .GetInt32()
            .ShouldBe(0);

        // Học viên/gia sư không vào được API admin; admin không có ví.
        foreach (
            var (method, url) in new[]
            {
                (HttpMethod.Get, "/api/admin/withdrawals"),
                (HttpMethod.Get, $"/api/admin/withdrawals/{id}"),
                (HttpMethod.Post, $"/api/admin/withdrawals/{id}/approve"),
            }
        )
        {
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(method, url, _s.StudentToken(student), new { }),
                HttpStatusCode.Forbidden
            );
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(method, url, _s.TutorToken(), new { }),
                HttpStatusCode.Forbidden
            );
        }

        var adminToken = _s.AdminToken(await _s.AdminAsync());
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Get, "/api/wallet", adminToken),
            HttpStatusCode.Forbidden
        );

        var cancelled = await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/withdrawals/{id}/cancel",
            _s.StudentToken(student)
        );
        cancelled.GetProperty("status").GetString().ShouldBe("Cancelled");
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(student), 100_000m),
            (LedgerAccountKey.WithdrawalHold(student), 0m)
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/withdrawals/{id}/cancel",
                _s.StudentToken(student)
            ),
            HttpStatusCode.Conflict,
            "withdrawal.invalid_status"
        );
    }

    [Fact]
    public async Task ApproveAndCancel_InParallel_OnlyOneWins_LedgerConsistent()
    {
        var student = await _s.StudentAsync();
        await Factory.CreditWalletAsync(student, 100_000m);
        var id = await CreateAsync(student, 100_000m);
        var adminToken = _s.AdminToken(await _s.AdminAsync());

        var responses = await Task.WhenAll(
            _s.SendAsync(HttpMethod.Post, $"/api/admin/withdrawals/{id}/approve", adminToken),
            _s.SendAsync(HttpMethod.Post, $"/api/withdrawals/{id}/cancel", _s.StudentToken(student))
        );
        try
        {
            responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
            responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        }
        finally
        {
            foreach (var r in responses)
            {
                r.Dispose();
            }
        }

        (await Factory.BalanceAsync(LedgerAccountKey.WithdrawalHold(student))).ShouldBe(0m);
        (
            (await Factory.BalanceAsync(LedgerAccountKey.Available(student)))
            + (await Factory.BalanceAsync(LedgerAccountKey.PayoutClearing))
        ).ShouldBe(100_000m);
        await Factory.ShouldHaveConsistentLedgerAsync();
    }

    // ---------- Hỗ trợ ----------

    private static object Body(
        decimal amount,
        string account = BankAccount,
        string bankName = " Vietcombank ",
        string holder = "NGUYEN VAN A"
    ) =>
        new
        {
            amount,
            bankName,
            bankAccount = account,
            accountHolder = holder,
        };

    private async Task<Guid> CreateAsync(Guid student, decimal amount) =>
        (
            await _s.SendOkAsync(
                HttpMethod.Post,
                "/api/withdrawals",
                _s.StudentToken(student),
                Body(amount),
                HttpStatusCode.Created
            )
        )
            .GetProperty("id")
            .GetGuid();

    private async Task<long> CountAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }
}
