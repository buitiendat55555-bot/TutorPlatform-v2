using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Common.Jobs;

/// <summary>
/// Theo dõi phần tử lỗi của job nền trong bộ nhớ (singleton): một phần tử (booking/buổi) lỗi
/// <see cref="MaxConsecutiveFailures"/> lần liên tiếp bị tạm bỏ qua <see cref="Cooldown"/> để không chiếm chỗ trong lô
/// (lô sắp xếp ổn định nên phần tử lỗi đứng đầu sẽ bị chọn lại mãi, đẩy phần tử lành ra khỏi lô). Hết thời gian chờ thì
/// được thử lại; thành công xoá dấu vết. Chọn bộ nhớ thay vì cột CSDL cho đơn giản: khởi động lại là thử lại từ đầu,
/// nhiều instance mỗi bên tự đếm — chấp nhận được vì mọi bước đều idempotent (kiểm trạng thái + <c>xmin</c>).
/// </summary>
public sealed partial class JobFailureTracker(TimeProvider timeProvider)
{
    public const int MaxConsecutiveFailures = 3;

    public static readonly TimeSpan Cooldown = TimeSpan.FromHours(1);

    /// <summary>Giới hạn số phần tử bị bỏ qua mỗi job (danh sách đưa vào <c>NOT IN</c> của truy vấn lô).</summary>
    public const int MaxSkipped = 500;

    private readonly ConcurrentDictionary<(string Job, Guid Id), Failure> _failures = new();

    public void RecordFailure(string job, Guid id)
    {
        var now = timeProvider.GetUtcNow();
        _failures.AddOrUpdate(
            (job, id),
            _ => new Failure(1, now),
            (_, f) => new Failure(f.Count + 1, now)
        );
    }

    public void RecordSuccess(string job, Guid id) => _failures.TryRemove((job, id), out _);

    /// <summary>Số lần lỗi liên tiếp hiện tại (0 = chưa lỗi hoặc đã thành công).</summary>
    public int FailureCount(string job, Guid id) =>
        _failures.TryGetValue((job, id), out var f) ? f.Count : 0;

    /// <summary>Phần tử đang bị tạm bỏ qua của <paramref name="job"/> (lỗi ≥ ngưỡng, còn trong thời gian chờ).</summary>
    public IReadOnlyCollection<Guid> Skipped(string job)
    {
        var now = timeProvider.GetUtcNow();
        return _failures
            .Where(p =>
                p.Key.Job == job
                && p.Value.Count >= MaxConsecutiveFailures
                && p.Value.LastFailureAt + Cooldown > now
            )
            .OrderByDescending(p => p.Value.LastFailureAt)
            .Take(MaxSkipped)
            .Select(p => p.Key.Id)
            .ToList();
    }

    /// <summary>
    /// Xử lý từng phần tử của lô (mỗi phần tử tự mở giao dịch trong <paramref name="process"/>): lỗi nghiệp vụ
    /// (<see cref="Result{T}"/> thất bại) hay exception đều được log, ghi nhận và chạy tiếp phần tử sau — một phần tử lỗi
    /// không làm hỏng cả lô. Huỷ (tắt ứng dụng) thì dừng ngay. Trả về số phần tử <paramref name="process"/> báo
    /// <c>true</c> (đã xử lý).
    /// </summary>
    public async Task<int> ProcessAsync<TItem>(
        string job,
        IEnumerable<TItem> items,
        Func<TItem, Guid> idOf,
        Func<TItem, CancellationToken, Task<Result<bool>>> process,
        ILogger logger,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(idOf);
        ArgumentNullException.ThrowIfNull(process);
        ArgumentNullException.ThrowIfNull(logger);
        var done = 0;
        foreach (var item in items)
        {
            var id = idOf(item);
            try
            {
                var result = await process(item, cancellationToken);
                if (result.IsFailure)
                {
                    RecordFailure(job, id);
                    LogSkipped(logger, job, id, result.Error!.Code, FailureCount(job, id));
                    continue;
                }

                RecordSuccess(job, id);
                if (result.Value)
                {
                    done++;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                RecordFailure(job, id);
                LogFailed(logger, ex, job, id, FailureCount(job, id));
            }
        }

        return done;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Job {Job}: bỏ qua {ItemId} ({Code}, lỗi liên tiếp {Failures}); lần chạy sau sẽ thử lại"
    )]
    private static partial void LogSkipped(
        ILogger logger,
        string job,
        Guid itemId,
        string code,
        int failures
    );

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Job {Job}: lỗi khi xử lý {ItemId} (lỗi liên tiếp {Failures}); chạy tiếp phần tử sau"
    )]
    private static partial void LogFailed(
        ILogger logger,
        Exception exception,
        string job,
        Guid itemId,
        int failures
    );

    private sealed record Failure(int Count, DateTimeOffset LastFailureAt);
}
