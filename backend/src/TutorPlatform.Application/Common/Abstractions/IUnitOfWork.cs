using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>Chạy nhiều bước ghi dữ liệu trong một giao dịch CSDL.</summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Chạy <paramref name="operation"/> trong giao dịch: commit khi kết quả thành công, rollback khi kết quả lỗi
    /// hoặc có exception.
    /// </summary>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default
    )
        where TResult : IResultBase;
}
