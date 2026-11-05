using Microsoft.EntityFrameworkCore;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// Cấu hình provider dùng chung cho DI và test: Npgsql + pgvector + tên snake_case + dịch
/// <see cref="Application.Common.Querying.TextSearch.ILike"/> sang <c>ILIKE</c>.
/// </summary>
public static class AppDbContextOptions
{
    public static TBuilder Configure<TBuilder>(TBuilder builder, string connectionString)
        where TBuilder : DbContextOptionsBuilder
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder
            .UseNpgsql(connectionString, npgsql => npgsql.UseVector())
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(TextSearchQueryInterceptor.Instance);
        return builder;
    }
}
