using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ledger;

/// <summary>
/// <see cref="ILedgerService"/> trên PostgreSQL thật (P2, P12): tạo tài khoản lười an toàn đồng thời, khoá theo thứ tự
/// id (không deadlock khi chuyển chéo song song), không bao giờ âm, và bất biến sổ cái (tổng mọi tài khoản = 0,
/// balance = tổng bút toán, mỗi journal cân bằng) sau chuỗi thao tác ngẫu nhiên có seed cố định.
/// </summary>
public class LedgerServiceTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Post_CreatesAccountsLazily_AppliesBalances_AndWritesEntries()
    {
        var student = await UserAsync();

        var result = await PostAsync(
            JournalType.Deposit,
            [
                new(LedgerAccountKey.GatewayClearing, -300_000m),
                new(LedgerAccountKey.Escrow(student), 300_000m),
            ]
        );

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        (await BalanceAsync(LedgerAccountKey.Escrow(student))).ShouldBe(300_000m);
        (await BalanceAsync(LedgerAccountKey.GatewayClearing)).ShouldBe(-300_000m);
        (await BalanceAsync(LedgerAccountKey.Available(student))).ShouldBe(0m);

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var journal = await db
            .Journals.AsNoTracking()
            .Include(j => j.Entries)
            .SingleAsync(j => j.Id == result.Value, Ct);
        journal.Type.ShouldBe(JournalType.Deposit);
        journal.Entries.Count.ShouldBe(2);
        (await db.LedgerAccounts.CountAsync(Ct)).ShouldBe(2);
        await AssertInvariantsAsync();
    }

    [Fact]
    public async Task Post_InsufficientFunds_ReturnsWalletError_AndWritesNothing()
    {
        var student = await UserAsync();
        await DepositAsync(student, 100_000m);

        var result = await PostAsync(
            JournalType.Refund,
            [
                new(LedgerAccountKey.Escrow(student), -100_001m),
                new(LedgerAccountKey.Available(student), 100_001m),
            ]
        );

        result.Error.ShouldNotBeNull();
        result.Error.Code.ShouldBe("wallet.insufficient_funds");
        result.Error.Type.ShouldBe(ErrorType.Validation);
        (await BalanceAsync(LedgerAccountKey.Escrow(student))).ShouldBe(100_000m);
        (await ScalarAsync<long>("SELECT count(*) FROM ledger_journals")).ShouldBe(1);
        await AssertInvariantsAsync();
    }

    [Fact]
    public async Task Post_OutsideTransaction_Throws()
    {
        var student = await UserAsync();
        await using var scope = Factory.CreateScope();
        var ledger = scope.ServiceProvider.GetRequiredService<ILedgerService>();

        await Should.ThrowAsync<InvalidOperationException>(() =>
            ledger.PostAsync(
                JournalType.Deposit,
                [
                    new(LedgerAccountKey.GatewayClearing, -1m),
                    new(LedgerAccountKey.Escrow(student), 1m),
                ],
                cancellationToken: Ct
            )
        );
    }

    [Fact]
    public async Task Post_Unbalanced_ThrowsDomainException_AndOuterTransactionRollsBack()
    {
        var student = await UserAsync();

        await Should.ThrowAsync<DomainException>(() =>
            PostAsync(
                JournalType.Deposit,
                [
                    new(LedgerAccountKey.GatewayClearing, -100m),
                    new(LedgerAccountKey.Escrow(student), 99m),
                ]
            )
        );

        (await ScalarAsync<long>("SELECT count(*) FROM ledger_journals")).ShouldBe(0);
    }

    [Fact]
    public async Task Database_RejectsNegativeUserBalance_AndDuplicateSystemAccount()
    {
        var student = await UserAsync();
        await DepositAsync(student, 1_000m);

        var negative = await Should.ThrowAsync<PostgresException>(() =>
            ExecuteAsync(
                $"UPDATE ledger_accounts SET balance = -1 WHERE owner_user_id = '{student}'"
            )
        );
        negative.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);

        // NULLS NOT DISTINCT: tài khoản hệ thống (chủ null) cũng duy nhất theo loại.
        var duplicate = await Should.ThrowAsync<PostgresException>(() =>
            ExecuteAsync(
                $"INSERT INTO ledger_accounts (id, owner_user_id, type, balance) "
                    + $"VALUES ('{Guid.CreateVersion7()}', NULL, 'GatewayClearing', 0)"
            )
        );
        duplicate.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
    }

    [Fact]
    public async Task ParallelFirstUse_CreatesEachAccountOnce()
    {
        var students = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            students.Add(await UserAsync());
        }

        // 24 giao dịch song song, lần đầu dùng GatewayClearing + Escrow của 3 học viên (chưa có tài khoản nào).
        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 24)
                .Select(i =>
                    Task.Run(() =>
                        PostAsync(
                            JournalType.Deposit,
                            [
                                new(LedgerAccountKey.GatewayClearing, -10_000m),
                                new(LedgerAccountKey.Escrow(students[i % 3]), 10_000m),
                            ]
                        )
                    )
                )
        );

        results.ShouldAllBe(r => r.IsSuccess);
        (await ScalarAsync<long>("SELECT count(*) FROM ledger_accounts")).ShouldBe(4);
        foreach (var student in students)
        {
            (await BalanceAsync(LedgerAccountKey.Escrow(student))).ShouldBe(80_000m);
        }

        await AssertInvariantsAsync();
    }

    [Fact]
    public async Task ParallelDrain_NeverOverspends()
    {
        var student = await UserAsync();
        await DepositToAvailableAsync(student, 1_000_000m);

        // 20 lệnh song song mỗi lệnh rút 100.000 từ số dư 1.000.000 ⇒ đúng 10 thành công.
        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 20)
                .Select(_ =>
                    Task.Run(() =>
                        PostAsync(
                            JournalType.WithdrawalRequest,
                            [
                                new(LedgerAccountKey.Available(student), -100_000m),
                                new(LedgerAccountKey.WithdrawalHold(student), 100_000m),
                            ]
                        )
                    )
                )
        );

        results.Count(r => r.IsSuccess).ShouldBe(10);
        results
            .Where(r => r.IsFailure)
            .ShouldAllBe(r => r.Error!.Code == "wallet.insufficient_funds");
        (await BalanceAsync(LedgerAccountKey.Available(student))).ShouldBe(0m);
        (await BalanceAsync(LedgerAccountKey.WithdrawalHold(student))).ShouldBe(1_000_000m);
        await AssertInvariantsAsync();
    }

    [Fact]
    public async Task ParallelCrossTransfers_AToB_AndBToA_NoDeadlock_NoNegative_TotalPreserved()
    {
        var a = await UserAsync();
        var b = await UserAsync();
        await DepositToAvailableAsync(a, 500_000m);
        await DepositToAvailableAsync(b, 500_000m);
        var random = new Random(20261105);
        var transfers = Enumerable
            .Range(0, 60)
            .Select(i =>
                (
                    From: i % 2 == 0 ? a : b,
                    To: i % 2 == 0 ? b : a,
                    Amount: random.Next(1, 40) * 10_000m
                )
            )
            .ToList();

        // Chiều ngược nhau xen kẽ: không khoá theo thứ tự cố định thì PostgreSQL huỷ bằng deadlock 40P01.
        var results = await Task.WhenAll(
            transfers.Select(t =>
                Task.Run(() =>
                    PostAsync(
                        JournalType.WalletPayment,
                        [
                            new(LedgerAccountKey.Available(t.From), -t.Amount),
                            new(LedgerAccountKey.Available(t.To), t.Amount),
                        ]
                    )
                )
            )
        );

        results
            .Where(r => r.IsFailure)
            .ShouldAllBe(r => r.Error!.Code == "wallet.insufficient_funds");
        results.Count(r => r.IsSuccess).ShouldBeGreaterThan(0);
        var balanceA = await BalanceAsync(LedgerAccountKey.Available(a));
        var balanceB = await BalanceAsync(LedgerAccountKey.Available(b));
        balanceA.ShouldBeGreaterThanOrEqualTo(0m);
        balanceB.ShouldBeGreaterThanOrEqualTo(0m);
        (balanceA + balanceB).ShouldBe(1_000_000m);
        await AssertInvariantsAsync();
    }

    [Fact]
    public async Task HundredRandomOperations_FixedSeed_KeepAllInvariants()
    {
        var students = new List<Guid>();
        var tutors = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            students.Add(await UserAsync());
            tutors.Add(await UserAsync("Tutor"));
        }

        var random = new Random(42);
        var succeeded = 0;
        var insufficient = 0;
        for (var step = 0; step < 100; step++)
        {
            var student = students[random.Next(students.Count)];
            var tutor = tutors[random.Next(tutors.Count)];
            var amount = random.Next(1, 50) * 10_000m;
            var fee = Math.Round(amount * 10m / 100m, 0, MidpointRounding.AwayFromZero);
            var holder = random.Next(2) == 0 ? student : tutor;
            var op = random.Next(7);
            LedgerLine[] lines = op switch
            {
                0 =>
                [
                    new(LedgerAccountKey.GatewayClearing, -amount),
                    new(LedgerAccountKey.Escrow(student), amount),
                ],
                1 =>
                [
                    new(LedgerAccountKey.Escrow(student), -amount),
                    new(LedgerAccountKey.Available(student), amount),
                ],
                2 =>
                [
                    new(LedgerAccountKey.Available(student), -amount),
                    new(LedgerAccountKey.Escrow(student), amount),
                ],
                3 =>
                [
                    new(LedgerAccountKey.Escrow(student), -amount),
                    new(LedgerAccountKey.Available(tutor), amount - fee),
                    new(LedgerAccountKey.PlatformRevenue, fee),
                ],
                4 =>
                [
                    new(LedgerAccountKey.Available(holder), -amount),
                    new(LedgerAccountKey.WithdrawalHold(holder), amount),
                ],
                5 =>
                [
                    new(LedgerAccountKey.WithdrawalHold(holder), -amount),
                    new(LedgerAccountKey.PayoutClearing, amount),
                ],
                _ =>
                [
                    new(LedgerAccountKey.GatewayClearing, -amount),
                    new(LedgerAccountKey.Available(student), amount),
                ],
            };
            JournalType[] types =
            [
                JournalType.Deposit,
                JournalType.Refund,
                JournalType.WalletPayment,
                JournalType.Release,
                JournalType.WithdrawalRequest,
                JournalType.WithdrawalPaid,
                JournalType.DepositToWallet,
            ];
            var type = types[op];

            var result = await PostAsync(type, lines);
            if (result.IsSuccess)
            {
                succeeded++;
            }
            else
            {
                result.Error!.Code.ShouldBe("wallet.insufficient_funds");
                insufficient++;
            }

            await AssertInvariantsAsync();
        }

        // Seed cố định ⇒ chuỗi thao tác có cả thành công lẫn bị chặn vì thiếu tiền.
        succeeded.ShouldBeGreaterThan(20);
        insufficient.ShouldBeGreaterThan(0);
    }

    // ---------- Hỗ trợ ----------

    /// <summary>
    /// Bất biến sổ cái: tổng số dư mọi tài khoản = 0; balance = tổng bút toán và = balance_after của bút toán mới nhất;
    /// mỗi journal ≥ 2 bút toán và tổng 0; không tài khoản người dùng nào âm.
    /// </summary>
    private async Task AssertInvariantsAsync()
    {
        (
            await ScalarAsync<decimal>("SELECT COALESCE(SUM(balance), 0) FROM ledger_accounts")
        ).ShouldBe(0m);
        (
            await ScalarAsync<long>(
                """
                SELECT count(*) FROM ledger_accounts a
                WHERE a.balance <> COALESCE((SELECT SUM(e.amount) FROM ledger_entries e WHERE e.account_id = a.id), 0)
                   OR a.balance <> COALESCE((SELECT e.balance_after FROM ledger_entries e
                                             WHERE e.account_id = a.id ORDER BY e.id DESC LIMIT 1), 0)
                """
            )
        ).ShouldBe(0, "balance khác tổng bút toán");
        (
            await ScalarAsync<long>(
                """
                SELECT count(*) FROM (
                    SELECT journal_id FROM ledger_entries GROUP BY journal_id
                    HAVING SUM(amount) <> 0 OR count(*) < 2
                ) unbalanced
                """
            )
        ).ShouldBe(0, "journal không cân bằng");
        (
            await ScalarAsync<long>(
                "SELECT count(*) FROM ledger_accounts WHERE owner_user_id IS NOT NULL AND balance < 0"
            )
        ).ShouldBe(0);
    }

    private async Task<Result<Guid>> PostAsync(
        JournalType type,
        IReadOnlyCollection<LedgerLine> lines
    )
    {
        await using var scope = Factory.CreateScope();
        var services = scope.ServiceProvider;
        var ledger = services.GetRequiredService<ILedgerService>();
        Result<Guid>? posted = null;
        await services
            .GetRequiredService<IUnitOfWork>()
            .ExecuteInTransactionAsync(
                async ct =>
                {
                    posted = await ledger.PostAsync(type, lines, cancellationToken: ct);
                    return posted.IsSuccess ? Result.Success() : Result.Failure(posted.Error);
                },
                Ct
            );
        return posted!;
    }

    private async Task DepositAsync(Guid student, decimal amount) =>
        (
            await PostAsync(
                JournalType.Deposit,
                [
                    new(LedgerAccountKey.GatewayClearing, -amount),
                    new(LedgerAccountKey.Escrow(student), amount),
                ]
            )
        ).IsSuccess.ShouldBeTrue();

    private async Task DepositToAvailableAsync(Guid user, decimal amount) =>
        (
            await PostAsync(
                JournalType.DepositToWallet,
                [
                    new(LedgerAccountKey.GatewayClearing, -amount),
                    new(LedgerAccountKey.Available(user), amount),
                ]
            )
        ).IsSuccess.ShouldBeTrue();

    private async Task<decimal> BalanceAsync(LedgerAccountKey key)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<ILedgerService>()
            .GetBalanceAsync(key, Ct);
    }

    private Task<Guid> UserAsync(string role = "Student") =>
        Factory.CreateUserAsync($"u-{Guid.NewGuid():N}@example.com", role);

    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)
            Convert.ChangeType(
                (await command.ExecuteScalarAsync(Ct))!,
                typeof(T),
                System.Globalization.CultureInfo.InvariantCulture
            );
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }
}
