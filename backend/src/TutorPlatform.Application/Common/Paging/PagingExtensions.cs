using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Application.Common.Paging;

public static class PagingExtensions
{
    /// <summary>Đếm tổng rồi lấy một trang của <paramref name="query"/> (query nên đã có <c>OrderBy</c>).</summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        PageRequest page,
        IQueryExecutor executor,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(executor);

        var total = await executor.CountAsync(query, cancellationToken);
        var items =
            total == 0
                ? []
                : await executor.ToListAsync(
                    query.Skip(page.Skip).Take(page.PageSize),
                    cancellationToken
                );

        return new PagedResult<T>(items, page.Page, page.PageSize, total);
    }
}
