using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>
/// Nối <see cref="PostCommitActions"/> của <see cref="AppDbContext"/> với vòng đời giao dịch (R2 "lưu trước, phát sau"):
/// <list type="bullet">
/// <item>giao dịch commit (giao dịch tường minh của <c>EfUnitOfWork</c> hay giao dịch ngầm của SaveChanges) ⇒ chạy hàng
/// đợi;</item>
/// <item>SaveChanges thành công khi không có giao dịch tường minh ⇒ chạy hàng đợi (EF có thể lưu một lệnh mà không mở
/// giao dịch); trong giao dịch tường minh thì chờ commit;</item>
/// <item>rollback, commit lỗi, SaveChanges lỗi ngoài giao dịch ⇒ bỏ hàng đợi.</item>
/// </list>
/// Exception trong giao dịch (giao dịch bị dispose mà không rollback tường minh) do <c>EfUnitOfWork</c> bỏ hàng đợi.
/// </summary>
public sealed partial class PostCommitInterceptor(ILogger<PostCommitInterceptor> logger)
    : DbTransactionInterceptor,
        ISaveChangesInterceptor
{
    public override void TransactionCommitted(
        DbTransaction transaction,
        TransactionEndEventData eventData
    )
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Flush(eventData.Context);
    }

    public override async Task TransactionCommittedAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(eventData);
        await FlushAsync(eventData.Context);
    }

    public override void TransactionRolledBack(
        DbTransaction transaction,
        TransactionEndEventData eventData
    )
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Discard(eventData.Context);
    }

    public override Task TransactionRolledBackAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Discard(eventData.Context);
        return Task.CompletedTask;
    }

    public override void TransactionFailed(
        DbTransaction transaction,
        TransactionErrorEventData eventData
    )
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Discard(eventData.Context);
    }

    public override Task TransactionFailedAsync(
        DbTransaction transaction,
        TransactionErrorEventData eventData,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Discard(eventData.Context);
        return Task.CompletedTask;
    }

    public int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context?.Database.CurrentTransaction is null)
        {
            Flush(eventData.Context);
        }

        return result;
    }

    public async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context?.Database.CurrentTransaction is null)
        {
            await FlushAsync(eventData.Context);
        }

        return result;
    }

    public void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        DiscardOutsideTransaction(eventData.Context);
    }

    public Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(eventData);
        DiscardOutsideTransaction(eventData.Context);
        return Task.CompletedTask;
    }

    // Lưu lỗi trong giao dịch tường minh: để kết quả giao dịch (rollback/commit) quyết định.
    private static void DiscardOutsideTransaction(DbContext? context)
    {
        if (context?.Database.CurrentTransaction is null)
        {
            Discard(context);
        }
    }

    private static void Discard(DbContext? context) =>
        (context as AppDbContext)?.PostCommit.Discard();

    // Gửi không theo token của request: request bị huỷ sau commit vẫn phải báo cho người nhận.
    private Task FlushAsync(DbContext? context) =>
        context is AppDbContext db ? db.PostCommit.FlushAsync(logger) : Task.CompletedTask;

    // Nhánh đồng bộ (SaveChanges/Commit không async): hiện mã sản phẩm không dùng (L4). Nếu có việc chờ thì ghi cảnh báo và
    // chạy trên thread pool để không treo vì SynchronizationContext của người gọi.
    private void Flush(DbContext? context)
    {
        if (context is not AppDbContext { PostCommit.Count: > 0 } db)
        {
            return;
        }

        LogSyncFlush(logger, db.PostCommit.Count);
        Task.Run(() => db.PostCommit.FlushAsync(logger)).GetAwaiter().GetResult();
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Commit/SaveChanges đồng bộ với {Count} việc sau commit: nên dùng bản async (chặn thread)"
    )]
    private static partial void LogSyncFlush(ILogger logger, int count);
}
