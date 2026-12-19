namespace TutorPlatform.Application.Ai.Homework;

/// <summary>Bước của "Xin gợi ý từng bước" (Đợt 10) — app hiện tiến trình thật thay cho khung chờ chung.</summary>
public enum HomeworkStage
{
    /// <summary>Chờ tới lượt máy AI (cổng sinh đồng thời).</summary>
    Queued,

    /// <summary>Model đặt ẩn, lập phương trình; máy giải và thế lại kiểm tra.</summary>
    Planning,

    /// <summary>Model viết phép thế số theo từng câu của đề, máy chấm (ADR 0025).</summary>
    Verifying,

    /// <summary>Model viết các bước gợi ý và đáp án.</summary>
    Writing,
    Done,
    Failed,
}

/// <summary>
/// Tiến trình một yêu cầu gợi ý. <see cref="FastMode"/>: đang chạy chế độ demo nhanh (model 3B) — app chọn ước lượng thời gian
/// đúng chế độ. <see cref="ElapsedMs"/> tính từ lúc nhận yêu cầu, <see cref="StageElapsedMs"/> từ lúc vào bước hiện tại.
/// </summary>
public sealed record HomeworkProgressDto(
    HomeworkStage Stage,
    long ElapsedMs,
    long StageElapsedMs,
    bool FastMode
);

/// <summary>
/// Tiến trình gợi ý bài tập trong BỘ NHỚ (singleton), theo khoá (người dùng, id do app sinh). Chỉ chủ yêu cầu đọc được (người
/// khác ⇒ không thấy, chống IDOR). Giữ <see cref="Retention"/>; tối đa <see cref="Capacity"/> mục (cũ nhất bị bỏ). Một instance
/// API — giống hàng đợi bài ôn.
/// </summary>
public sealed class HomeworkProgressStore(TimeProvider time)
{
    public static readonly TimeSpan Retention = TimeSpan.FromMinutes(10);
    public const int Capacity = 500;

    private readonly Lock _gate = new();
    private readonly Dictionary<(Guid User, Guid Id), Entry> _entries = [];

    private sealed class Entry
    {
        public required DateTimeOffset StartedAt { get; init; }
        public required bool FastMode { get; init; }
        public DateTimeOffset StageAt { get; set; }
        public HomeworkStage Stage { get; set; }
    }

    public void Start(Guid userId, Guid id, bool fastMode)
    {
        var now = time.GetUtcNow();
        lock (_gate)
        {
            Prune(now);
            _entries[(userId, id)] = new Entry
            {
                StartedAt = now,
                StageAt = now,
                FastMode = fastMode,
                Stage = HomeworkStage.Queued,
            };
        }
    }

    public void Set(Guid userId, Guid id, HomeworkStage stage)
    {
        lock (_gate)
        {
            if (_entries.TryGetValue((userId, id), out var entry) && entry.Stage != stage)
            {
                entry.Stage = stage;
                entry.StageAt = time.GetUtcNow();
            }
        }
    }

    public HomeworkProgressDto? Get(Guid userId, Guid id)
    {
        var now = time.GetUtcNow();
        lock (_gate)
        {
            if (!_entries.TryGetValue((userId, id), out var e) || now - e.StartedAt > Retention)
            {
                return null;
            }

            return new HomeworkProgressDto(
                e.Stage,
                (long)(now - e.StartedAt).TotalMilliseconds,
                (long)(now - e.StageAt).TotalMilliseconds,
                e.FastMode
            );
        }
    }

    private void Prune(DateTimeOffset now)
    {
        foreach (
            var key in _entries
                .Where(p => now - p.Value.StartedAt > Retention)
                .Select(p => p.Key)
                .ToList()
        )
        {
            _entries.Remove(key);
        }

        while (_entries.Count >= Capacity)
        {
            _entries.Remove(_entries.MinBy(p => p.Value.StartedAt).Key);
        }
    }
}
