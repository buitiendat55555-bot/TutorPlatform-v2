using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Đối soát admin (GD3 Task 6, P13): danh sách giao dịch cổng, tổng hợp tài chính sau một bộ kịch bản thật (thanh toán
/// cổng, từ chối → hoàn, trả bằng ví, giải ngân, rút đã duyệt + đang chờ), kiểm tra toàn vẹn sổ cái — đạt trên dữ liệu
/// đúng và chỉ ra đúng tài khoản khi số dư bị sửa thẳng bằng SQL.
/// </summary>
public class FinanceReconciliationTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const decimal Amount = PaymentScenario.SessionAmount;

    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Fact]
    public async Task Summary_Payments_Integrity_AfterFullScenario()
    {
        var (studentA, studentB, bookingA, bookingB) = await RunScenarioAsync();
        var admin = _s.AdminToken(await _s.AdminAsync());

        var summary = await _s.SendOkAsync(HttpMethod.Get, "/api/admin/finance/summary", admin);
        summary.GetProperty("gatewayInflow").GetDecimal().ShouldBe(2 * Amount);
        summary.GetProperty("walletPayments").GetDecimal().ShouldBe(Amount);
        summary.GetProperty("escrowHeld").GetDecimal().ShouldBe(Amount);
        summary.GetProperty("releasedToTutors").GetDecimal().ShouldBe(PaymentScenario.TutorShare);
        summary.GetProperty("platformFees").GetDecimal().ShouldBe(PaymentScenario.Fee);
        summary.GetProperty("refunded").GetDecimal().ShouldBe(Amount);
        summary.GetProperty("withdrawn").GetDecimal().ShouldBe(100_000m);
        summary.GetProperty("pendingWithdrawals").GetDecimal().ShouldBe(50_000m);
        summary.GetProperty("pendingWithdrawalCount").GetInt32().ShouldBe(1);
        var today = Today();
        summary.GetProperty("to").GetString().ShouldBe(Iso(today));
        summary.GetProperty("from").GetString().ShouldBe(Iso(today.AddDays(-29)));

        // Khoảng ngày trong quá khứ: số theo khoảng = 0, số hiện tại giữ nguyên.
        var past = today.AddDays(-100);
        var old = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/admin/finance/summary?from={Iso(past)}&to={Iso(past.AddDays(10))}",
            admin
        );
        old.GetProperty("gatewayInflow").GetDecimal().ShouldBe(0m);
        old.GetProperty("releasedToTutors").GetDecimal().ShouldBe(0m);
        old.GetProperty("escrowHeld").GetDecimal().ShouldBe(Amount);
        old.GetProperty("pendingWithdrawals").GetDecimal().ShouldBe(50_000m);

        // Xu hướng theo ngày: cộng các ngày bằng đúng tổng hợp 30 ngày; có đủ 30 điểm.
        var trend = await _s.SendOkAsync(HttpMethod.Get, "/api/admin/finance/trend", admin);
        var days = trend.GetProperty("days").EnumerateArray().ToList();
        days.Count.ShouldBe(30);
        days[^1].GetProperty("date").GetString().ShouldBe(Iso(today));
        days.Sum(d => d.GetProperty("gatewayInflow").GetDecimal()).ShouldBe(2 * Amount);
        days.Sum(d => d.GetProperty("releasedToTutors").GetDecimal())
            .ShouldBe(PaymentScenario.TutorShare);
        days.Sum(d => d.GetProperty("platformFees").GetDecimal()).ShouldBe(PaymentScenario.Fee);
        (
            await _s.SendAsync(
                HttpMethod.Get,
                $"/api/admin/finance/trend?from={Iso(today.AddDays(-90))}&to={Iso(today)}",
                admin
            )
        ).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var integrity = await _s.SendOkAsync(HttpMethod.Get, "/api/admin/finance/integrity", admin);
        integrity.GetProperty("ok").GetBoolean().ShouldBeTrue(integrity.ToString());
        var checks = integrity.GetProperty("checks").EnumerateArray().ToList();
        checks.Count.ShouldBe(6);
        checks.ShouldAllBe(c => c.GetProperty("ok").GetBoolean());

        var payments = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/admin/payments?status=Succeeded&from={Iso(today.AddDays(-7))}&to={Iso(today)}&page=1&pageSize=10",
            admin
        );
        payments.GetProperty("totalCount").GetInt32().ShouldBe(2);
        var items = payments.GetProperty("items").EnumerateArray().ToList();
        items.Select(i => i.GetProperty("bookingId").GetGuid()).ShouldBe([bookingB, bookingA]);
        var first = items[1];
        first.GetProperty("studentId").GetGuid().ShouldBe(studentA);
        first.GetProperty("studentName").GetString().ShouldBe("Học viên A");
        first.GetProperty("tutorName").GetString().ShouldBe("Gia sư Toán");
        first.GetProperty("amount").GetDecimal().ShouldBe(Amount);
        first.GetProperty("providerTxnNo").GetString().ShouldBe("14000000");
        first.GetProperty("status").GetString().ShouldBe("Succeeded");
        first.GetProperty("txnRef").GetString().ShouldNotBeNullOrWhiteSpace();
        items[0].GetProperty("studentId").GetGuid().ShouldBe(studentB);

        (await _s.SendOkAsync(HttpMethod.Get, "/api/admin/payments?status=Failed", admin))
            .GetProperty("totalCount")
            .GetInt32()
            .ShouldBe(0);
        (
            await _s.SendOkAsync(
                HttpMethod.Get,
                $"/api/admin/payments?from={Iso(past)}&to={Iso(past)}",
                admin
            )
        )
            .GetProperty("totalCount")
            .GetInt32()
            .ShouldBe(0);

        await Factory.ShouldHaveConsistentLedgerAsync();
    }

    [Fact]
    public async Task Integrity_DetectsBalanceTamperedBySql_OnTheRightAccount()
    {
        var student = await _s.StudentAsync();
        await Factory.CreditWalletAsync(student, 200_000m);
        await _s.BookPaidAsync(student);
        var admin = _s.AdminToken(await _s.AdminAsync());
        (await IntegrityAsync(admin)).GetProperty("ok").GetBoolean().ShouldBeTrue();

        Guid accountId;
        await using (var connection = new NpgsqlConnection(Factory.ConnectionString))
        {
            await connection.OpenAsync(Ct);
            await using var command = new NpgsqlCommand(
                "UPDATE ledger_accounts SET balance = balance + 1000 "
                    + "WHERE owner_user_id = @owner AND type = 'Available' RETURNING id",
                connection
            );
            command.Parameters.AddWithValue("owner", student);
            accountId = (Guid)(await command.ExecuteScalarAsync(Ct))!;
        }

        var report = await IntegrityAsync(admin);
        report.GetProperty("ok").GetBoolean().ShouldBeFalse();
        var checks = report
            .GetProperty("checks")
            .EnumerateArray()
            .ToDictionary(c => c.GetProperty("name").GetString()!, c => c);
        checks["total_balance_zero"].GetProperty("ok").GetBoolean().ShouldBeFalse();
        checks["total_balance_zero"].GetProperty("detail").GetString()!.ShouldContain("1.000");
        var accountsCheck = checks["account_balances_match_entries"];
        accountsCheck.GetProperty("ok").GetBoolean().ShouldBeFalse();
        var detail = accountsCheck.GetProperty("detail").GetString()!;
        detail.ShouldContain(accountId.ToString());
        detail.ShouldStartWith("1 tài khoản");
        detail.ShouldContain("201.000");
        checks["journals_balanced"].GetProperty("ok").GetBoolean().ShouldBeTrue();
        checks["succeeded_payments_have_deposit"].GetProperty("ok").GetBoolean().ShouldBeTrue();
        checks["no_negative_user_accounts"].GetProperty("ok").GetBoolean().ShouldBeTrue();
        checks["escrow_matches_held_sessions"].GetProperty("ok").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task IntegrityFacts_ReadInOneReadOnlySnapshot_AndLeaveNoTransactionOpen()
    {
        var student = await _s.StudentAsync();
        await _s.BookPaidAsync(student);
        await using var scope = Factory.CreateScope();
        var services = scope.ServiceProvider;
        var db =
            services.GetRequiredService<TutorPlatform.Infrastructure.Persistence.AppDbContext>();

        var facts = await services
            .GetRequiredService<TutorPlatform.Application.Admin.Finance.IFinanceReadService>()
            .GetIntegrityFactsAsync(Ct);

        facts.TotalBalance.ShouldBe(0m);
        facts.MismatchedAccountCount.ShouldBe(0);
        facts.UnbalancedJournalCount.ShouldBe(0);
        facts.PaymentsWithoutDepositCount.ShouldBe(0);
        facts.EscrowBalance.ShouldBe(Amount);
        facts.HeldSessionAmount.ShouldBe(Amount);
        db.Database.CurrentTransaction.ShouldBeNull();
    }

    [Fact]
    public async Task Integrity_DetectsEmptyJournal_AndSucceededPaymentWithoutDeposit()
    {
        // Nhánh "không có nhóm" của GROUP BY + LEFT JOIN: journal không bút toán, payment thành công không còn journal nạp.
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        var emptyJournal = Guid.CreateVersion7();
        await using (var connection = new NpgsqlConnection(Factory.ConnectionString))
        {
            await connection.OpenAsync(Ct);
            await using var insert = new NpgsqlCommand(
                "INSERT INTO ledger_journals (id, type, created_at) VALUES (@id, 'Refund', now())",
                connection
            );
            insert.Parameters.AddWithValue("id", emptyJournal);
            (await insert.ExecuteNonQueryAsync(Ct)).ShouldBe(1);
            await using var detach = new NpgsqlCommand(
                "UPDATE ledger_journals SET payment_id = NULL WHERE booking_id = @b AND type = 'Deposit'",
                connection
            );
            detach.Parameters.AddWithValue("b", booking);
            (await detach.ExecuteNonQueryAsync(Ct)).ShouldBe(1);
        }

        var report = await IntegrityAsync(_s.AdminToken(await _s.AdminAsync()));

        var checks = report
            .GetProperty("checks")
            .EnumerateArray()
            .ToDictionary(c => c.GetProperty("name").GetString()!, c => c);
        checks["journals_balanced"].GetProperty("ok").GetBoolean().ShouldBeFalse();
        checks["journals_balanced"]
            .GetProperty("detail")
            .GetString()!
            .ShouldContain(emptyJournal.ToString());
        checks["succeeded_payments_have_deposit"].GetProperty("ok").GetBoolean().ShouldBeFalse();
        checks["account_balances_match_entries"].GetProperty("ok").GetBoolean().ShouldBeTrue();
        checks["total_balance_zero"].GetProperty("ok").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Integrity_DetectsEscrowNotMatchingHeldSessions()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await using (var connection = new NpgsqlConnection(Factory.ConnectionString))
        {
            await connection.OpenAsync(Ct);
            await using var command = new NpgsqlCommand(
                "UPDATE booking_sessions SET payout_status = 'Refunded' WHERE booking_id = @b",
                connection
            );
            command.Parameters.AddWithValue("b", booking);
            (await command.ExecuteNonQueryAsync(Ct)).ShouldBe(1);
        }

        var report = await IntegrityAsync(_s.AdminToken(await _s.AdminAsync()));

        report.GetProperty("ok").GetBoolean().ShouldBeFalse();
        var escrow = report
            .GetProperty("checks")
            .EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == "escrow_matches_held_sessions");
        escrow.GetProperty("ok").GetBoolean().ShouldBeFalse();
        escrow.GetProperty("detail").GetString()!.ShouldContain("300.000");
    }

    [Fact]
    public async Task Summary_And_Payments_RejectInvalidRanges()
    {
        var admin = _s.AdminToken(await _s.AdminAsync());
        var today = Today();

        foreach (
            var url in new[]
            {
                $"/api/admin/finance/summary?from={Iso(today)}&to={Iso(today.AddDays(-1))}",
                $"/api/admin/finance/summary?from={Iso(today.AddDays(-366))}&to={Iso(today)}",
                $"/api/admin/finance/summary?from={Iso(today.AddDays(1))}",
                $"/api/admin/payments?from={Iso(today)}&to={Iso(today.AddDays(-1))}",
            }
        )
        {
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(HttpMethod.Get, url, admin),
                HttpStatusCode.BadRequest,
                "validation_failed"
            );
        }

        var max = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/admin/finance/summary?from={Iso(today.AddDays(-365))}&to={Iso(today)}",
            admin
        );
        max.GetProperty("gatewayInflow").GetDecimal().ShouldBe(0m);
    }

    [Theory]
    [InlineData("/api/admin/payments")]
    [InlineData("/api/admin/finance/summary")]
    [InlineData("/api/admin/finance/integrity")]
    public async Task FinanceEndpoints_ForbiddenForStudentAndTutor_AndNoStore(string url)
    {
        var student = await _s.StudentAsync();
        foreach (var token in new[] { _s.StudentToken(student), _s.TutorToken() })
        {
            using var response = await _s.SendAsync(HttpMethod.Get, url, token);
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        }

        using var anonymous = await Factory.CreateClient().GetAsync(url, Ct);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---------- Hỗ trợ ----------

    /// <summary>
    /// A trả lịch qua cổng → gia sư xác nhận → hoàn thành → giải ngân; B trả qua cổng → gia sư từ chối (hoàn ví) → B
    /// dùng ví trả lịch khác (đang giữ); gia sư rút 100.000đ (admin duyệt) rồi rút 50.000đ (đang chờ).
    /// </summary>
    private async Task<(
        Guid StudentA,
        Guid StudentB,
        Guid BookingA,
        Guid BookingB
    )> RunScenarioAsync()
    {
        var studentA = await _s.StudentAsync("Học viên A");
        var studentB = await _s.StudentAsync("Học viên B");

        var bookingA = await _s.BookPaidAsync(studentA, _s.Start(0));
        await _s.ConfirmAsync(bookingA);
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        var bookingB = await _s.BookPaidAsync(studentB, _s.Start(1));
        await _s.RejectAsync(bookingB);
        await _s.BookPaidWithWalletAsync(studentB, _s.Start(2));

        await _s.CompleteSingleSessionAsync(bookingA);
        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await _s.ReleaseAsync()).ShouldBe(1);

        var tutorToken = _s.TutorToken();
        var paid = await _s.SendOkAsync(
            HttpMethod.Post,
            "/api/withdrawals",
            tutorToken,
            Withdrawal(100_000m),
            HttpStatusCode.Created
        );
        var admin = _s.AdminToken(await _s.AdminAsync());
        await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/admin/withdrawals/{paid.GetProperty("id").GetGuid()}/approve",
            admin
        );
        await _s.SendOkAsync(
            HttpMethod.Post,
            "/api/withdrawals",
            tutorToken,
            Withdrawal(50_000m),
            HttpStatusCode.Created
        );
        return (studentA, studentB, bookingA, bookingB);
    }

    private static object Withdrawal(decimal amount) =>
        new
        {
            amount,
            bankName = "Techcombank",
            bankAccount = "190312345678",
            accountHolder = "TRAN THI B",
        };

    private Task<JsonElement> IntegrityAsync(string admin) =>
        _s.SendOkAsync(HttpMethod.Get, "/api/admin/finance/integrity", admin);

    private DateOnly Today() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Factory.Time.GetUtcNow(), Vn).DateTime);

    private static string Iso(DateOnly date) =>
        date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
