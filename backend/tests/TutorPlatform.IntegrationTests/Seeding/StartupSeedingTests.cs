using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Serilog.Events;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Seeding;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Seeding;

/// <summary>
/// Seed chạy lúc khởi động theo cấu hình (<c>Seed:ReferenceData</c>, <c>Seed:Demo</c>) và chốt chặn khi CSDL chưa
/// migrate — đi qua <c>Program.cs</c> thật thay vì gọi seeder trực tiếp.
/// </summary>
public class StartupSeedingTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string AdminPassword = "QuanTri-test-2026";
    private const string DemoPassword = "DemoTest-2026";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<int> SubjectCountAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Subjects.CountAsync(Ct);
    }

    [Fact]
    public async Task ReferenceDataFalse_StartupDoesNotSeedCatalog_DefaultDoes()
    {
        // ResetDatabaseAsync đã xoá danh mục môn học.
        (await SubjectCountAsync()).ShouldBe(0);

        await using (
            var noSeed = Factory.WithWebHostBuilder(b =>
                b.UseSetting("Seed:ReferenceData", "false")
            )
        )
        {
            using var client = noSeed.CreateClient();
            (await client.GetAsync("/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await SubjectCountAsync()).ShouldBe(0);

        await using (var seeded = Factory.WithWebHostBuilder(_ => { }))
        {
            using var client = seeded.CreateClient();
            (await client.GetAsync("/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await SubjectCountAsync()).ShouldBe(SeedData.Subjects.Count);
    }

    [Fact]
    public async Task DemoTrue_WithPasswords_StartupCreatesDemoAccounts_AdminCanLogIn()
    {
        await using var demo = Factory.WithWebHostBuilder(b =>
            b.UseSetting("Seed:Demo", "true")
                .UseSetting("Seed:AdminPassword", AdminPassword)
                .UseSetting("Seed:DemoPassword", DemoPassword)
        );
        var api = new AuthApi(Factory, demo.CreateClient());

        using var login = await api.LoginAsync(SeedOptions.DefaultAdminEmail, AdminPassword);

        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = await AuthApi.ReadJsonAsync(login);
        json.RootElement.GetProperty("user")
            .GetProperty("roles")
            .EnumerateArray()
            .Select(r => r.GetString())
            .ShouldBe(["Admin"]);
    }

    [Fact]
    public async Task DemoFalse_WithAdminPassword_BootstrapsAdmin_IdempotentAndNoDemoAccounts()
    {
        const string email = "boot-admin@example.com";
        for (var run = 0; run < 2; run++)
        {
            await using var boot = Factory.WithWebHostBuilder(b =>
                b.UseSetting("Seed:Demo", "false")
                    .UseSetting("Seed:AdminEmail", email)
                    .UseSetting("Seed:AdminPassword", AdminPassword)
            );
            var api = new AuthApi(Factory, boot.CreateClient());

            using var login = await api.LoginAsync(email, AdminPassword);

            login.StatusCode.ShouldBe(HttpStatusCode.OK);
            using var json = await AuthApi.ReadJsonAsync(login);
            json.RootElement.GetProperty("user")
                .GetProperty("roles")
                .EnumerateArray()
                .Select(r => r.GetString())
                .ShouldBe(["Admin"]);
        }

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.CountAsync(Ct)).ShouldBe(1);
        Factory.Logs.Events.ShouldNotContain(e => e.RenderMessage(null).Contains(AdminPassword));
    }

    [Fact]
    public async Task DemoFalse_WithoutAdminPassword_NoAdminCreated()
    {
        await using var boot = Factory.WithWebHostBuilder(b => b.UseSetting("Seed:Demo", "false"));
        using var client = boot.CreateClient();

        (await client.GetAsync("/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.CountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task DemoTrue_WithoutPasswords_StartupSucceeds_WithoutAccounts()
    {
        await using var demo = Factory.WithWebHostBuilder(b => b.UseSetting("Seed:Demo", "true"));
        using var client = demo.CreateClient();

        (await client.GetAsync("/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.CountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task DatabaseWithoutSchema_AndMigrateOff_StartupFailsLoudly()
    {
        var emptyDb = $"tutorplatform_empty_{Guid.NewGuid():N}";
        await using (var admin = new NpgsqlConnection(Factory.ConnectionString))
        {
            await admin.OpenAsync(Ct);
            await using var create = new NpgsqlCommand($"CREATE DATABASE \"{emptyDb}\"", admin);
            await create.ExecuteNonQueryAsync(Ct);
        }

        var emptyConnection = new NpgsqlConnectionStringBuilder(Factory.ConnectionString)
        {
            Database = emptyDb,
        }.ConnectionString;
        Factory.Logs.Clear();

        await using var broken = Factory.WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Default", emptyConnection)
                .UseSetting("Database:MigrateOnStartup", "false")
        );

        var ex = Should.Throw<InvalidOperationException>(() => broken.CreateClient());

        ex.InnerException.ShouldNotBeNull();
        Factory.Logs.Events.ShouldContain(e => e.Level == LogEventLevel.Fatal);
    }
}
