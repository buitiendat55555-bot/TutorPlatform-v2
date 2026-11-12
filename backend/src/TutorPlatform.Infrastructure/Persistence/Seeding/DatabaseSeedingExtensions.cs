using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

public static partial class DatabaseSeedingExtensions
{
    /// <summary>
    /// Chạy seed theo cấu hình <see cref="SeedOptions"/>: danh mục (<c>Seed:ReferenceData</c>) rồi demo
    /// (<c>Seed:Demo</c>). Gọi SAU bước migrate. CSDL chưa có bảng → log Critical và ném exception để app dừng.
    /// </summary>
    public static async Task SeedDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default
    )
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var options = provider.GetRequiredService<IOptions<SeedOptions>>().Value;
        var logger = provider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(DatabaseSeedingExtensions).FullName!);

        try
        {
            if (options.ReferenceData)
            {
                await provider
                    .GetRequiredService<ReferenceDataSeeder>()
                    .SeedAsync(cancellationToken);
            }

            // Admin đầu tiên cho production (Seed:Demo=false); cần vai trò từ ReferenceData.
            if (options.ReferenceData)
            {
                await provider.GetRequiredService<AdminBootstrapSeeder>().SeedAsync();
            }

            if (options.Demo)
            {
                await provider.GetRequiredService<DemoSeeder>().SeedAsync(cancellationToken);
            }
        }
        catch (Exception ex) when (IsMissingTable(ex))
        {
            LogSchemaMissing(logger, ex);
            throw new InvalidOperationException(
                "Seed thất bại: CSDL chưa có bảng. Áp dụng migration trước khi chạy app.",
                ex
            );
        }
    }

    /// <summary>Lỗi 42P01 (undefined_table) của PostgreSQL, kể cả khi bị EF bọc trong exception khác.</summary>
    private static bool IsMissingTable(Exception? ex) =>
        ex switch
        {
            null => false,
            PostgresException { SqlState: PostgresErrorCodes.UndefinedTable } => true,
            _ => IsMissingTable(ex.InnerException),
        };

    [LoggerMessage(
        Level = LogLevel.Critical,
        Message = "Seed thất bại: CSDL chưa có bảng (chưa migrate). Bật Database:MigrateOnStartup=true hoặc áp dụng "
            + "migration ở bước triển khai (dotnet ef database update / migration bundle), rồi khởi động lại. App dừng."
    )]
    private static partial void LogSchemaMissing(ILogger logger, Exception exception);
}
