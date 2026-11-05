namespace TutorPlatform.Application.Chat;

/// <summary>
/// Giới hạn gửi tin theo người dùng (R6) trong bộ nhớ (singleton): cửa sổ trượt <see cref="ChatSettings.MessageWindow"/>,
/// tối đa <see cref="ChatSettings.MessagePermitLimit"/> tin. Dùng <see cref="TimeProvider"/> (test tiến giờ được). Đủ cho
/// một instance (như presence — R7); nhiều instance cần kho dùng chung (backlog).
/// </summary>
public sealed class ChatMessageRateLimiter(ChatSettings settings, TimeProvider timeProvider)
{
    /// <summary>Số người dùng được giữ trước khi dọn các mục đã hết cửa sổ (chặn rò bộ nhớ).</summary>
    private const int CompactThreshold = 10_000;

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Queue<DateTimeOffset>> _sent = [];

    /// <summary>Ghi nhận một lần gửi; <c>false</c> khi người dùng đã dùng hết hạn mức trong cửa sổ hiện tại.</summary>
    public bool TryAcquire(Guid userId)
    {
        var now = timeProvider.GetUtcNow();
        var windowStart = now - settings.MessageWindow;
        lock (_lock)
        {
            if (_sent.Count > CompactThreshold)
            {
                Compact(windowStart);
            }

            if (!_sent.TryGetValue(userId, out var times))
            {
                times = new Queue<DateTimeOffset>();
                _sent[userId] = times;
            }

            while (times.Count > 0 && times.Peek() <= windowStart)
            {
                times.Dequeue();
            }

            if (times.Count >= settings.MessagePermitLimit)
            {
                return false;
            }

            times.Enqueue(now);
            return true;
        }
    }

    private void Compact(DateTimeOffset windowStart)
    {
        foreach (
            var key in _sent
                .Where(p => p.Value.All(t => t <= windowStart))
                .Select(p => p.Key)
                .ToList()
        )
        {
            _sent.Remove(key);
        }
    }
}
