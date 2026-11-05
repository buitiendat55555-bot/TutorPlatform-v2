using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>Giao dịch CSDL qua <see cref="AppDbContext"/> (UserManager dùng chung DbContext scoped nên cũng nằm trong giao dịch).</summary>
public sealed class EfUnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default
    )
        where TResult : IResultBase
    {
        ArgumentNullException.ThrowIfNull(operation);

        // Đã ở trong giao dịch của lời gọi ngoài → chạy luôn, để lời gọi ngoài quyết định commit.
        if (dbContext.Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(
            async ct =>
            {
                await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                TResult result;
                try
                {
                    result = await operation(ct);
                }
                catch
                {
                    // Giao dịch rollback khi dispose; bỏ thay đổi dở trong DbContext để lời gọi sau trên cùng scope (vd.
                    // phần tử kế tiếp của job nền) không lưu nhầm chúng — kể cả sự kiện realtime đang chờ commit.
                    dbContext.ChangeTracker.Clear();
                    dbContext.PostCommit.Discard();
                    throw;
                }

                if (result.IsSuccess)
                {
                    await transaction.CommitAsync(ct);
                }
                else
                {
                    await transaction.RollbackAsync(ct);
                    dbContext.ChangeTracker.Clear();
                    dbContext.PostCommit.Discard();
                }

                return result;
            },
            cancellationToken
        );
    }
}
