namespace TutorPlatform.Application.Chat;

/// <summary>
/// Giới hạn theo người dùng trong bộ nhớ (singleton): cửa sổ trượt <c>window</c>, tối đa <c>limit</c> lần. Dùng
/// <see cref="TimeProvider"/> (test tiến giờ được). Đủ cho một instance (như presence — R7); nhiều instance cần kho dùng
/// chung (backlog).
/// </summary>
public abstract class UserSlidingWindowLimiter(
    int limit,
    TimeSpan window,
    TimeProvider timeProvider
)
{
    /// <summary>Số người dùng được giữ trước khi dọn các mục đã hết cửa sổ (chặn rò bộ nhớ).</summary>
    private const int CompactThreshold = 10_000;

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Queue<DateTimeOffset>> _sent = [];

    /// <summary>Ghi nhận một lần; <c>false</c> khi người dùng đã dùng hết hạn mức trong cửa sổ hiện tại.</summary>
    public bool TryAcquire(Guid userId)
    {
        var now = timeProvider.GetUtcNow();
        var windowStart = now - window;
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

            if (times.Count >= limit)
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

/// <summary>
/// Giới hạn gửi tin theo người dùng (R6): tối đa <see cref="ChatSettings.MessagePermitLimit"/> tin mỗi
/// <see cref="ChatSettings.MessageWindow"/>.
/// </summary>
public sealed class ChatMessageRateLimiter(ChatSettings settings, TimeProvider timeProvider)
    : UserSlidingWindowLimiter(settings.MessagePermitLimit, settings.MessageWindow, timeProvider);

/// <summary>
/// Giới hạn đánh dấu đã đọc (REST + hub <c>MarkRead</c>) theo người dùng: tối đa <see cref="ChatSettings.ReadPermitLimit"/>
/// lần mỗi <see cref="ChatSettings.ReadWindow"/> — mỗi lần là một câu UPDATE.
/// </summary>
public sealed class ChatReadRateLimiter(ChatSettings settings, TimeProvider timeProvider)
    : UserSlidingWindowLimiter(settings.ReadPermitLimit, settings.ReadWindow, timeProvider);

/// <summary>
/// Chặn dồn sự kiện đang gõ theo (người dùng, hội thoại): tối đa 1 sự kiện mỗi <see cref="ChatSettings.TypingInterval"/>;
/// riêng "ngừng gõ" ngay sau một "đang gõ" đã gửi luôn được qua (tối đa một lần cho mỗi "đang gõ") để đối phương không bị
/// treo chỉ báo. Sự kiện bị chặn bỏ qua im lặng.
/// </summary>
public sealed class ChatTypingThrottle(ChatSettings settings, TimeProvider timeProvider)
{
    private const int CompactThreshold = 10_000;

    private readonly Lock _lock = new();
    private readonly Dictionary<(Guid, Guid), (DateTimeOffset SentAt, bool IsTyping)> _last = [];

    /// <summary><c>true</c> nếu được gửi (đã ghi nhận); <c>false</c> nếu bị chặn.</summary>
    public bool TryAcquire(Guid userId, Guid conversationId, bool isTyping)
    {
        var now = timeProvider.GetUtcNow();
        lock (_lock)
        {
            if (_last.Count > CompactThreshold)
            {
                foreach (
                    var key in _last
                        .Where(p => now - p.Value.SentAt >= settings.TypingInterval)
                        .Select(p => p.Key)
                        .ToList()
                )
                {
                    _last.Remove(key);
                }
            }

            if (
                _last.TryGetValue((userId, conversationId), out var last)
                && now - last.SentAt < settings.TypingInterval
                && !(last.IsTyping && !isTyping)
            )
            {
                return false;
            }

            _last[(userId, conversationId)] = (now, isTyping);
            return true;
        }
    }
}
