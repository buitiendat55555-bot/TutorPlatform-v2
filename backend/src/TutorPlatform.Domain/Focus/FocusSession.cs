using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Focus;

/// <summary>Trạng thái một phiên tập trung; lưu dạng chuỗi.</summary>
public enum FocusStatus
{
    /// <summary>Đang chạy (mỗi người tối đa một phiên).</summary>
    Running = 0,

    /// <summary>Đủ thời gian: cây lớn.</summary>
    Completed = 1,

    /// <summary>Rời app, bỏ cuộc, mở phiên mới hoặc quá hạn xác nhận: cây héo.</summary>
    Wilted = 2,
}

/// <summary>Quy tắc cố định của chế độ tập trung (Pomodoro + cây).</summary>
public static class FocusRules
{
    /// <summary>Một phiên Pomodoro.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromMinutes(25);

    /// <summary>Phiên ngắn nhất được phép (cờ demo <c>Focus:DemoMode</c> của stack local dùng 60 giây).</summary>
    public static readonly TimeSpan MinDuration = TimeSpan.FromSeconds(30);

    /// <summary>Cho phép xác nhận sớm chừng này (lệch đồng hồ/độ trễ mạng).</summary>
    public static readonly TimeSpan EarlyTolerance = TimeSpan.FromSeconds(5);

    /// <summary>Hết giờ mà không xác nhận trong khoảng này thì phiên coi như héo (app bị tắt giữa chừng).</summary>
    public static readonly TimeSpan CompleteWindow = TimeSpan.FromMinutes(30);

    /// <summary>XP mỗi phiên hoàn thành (chỉ học viên).</summary>
    public const int CompletedPoints = 15;

    /// <summary>Chống cày XP: tối đa chừng này phiên được cộng XP mỗi ngày (giờ VN); phiên sau vẫn được ghi nhận.</summary>
    public const int MaxXpSessionsPerDay = 4;
}

/// <summary>
/// Một phiên tập trung 25 phút của học viên. Máy chủ giữ giờ bắt đầu nên chỉ xác nhận hoàn thành khi đã đủ thời gian
/// theo đồng hồ máy chủ; app báo "héo" khi người dùng rời app.
/// </summary>
public sealed class FocusSession : Entity
{
    private FocusSession() { }

    private FocusSession(Guid userId, DateTimeOffset startedAt, int durationSeconds)
    {
        UserId = userId;
        StartedAt = startedAt;
        DurationSeconds = durationSeconds;
        Status = FocusStatus.Running;
    }

    public Guid UserId { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    public int DurationSeconds { get; private set; }

    public FocusStatus Status { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    /// <summary>XP đã cộng cho phiên (0 khi héo hoặc đã chạm trần trong ngày).</summary>
    public int XpAwarded { get; private set; }

    public DateTimeOffset EndsAt => StartedAt.AddSeconds(DurationSeconds);

    public static FocusSession Start(Guid userId, DateTimeOffset now) =>
        Start(userId, now, FocusRules.Duration);

    /// <summary>
    /// Mở phiên với độ dài cho trước — chỉ rút ngắn được, trong [<see cref="FocusRules.MinDuration"/>,
    /// <see cref="FocusRules.Duration"/>] (cờ demo của stack local).
    /// </summary>
    public static FocusSession Start(Guid userId, DateTimeOffset now, TimeSpan duration)
    {
        DomainGuard.NotEmpty(userId, "focus.invalid_user", DomainMessages.FocusInvalidUser);
        if (duration < FocusRules.MinDuration || duration > FocusRules.Duration)
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        return new FocusSession(userId, now.ToUniversalTime(), (int)duration.TotalSeconds);
    }

    /// <summary>Quá hạn xác nhận (app bị tắt giữa chừng) ⇒ không thể hoàn thành nữa.</summary>
    public bool IsExpired(DateTimeOffset now) =>
        Status == FocusStatus.Running && now > EndsAt + FocusRules.CompleteWindow;

    public void Complete(DateTimeOffset now)
    {
        if (Status != FocusStatus.Running)
        {
            throw new DomainException("focus.not_running", DomainMessages.FocusNotRunning);
        }

        if (now + FocusRules.EarlyTolerance < EndsAt)
        {
            throw new DomainException("focus.too_early", DomainMessages.FocusTooEarly);
        }

        if (IsExpired(now))
        {
            throw new DomainException("focus.expired", DomainMessages.FocusExpired);
        }

        Status = FocusStatus.Completed;
        EndedAt = now.ToUniversalTime();
    }

    public void RecordXp(int points)
    {
        if (Status != FocusStatus.Completed || points < 0)
        {
            throw new DomainException("focus.not_running", DomainMessages.FocusNotRunning);
        }

        XpAwarded = points;
    }

    /// <summary>Cây héo. Gọi lại trên phiên đã héo thì bỏ qua; phiên đã xong thì lỗi.</summary>
    public void Wilt(DateTimeOffset now)
    {
        if (Status == FocusStatus.Wilted)
        {
            return;
        }

        if (Status != FocusStatus.Running)
        {
            throw new DomainException("focus.not_running", DomainMessages.FocusNotRunning);
        }

        Status = FocusStatus.Wilted;
        EndedAt = now.ToUniversalTime();
    }
}
