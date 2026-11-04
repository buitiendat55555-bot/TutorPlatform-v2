using Microsoft.EntityFrameworkCore;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>Cấu hình provider dùng chung cho DI và test: Npgsql + pgvector + tên snake_case.</summary>
public static class AppDbContextOptions
{
    public static TBuilder Configure<TBuilder>(TBuilder builder, string connectionString)
        where TBuilder : DbContextOptionsBuilder
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder
            .UseNpgsql(connectionString, npgsql => npgsql.UseVector())
            .UseSnakeCaseNamingConvention();
        return builder;
    }
}
