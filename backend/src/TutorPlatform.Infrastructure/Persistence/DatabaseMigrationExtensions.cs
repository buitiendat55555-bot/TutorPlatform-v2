using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace TutorPlatform.Infrastructure.Persistence;

public static class DatabaseMigrationExtensions
{
    /// <summary>Áp dụng các migration còn thiếu (gọi lúc khởi động khi <c>Database:MigrateOnStartup=true</c>).</summary>
    public static async Task MigrateDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default
    )
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
