namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// Thực thi bất đồng bộ một <see cref="IQueryable{T}"/>. Application không tham chiếu EF Core nên không gọi
/// trực tiếp <c>ToListAsync</c>…; Infrastructure cài interface này bằng EF Core.
/// </summary>
public interface IQueryExecutor
{
    Task<List<T>> ToListAsync<T>(
        IQueryable<T> query,
        CancellationToken cancellationToken = default
    );

    Task<int> CountAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default);

    Task<T?> FirstOrDefaultAsync<T>(
        IQueryable<T> query,
        CancellationToken cancellationToken = default
    );

    Task<bool> AnyAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default);

    /// <summary>Tổng (SQL <c>SUM</c>, tập rỗng ⇒ 0).</summary>
    Task<long> SumAsync(IQueryable<long> query, CancellationToken cancellationToken = default);
}
