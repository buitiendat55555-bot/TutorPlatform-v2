using System.Collections.Concurrent;

namespace TutorPlatform.Application.QuizBattle;

/// <summary>
/// Giới hạn thao tác hub của Quiz Battle theo người dùng (singleton): cửa sổ cố định
/// <see cref="QuizBattleSettings.ActionsPerWindow"/> thao tác mỗi <see cref="QuizBattleSettings.ActionWindow"/>, dùng
/// chung cho <c>JoinMatch</c>, <c>Ready</c>, <c>SubmitAnswer</c> — mở nhiều kết nối không nhân hạn mức.
/// </summary>
public sealed class QuizBattleRateLimiter(QuizBattleSettings settings, TimeProvider time)
{
    private const int CompactThreshold = 10_000;

    private readonly ConcurrentDictionary<Guid, Window> _windows = new();

    public bool TryAcquire(Guid userId)
    {
        var now = time.GetUtcNow();
        if (_windows.Count > CompactThreshold)
        {
            foreach (var (key, w) in _windows)
            {
                if (now - w.Start >= settings.ActionWindow)
                {
                    _windows.TryRemove(key, out _);
                }
            }
        }

        var window = _windows.GetOrAdd(userId, _ => new Window());
        lock (window)
        {
            if (window.Count == 0 || now - window.Start >= settings.ActionWindow)
            {
                window.Start = now;
                window.Count = 0;
            }

            if (window.Count >= settings.ActionsPerWindow)
            {
                return false;
            }

            window.Count++;
            return true;
        }
    }

    private sealed class Window
    {
        public DateTimeOffset Start { get; set; }

        public int Count { get; set; }
    }
}
