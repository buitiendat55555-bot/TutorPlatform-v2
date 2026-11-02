namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// Cổng truy cập dữ liệu cho use case. Chỉ lộ <see cref="IQueryable{T}"/> theo từng tập entity (bổ sung khi
/// có entity), thêm/xoá và lưu — không lộ kiểu của EF Core. Truy vấn async đi qua <see cref="IQueryExecutor"/>.
/// </summary>
public interface IAppDbContext
{
    void Add<TEntity>(TEntity entity)
        where TEntity : class;

    void Remove<TEntity>(TEntity entity)
        where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
