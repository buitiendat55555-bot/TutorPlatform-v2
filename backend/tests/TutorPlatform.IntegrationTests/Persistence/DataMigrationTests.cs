using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Persistence;

/// <summary>
/// Migration dữ liệu <c>LockPlatformFeeAndExpireUnpaidPending</c>: lịch <c>Pending</c> của GD2 chưa từng trả
/// (<c>paid_at</c> rỗng) ⇒ <c>Expired</c>, buổi còn chờ ⇒ <c>Cancelled</c> (nhả chỗ); lịch đã trả giữ nguyên. Chạy bằng
/// cách lùi CSDL test về migration trước rồi áp lại (luôn trả CSDL về bản mới nhất).
/// </summary>
public class DataMigrationTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string PreviousMigration = "20261105062957_AutoCompleteSessions";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Fact]
    public async Task UnpaidPendingFromPhase2_BecomesExpired_SessionsCancelled_PaidPendingUntouched()
    {
        var legacy = await _s.BookAsync(await _s.StudentAsync());
        var paid = await _s.BookPaidAsync(await _s.StudentAsync(), _s.Start(days: 1));
        // Mô phỏng lịch GD2: Pending nhưng chưa từng thanh toán.
        await ExecuteAsync(
            "UPDATE bookings SET status = 'Pending', paid_at = NULL WHERE id = @id",
            legacy
        );

        await using (var scope = Factory.CreateScope())
        {
            var migrator = scope
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .GetService<IMigrator>();
            try
            {
                await migrator.MigrateAsync(PreviousMigration, Ct);
                await migrator.MigrateAsync(cancellationToken: Ct);
            }
            finally
            {
                await migrator.MigrateAsync(cancellationToken: Ct);
            }
        }

        // Pool kết nối có thể giữ kiểu/OID cũ sau khi DDL đổi bảng.
        NpgsqlConnection.ClearAllPools();
        var expired = await _s.BookingAsync(legacy);
        expired.Status.ShouldBe(BookingStatus.Expired);
        expired.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
        var kept = await _s.BookingAsync(paid);
        kept.Status.ShouldBe(BookingStatus.Pending);
        kept.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Scheduled);
        kept.PlatformFeePercent.ShouldBeNull(); // cột vừa thêm lại: dữ liệu cũ dùng cấu hình hiện tại khi giải ngân
    }

    private async Task ExecuteAsync(string sql, Guid id)
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        (await command.ExecuteNonQueryAsync(Ct)).ShouldBe(1);
    }
}
