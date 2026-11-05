using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// Cài <see cref="IQueryExecutor"/> bằng các hàm async của EF Core. Query không đến từ EF (vd. danh sách
/// trong bộ nhớ ở unit test) thì chạy đồng bộ.
/// </summary>
public sealed class EfQueryExecutor : IQueryExecutor
{
    public Task<List<T>> ToListAsync<T>(
        IQueryable<T> query,
        CancellationToken cancellationToken = default
    ) =>
        IsEf(query)
            ? EntityFrameworkQueryableExtensions.ToListAsync(query, cancellationToken)
            : Task.FromResult(query.ToList());

    public Task<int> CountAsync<T>(
        IQueryable<T> query,
        CancellationToken cancellationToken = default
    ) =>
        IsEf(query)
            ? EntityFrameworkQueryableExtensions.CountAsync(query, cancellationToken)
            : Task.FromResult(query.Count());

    public Task<T?> FirstOrDefaultAsync<T>(
        IQueryable<T> query,
        CancellationToken cancellationToken = default
    ) =>
        IsEf(query)
            ? EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(query, cancellationToken)
            : Task.FromResult(query.FirstOrDefault());

    public Task<bool> AnyAsync<T>(
        IQueryable<T> query,
        CancellationToken cancellationToken = default
    ) =>
        IsEf(query)
            ? EntityFrameworkQueryableExtensions.AnyAsync(query, cancellationToken)
            : Task.FromResult(query.Any());

    public Task<long> SumAsync(
        IQueryable<long> query,
        CancellationToken cancellationToken = default
    ) =>
        IsEf(query)
            ? EntityFrameworkQueryableExtensions.SumAsync(query, cancellationToken)
            : Task.FromResult(query.Sum());

    private static bool IsEf<T>(IQueryable<T> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return query.Provider is IAsyncQueryProvider;
    }
}
