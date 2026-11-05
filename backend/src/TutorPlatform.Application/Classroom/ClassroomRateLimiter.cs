using System.Collections.Concurrent;

namespace TutorPlatform.Application.Classroom;

/// <summary>Loại sự kiện bị giới hạn trong phòng học.</summary>
public enum ClassroomEventKind
{
    /// <summary>Vẽ/undo/xoá/lưu bảng trắng.</summary>
    Draw = 0,

    /// <summary>Signaling WebRTC.</summary>
    Signal = 1,
}

/// <summary>
/// Giới hạn tần suất sự kiện phòng học theo <b>kết nối</b> (singleton, cửa sổ cố định 1 giây):
/// <see cref="ClassroomSettings.DrawEventsPerSecond"/> cho vẽ, <see cref="ClassroomSettings.SignalEventsPerSecond"/> cho
/// signal. Mục của kết nối bị gỡ khi rời phòng/ngắt kết nối (<see cref="Forget"/>).
/// </summary>
public sealed class ClassroomRateLimiter(ClassroomSettings settings, TimeProvider timeProvider)
{
    private readonly ConcurrentDictionary<(string, ClassroomEventKind), Window> _windows = new();

    public bool TryAcquire(string connectionId, ClassroomEventKind kind)
    {
        ArgumentException.ThrowIfNullOrEmpty(connectionId);
        var limit =
            kind == ClassroomEventKind.Draw
                ? settings.DrawEventsPerSecond
                : settings.SignalEventsPerSecond;
        var second = timeProvider.GetUtcNow().ToUnixTimeSeconds();
        var window = _windows.GetOrAdd((connectionId, kind), _ => new Window());
        lock (window)
        {
            if (window.Second != second)
            {
                window.Second = second;
                window.Count = 0;
            }

            if (window.Count >= limit)
            {
                return false;
            }

            window.Count++;
            return true;
        }
    }

    public void Forget(string connectionId)
    {
        foreach (var kind in Enum.GetValues<ClassroomEventKind>())
        {
            _windows.TryRemove((connectionId, kind), out _);
        }
    }

    private sealed class Window
    {
        public long Second { get; set; }

        public int Count { get; set; }
    }
}
