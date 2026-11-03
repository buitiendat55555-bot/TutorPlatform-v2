using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Respawn;
using Respawn.Graph;
using TutorPlatform.Api.Endpoints;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Host API cho test tích hợp, nối vào container của <see cref="PostgresFixture"/>; môi trường <c>Testing</c>,
/// migrate khi khởi động. Dùng chung trong collection <see cref="DatabaseTestGroup"/>.
/// </summary>
public sealed class ApiFactory(PostgresFixture postgres)
    : WebApplicationFactory<Program>,
        IAsyncLifetime
{
    private Respawner? _respawner;

    public string ConnectionString => postgres.ConnectionString;

    public async ValueTask InitializeAsync()
    {
        // Tạo server (chạy migrate) trước khi Respawn đọc danh sách bảng.
        _ = Server;

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(
            connection,
            new RespawnerOptions
            {
                DbAdapter = DbAdapter.Postgres,
                SchemasToInclude = ["public"],
                TablesToIgnore = [new Table("__EFMigrationsHistory")],
            }
        );
    }

    /// <summary>Xoá dữ liệu mọi bảng (trừ lịch sử migration) — gọi đầu mỗi test có ghi dữ liệu.</summary>
    public async Task ResetDatabaseAsync()
    {
        if (_respawner is null)
        {
            throw new InvalidOperationException("ApiFactory chưa được khởi tạo.");
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
    }

    /// <summary>Mở scope DI để lấy <see cref="AppDbContext"/> hay dịch vụ khác trong test.</summary>
    public AsyncServiceScope CreateScope() => Services.CreateAsyncScope();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.ConfigureTestServices(services =>
            services.AddSingleton<IEndpointGroup, TestEndpoints>()
        );
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
