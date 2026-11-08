using Microsoft.Extensions.Logging;

namespace TutorPlatform.Infrastructure.Realtime;

/// <summary>
/// Hàng đợi việc "sau commit" gắn với MỘT <c>AppDbContext</c> (tức một scope/unit of work). <see cref="PostCommitInterceptor"/>
/// chạy hàng đợi khi dữ liệu đã bền vững và bỏ nó khi giao dịch rollback/lưu lỗi. Mỗi việc chạy đúng một lần, theo thứ tự
/// xếp; lỗi của một việc chỉ ghi log, không chặn việc sau.
/// </summary>
public sealed partial class PostCommitActions
{
    private readonly Lock _lock = new();
    private List<Func<CancellationToken, Task>> _actions = [];

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _actions.Count;
            }
        }
    }

    public void Enqueue(Func<CancellationToken, Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        lock (_lock)
        {
            _actions.Add(action);
        }
    }

    /// <summary>Bỏ mọi việc đang chờ (dữ liệu tương ứng không được lưu).</summary>
    public void Discard()
    {
        lock (_lock)
        {
            _actions = [];
        }
    }

    /// <summary>Lấy hết việc đang chờ ra rồi chạy tuần tự.</summary>
    public async Task FlushAsync(ILogger logger, CancellationToken cancellationToken = default)
    {
        List<Func<CancellationToken, Task>> pending;
        lock (_lock)
        {
            if (_actions.Count == 0)
            {
                return;
            }

            pending = _actions;
            _actions = [];
        }

        foreach (var action in pending)
        {
            try
            {
                await action(cancellationToken);
            }
#pragma warning disable CA1031 // Dữ liệu đã commit: lỗi gửi realtime không được làm hỏng request.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogActionFailed(logger, ex.GetType().Name);
            }
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Việc sau commit (gửi realtime) lỗi: {ErrorType}"
    )]
    private static partial void LogActionFailed(ILogger logger, string errorType);
}
