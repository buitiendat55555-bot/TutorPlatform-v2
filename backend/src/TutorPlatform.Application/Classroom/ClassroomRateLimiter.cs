using System.Collections.Concurrent;

namespace TutorPlatform.Application.Classroom;

/// <summary>Loại sự kiện bị giới hạn trong phòng học.</summary>
public enum ClassroomEventKind
{
    /// <summary>Vẽ/undo bảng trắng.</summary>
    Draw = 0,

    /// <summary>Signaling WebRTC.</summary>
    Signal = 1,

    /// <summary>Lưu ảnh chụp / xoá bảng (mỗi lần ghi CSDL).</summary>
    Persist = 2,

    /// <summary>Điều khiển lớp (đồng hồ giải lao).</summary>
    Control = 3,

    /// <summary>Thả cảm xúc nhanh.</summary>
    Reaction = 4,

    /// <summary>Tải khúc lời giảng.</summary>
    Lecture = 5,

    /// <summary>Kiểm tra nhanh: trả lời / lấy trạng thái — tách khỏi thả cảm xúc để bấm cảm xúc không làm trượt câu trả lời (Đợt 9).</summary>
    LiveQuiz = 6,

    /// <summary>Hỏi đáp (gửi/thích/đánh dấu) — Đợt 17.</summary>
    Qna = 7,

    /// <summary>Báo cáo/lấy trạng thái treo máy — tách riêng để không làm trượt thao tác khác.</summary>
    Attendance = 8,
}

/// <summary>
/// Giới hạn tần suất sự kiện phòng học theo <b>(người dùng, buổi học, loại)</b> (singleton) — mở nhiều kết nối không nhân
/// hạn mức lên. Cửa sổ cố định bắt đầu ở sự kiện đầu tiên: <see cref="ClassroomSettings.DrawEventsPerSecond"/> vẽ/giây,
/// <see cref="ClassroomSettings.SignalEventsPerSecond"/> signal/giây, 1 lần lưu/xoá mỗi
/// <see cref="ClassroomSettings.PersistInterval"/>. Mục của người dùng bị gỡ khi kết nối cuối của họ rời phòng
/// (<see cref="Forget"/>) và được dọn định kỳ khi quá nhiều mục.
/// </summary>
public sealed class ClassroomRateLimiter(ClassroomSettings settings, TimeProvider timeProvider)
{
    /// <summary>Số mục được giữ trước khi dọn các cửa sổ đã cũ (chặn rò bộ nhớ).</summary>
    private const int CompactThreshold = 10_000;

    /// <summary>Đặt/dừng đồng hồ giải lao tối đa 2 lần/giây mỗi người mỗi phòng.</summary>
    public const int ControlEventsPerSecond = 2;

    /// <summary>Thả cảm xúc tối đa 3 lần/giây (chặn spam bay đầy màn hình gia sư).</summary>
    public const int ReactionEventsPerSecond = 3;

    /// <summary>Trả lời/lấy trạng thái kiểm tra nhanh tối đa 5 lần/giây (mỗi câu 1 lần trả lời + đồng bộ lại khi nối lại).</summary>
    public const int LiveQuizEventsPerSecond = 5;

    /// <summary>Hỏi đáp: thích/bỏ thích nhanh tối đa 4 lần/giây (gửi câu hỏi còn có khoảng chờ riêng 10 giây).</summary>
    public const int QnaEventsPerSecond = 4;

    /// <summary>Báo cáo treo máy: bình thường 1 lần/phút, thêm lúc đổi trạng thái và nối lại.</summary>
    public const int AttendanceEventsPerSecond = 3;

    /// <summary>Khoảng tối thiểu giữa hai khúc lời giảng (client cắt khúc 15 giây).</summary>
    public static readonly TimeSpan LectureChunkInterval = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    private readonly ConcurrentDictionary<(Guid, Guid, ClassroomEventKind), Window> _windows =
        new();

    public bool TryAcquire(Guid userId, Guid sessionId, ClassroomEventKind kind)
    {
        var (limit, length) = kind switch
        {
            ClassroomEventKind.Draw => (settings.DrawEventsPerSecond, OneSecond),
            ClassroomEventKind.Signal => (settings.SignalEventsPerSecond, OneSecond),
            ClassroomEventKind.Persist => (1, settings.PersistInterval),
            ClassroomEventKind.Control => (ControlEventsPerSecond, OneSecond),
            ClassroomEventKind.Reaction => (ReactionEventsPerSecond, OneSecond),
            ClassroomEventKind.Lecture => (1, LectureChunkInterval),
            ClassroomEventKind.LiveQuiz => (LiveQuizEventsPerSecond, OneSecond),
            ClassroomEventKind.Qna => (QnaEventsPerSecond, OneSecond),
            ClassroomEventKind.Attendance => (AttendanceEventsPerSecond, OneSecond),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
        var now = timeProvider.GetUtcNow();
        if (_windows.Count > CompactThreshold)
        {
            Compact(now);
        }

        var window = _windows.GetOrAdd((userId, sessionId, kind), _ => new Window());
        lock (window)
        {
            if (window.Count == 0 || now - window.Start >= length)
            {
                window.Start = now;
                window.Count = 0;
            }

            window.LastUsed = now;
            if (window.Count >= limit)
            {
                return false;
            }

            window.Count++;
            return true;
        }
    }

    /// <summary>Gỡ mọi cửa sổ của <paramref name="userId"/> trong <paramref name="sessionId"/> (người đó đã rời phòng).</summary>
    public void Forget(Guid userId, Guid sessionId)
    {
        foreach (var kind in Enum.GetValues<ClassroomEventKind>())
        {
            _windows.TryRemove((userId, sessionId, kind), out _);
        }
    }

    private void Compact(DateTimeOffset now)
    {
        var stale = now - settings.PersistInterval - OneSecond;
        foreach (var (key, window) in _windows)
        {
            if (window.LastUsed < stale)
            {
                _windows.TryRemove(key, out _);
            }
        }
    }

    private sealed class Window
    {
        public DateTimeOffset Start { get; set; }

        public DateTimeOffset LastUsed { get; set; }

        public int Count { get; set; }
    }
}
