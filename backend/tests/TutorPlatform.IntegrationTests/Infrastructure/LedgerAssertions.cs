using System.Globalization;
using Npgsql;
using TutorPlatform.Application.Ledger;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Kiểm tra sổ cái trên CSDL thật, dùng chung cho các bộ test kịch bản tiền (GD3 Task 4, 6, 7):
/// <list type="bullet">
/// <item><see cref="ShouldHaveConsistentLedgerAsync"/> — bất biến: tổng số dư mọi tài khoản = 0; balance = tổng bút toán
/// và = balance_after của bút toán mới nhất; mỗi journal ≥ 2 bút toán, tổng 0; không tài khoản người dùng nào âm.</item>
/// <item><see cref="ShouldHaveBalancesAsync"/> — số dư từng tài khoản đúng kỳ vọng (tài khoản chưa tạo = 0) rồi kiểm
/// luôn bất biến.</item>
/// </list>
/// </summary>
public static class LedgerAssertions
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task ShouldHaveConsistentLedgerAsync(this ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        (
            await ScalarAsync<decimal>(
                factory,
                "SELECT COALESCE(SUM(balance), 0) FROM ledger_accounts"
            )
        ).ShouldBe(0m, "tổng số dư mọi tài khoản phải bằng 0");
        (
            await ScalarAsync<long>(
                factory,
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
                factory,
                """
                SELECT count(*) FROM (
                    SELECT j.id FROM ledger_journals j LEFT JOIN ledger_entries e ON e.journal_id = j.id
                    GROUP BY j.id HAVING COALESCE(SUM(e.amount), 0) <> 0 OR count(e.id) < 2
                ) unbalanced
                """
            )
        ).ShouldBe(0, "journal không cân bằng");
        (
            await ScalarAsync<long>(
                factory,
                "SELECT count(*) FROM ledger_accounts WHERE owner_user_id IS NOT NULL AND balance < 0"
            )
        ).ShouldBe(0, "tài khoản người dùng âm");
    }

    public static async Task ShouldHaveBalancesAsync(
        this ApiFactory factory,
        params (LedgerAccountKey Account, decimal Expected)[] expected
    )
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(expected);
        foreach (var (account, amount) in expected)
        {
            (await factory.BalanceAsync(account)).ShouldBe(
                amount,
                $"số dư {account.Type} của {account.OwnerUserId?.ToString() ?? "hệ thống"}"
            );
        }

        await factory.ShouldHaveConsistentLedgerAsync();
    }

    /// <summary>Số journal theo loại (tên enum lưu dạng chuỗi), tuỳ chọn lọc theo booking.</summary>
    public static async Task<long> JournalCountAsync(
        this ApiFactory factory,
        string type,
        Guid? bookingId = null
    )
    {
        ArgumentNullException.ThrowIfNull(factory);
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM ledger_journals WHERE type = @type AND (@booking::uuid IS NULL OR booking_id = @booking)",
            connection
        );
        command.Parameters.AddWithValue("type", type);
        command.Parameters.Add(
            new NpgsqlParameter("booking", NpgsqlTypes.NpgsqlDbType.Uuid)
            {
                Value = (object?)bookingId ?? DBNull.Value,
            }
        );
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }

    private static async Task<T> ScalarAsync<T>(ApiFactory factory, string sql)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)
            Convert.ChangeType(
                (await command.ExecuteScalarAsync(Ct))!,
                typeof(T),
                CultureInfo.InvariantCulture
            );
    }
}
