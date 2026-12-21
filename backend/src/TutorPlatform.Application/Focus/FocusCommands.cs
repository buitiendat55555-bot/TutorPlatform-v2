using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Focus;
using TutorPlatform.Domain.Gamification;

namespace TutorPlatform.Application.Focus;

public sealed record FocusSessionDto(
    Guid Id,
    FocusStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset EndsAt,
    int DurationSeconds,
    int XpAwarded
);

/// <summary>Kết quả xác nhận hoàn thành: XP vừa cộng (0 khi đã đủ trần trong ngày) và số phiên xong hôm nay.</summary>
public sealed record FocusCompletionDto(
    FocusSessionDto Session,
    int XpAwarded,
    bool DailyCapReached,
    int CompletedToday
);

/// <summary>Một cây trong "khu vườn" (phiên đã kết thúc).</summary>
public sealed record FocusGardenItemDto(FocusStatus Status, DateTimeOffset StartedAt);

/// <summary>Tổng quan "khu vườn" của học viên.</summary>
/// <param name="SessionSeconds">
/// Độ dài một phiên mới theo cấu hình máy chủ: 1500 (25 phút); 60 khi stack local bật cờ demo <c>Focus:DemoMode</c>.
/// App ghi nhãn ("Bắt đầu N phút") theo số này thay vì cố định 25.
/// </param>
/// <param name="XpToday">Tổng điểm XP từ các phiên hoàn thành hôm nay (giờ Việt Nam).</param>
/// <param name="StreakDays">
/// Số ngày liên tiếp (giờ Việt Nam) có ít nhất một phiên hoàn thành, tính lùi từ hôm nay; hôm nay chưa có thì tính từ hôm
/// qua (chuỗi chưa đứt), xem <see cref="FocusStreak.Count"/>.
/// </param>
public sealed record FocusSummaryDto(
    int CompletedToday,
    int XpSessionsLeftToday,
    int TotalCompleted,
    int TotalMinutes,
    int TotalXp,
    FocusSessionDto? Running,
    IReadOnlyList<FocusGardenItemDto> Garden,
    int SessionSeconds,
    int XpToday,
    int StreakDays
);

/// <summary>Lỗi của chế độ tập trung (<c>focus.*</c>).</summary>
public static class FocusErrors
{
    /// <summary>Không có, hoặc là phiên của người khác (cùng 404 để không dò được id).</summary>
    public static Error NotFound { get; } =
        Error.NotFound("focus.not_found", Messages.FocusNotFound);

    public static Error NotRunning { get; } =
        Error.Conflict("focus.not_running", Messages.FocusNotRunning);

    public static Error TooEarly { get; } =
        Error.Conflict("focus.too_early", Messages.FocusTooEarly);

    public static Error Expired { get; } = Error.Conflict("focus.expired", Messages.FocusExpired);

    public static Error AlreadyRunning { get; } =
        Error.Conflict("focus.already_running", Messages.FocusAlreadyRunning);

    public static Error FromDomain(DomainException ex) =>
        ex.Code switch
        {
            "focus.too_early" => TooEarly,
            "focus.expired" => Expired,
            _ => NotRunning,
        };
}

/// <summary>Chuỗi ngày học tập trung liên tiếp (Đợt 12).</summary>
public static class FocusStreak
{
    /// <summary>Quét tối đa từng này ngày gần nhất.</summary>
    public const int MaxDays = 366;

    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    /// <summary>
    /// Số ngày liên tiếp (theo lịch giờ Việt Nam) có ít nhất một phiên hoàn thành, tính lùi từ hôm nay. Hôm nay chưa có
    /// phiên nào thì bắt đầu đếm từ hôm qua (chuỗi chưa đứt); hôm qua cũng không có ⇒ 0.
    /// </summary>
    public static int Count(IEnumerable<DateTimeOffset> completedAt, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(completedAt);
        var days = completedAt
            .Select(t => DateOnly.FromDateTime(t.ToOffset(VietnamOffset).DateTime))
            .ToHashSet();
        var day = DateOnly.FromDateTime(now.ToOffset(VietnamOffset).DateTime);
        if (!days.Contains(day))
        {
            day = day.AddDays(-1);
        }

        var streak = 0;
        while (streak < MaxDays && days.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }

        return streak;
    }
}

internal static class FocusMapping
{
    public static FocusSessionDto ToDto(FocusSession s) =>
        new(s.Id, s.Status, s.StartedAt, s.EndsAt, s.DurationSeconds, s.XpAwarded);

    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    /// <summary>0 giờ hôm nay theo giờ Việt Nam, quy ra UTC.</summary>
    public static DateTimeOffset StartOfVietnamDay(DateTimeOffset now)
    {
        var local = now.ToOffset(VietnamOffset);
        return new DateTimeOffset(local.Date, VietnamOffset).ToUniversalTime();
    }
}

// ---------- Bắt đầu ----------

/// <summary>
/// <c>POST /api/focus/sessions</c>: mở phiên 25 phút (60 giây khi stack local bật cờ demo, xem <see cref="FocusSettings"/>).
/// Phiên đang chạy trước đó (app bị tắt, mở lại) bị coi là héo — mỗi người chỉ một phiên chạy (unique một phần ở CSDL chặn
/// hai request song song).
/// </summary>
public sealed record StartFocusSessionCommand : ICommand<Result<FocusSessionDto>>;

public sealed class StartFocusSessionCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    FocusSettings settings,
    TimeProvider time
) : ICommandHandler<StartFocusSessionCommand, Result<FocusSessionDto>>
{
    public async ValueTask<Result<FocusSessionDto>> Handle(
        StartFocusSessionCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        try
        {
            return await unitOfWork.ExecuteInTransactionAsync<Result<FocusSessionDto>>(
                async ct =>
                {
                    var now = time.GetUtcNow();
                    var running = await executor.ToListAsync(
                        db.FocusSessions.Where(s =>
                            s.UserId == userId && s.Status == FocusStatus.Running
                        ),
                        ct
                    );
                    foreach (var old in running)
                    {
                        old.Wilt(now);
                    }

                    // Ghi phần héo trước: unique một phần (user_id) WHERE status = 'Running'.
                    await db.SaveChangesAsync(ct);
                    var session = FocusSession.Start(userId, now, settings.SessionDuration);
                    db.Add(session);
                    await db.SaveChangesAsync(ct);
                    return FocusMapping.ToDto(session);
                },
                cancellationToken
            );
        }
        catch (UniqueConstraintViolationException)
        {
            return FocusErrors.AlreadyRunning;
        }
        catch (ConcurrencyConflictException)
        {
            return FocusErrors.AlreadyRunning;
        }
    }
}

// ---------- Hoàn thành ----------

/// <summary>
/// <c>POST /api/focus/sessions/{id}/complete</c>: chỉ chủ phiên; chỉ khi đã đủ 25 phút theo đồng hồ máy chủ. Cộng
/// <see cref="FocusRules.CompletedPoints"/> XP (idempotent theo id phiên) nếu hôm nay chưa đủ
/// <see cref="FocusRules.MaxXpSessionsPerDay"/> phiên có XP. Quá hạn xác nhận ⇒ phiên chuyển héo, trả lỗi.
/// </summary>
public sealed record CompleteFocusSessionCommand(Guid Id) : ICommand<Result<FocusCompletionDto>>;

public sealed class CompleteFocusSessionCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IGamificationService gamification,
    TimeProvider time
) : ICommandHandler<CompleteFocusSessionCommand, Result<FocusCompletionDto>>
{
    public async ValueTask<Result<FocusCompletionDto>> Handle(
        CompleteFocusSessionCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        // Quá hạn ⇒ ghi héo NGOÀI giao dịch: giao dịch rollback khi kết quả là lỗi.
        var stale = await executor.FirstOrDefaultAsync(
            db.FocusSessions.Where(s => s.Id == command.Id && s.UserId == userId),
            cancellationToken
        );
        var now = time.GetUtcNow();
        if (stale is not null && stale.IsExpired(now))
        {
            try
            {
                stale.Wilt(now);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return FocusErrors.NotRunning;
            }

            return FocusErrors.Expired;
        }

        try
        {
            return await unitOfWork.ExecuteInTransactionAsync(
                ct => CompleteAsync(command.Id, userId, ct),
                cancellationToken
            );
        }
        catch (ConcurrencyConflictException)
        {
            // Hai lần xác nhận song song: lần sau thua.
            return FocusErrors.NotRunning;
        }
    }

    private async Task<Result<FocusCompletionDto>> CompleteAsync(
        Guid id,
        Guid userId,
        CancellationToken ct
    )
    {
        var session = await executor.FirstOrDefaultAsync(
            db.FocusSessions.Where(s => s.Id == id && s.UserId == userId),
            ct
        );
        if (session is null)
        {
            return FocusErrors.NotFound;
        }

        var now = time.GetUtcNow();
        try
        {
            session.Complete(now);
        }
        catch (DomainException ex)
        {
            return FocusErrors.FromDomain(ex);
        }

        var dayStart = FocusMapping.StartOfVietnamDay(now);
        var xpToday = await executor.CountAsync(
            db.FocusSessions.Where(s =>
                s.UserId == userId
                && s.Id != session.Id
                && s.Status == FocusStatus.Completed
                && s.EndedAt >= dayStart
                && s.XpAwarded > 0
            ),
            ct
        );
        var capped = xpToday >= FocusRules.MaxXpSessionsPerDay;
        var points = 0;
        if (!capped && await gamification.AwardAsync(userId, XpKind.FocusCompleted, session.Id, ct))
        {
            points = FocusRules.CompletedPoints;
        }

        session.RecordXp(points);
        await db.SaveChangesAsync(ct);
        var completedToday = await executor.CountAsync(
            db.FocusSessions.Where(s =>
                s.UserId == userId && s.Status == FocusStatus.Completed && s.EndedAt >= dayStart
            ),
            ct
        );
        return new FocusCompletionDto(FocusMapping.ToDto(session), points, capped, completedToday);
    }
}

// ---------- Héo ----------

/// <summary><c>POST /api/focus/sessions/{id}/wilt</c>: app báo người dùng rời app hoặc bỏ cuộc. Chỉ chủ phiên; gọi lại thì bỏ qua.</summary>
public sealed record WiltFocusSessionCommand(Guid Id) : ICommand<Result<FocusSessionDto>>;

public sealed class WiltFocusSessionCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider time
) : ICommandHandler<WiltFocusSessionCommand, Result<FocusSessionDto>>
{
    public async ValueTask<Result<FocusSessionDto>> Handle(
        WiltFocusSessionCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var session = await executor.FirstOrDefaultAsync(
            db.FocusSessions.Where(s => s.Id == command.Id && s.UserId == userId),
            cancellationToken
        );
        if (session is null)
        {
            return FocusErrors.NotFound;
        }

        try
        {
            session.Wilt(time.GetUtcNow());
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DomainException ex)
        {
            return FocusErrors.FromDomain(ex);
        }
        catch (ConcurrencyConflictException)
        {
            return FocusErrors.NotRunning;
        }

        return FocusMapping.ToDto(session);
    }
}

// ---------- Tổng quan ----------

/// <summary><c>GET /api/focus/me</c>: số phiên hôm nay/tổng, phiên đang chạy (nếu có) và 12 cây gần nhất.</summary>
public sealed record GetMyFocusQuery : IQuery<Result<FocusSummaryDto>>;

public sealed class GetMyFocusQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    FocusSettings settings,
    TimeProvider time
) : IQueryHandler<GetMyFocusQuery, Result<FocusSummaryDto>>
{
    public const int GardenSize = 12;

    public async ValueTask<Result<FocusSummaryDto>> Handle(
        GetMyFocusQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var now = time.GetUtcNow();
        var dayStart = FocusMapping.StartOfVietnamDay(now);
        var mine = db.FocusSessions.Where(s => s.UserId == userId);
        var completed = mine.Where(s => s.Status == FocusStatus.Completed);

        var completedToday = await executor.CountAsync(
            completed.Where(s => s.EndedAt >= dayStart),
            cancellationToken
        );
        var xpToday = await executor.CountAsync(
            completed.Where(s => s.EndedAt >= dayStart && s.XpAwarded > 0),
            cancellationToken
        );
        var totalCompleted = await executor.CountAsync(completed, cancellationToken);
        var totalSeconds = await executor.SumAsync(
            completed.Select(s => (long)s.DurationSeconds),
            cancellationToken
        );
        var totalXp = await executor.SumAsync(
            completed.Select(s => (long)s.XpAwarded),
            cancellationToken
        );
        var xpTodayPoints = await executor.SumAsync(
            completed.Where(s => s.EndedAt >= dayStart).Select(s => (long)s.XpAwarded),
            cancellationToken
        );
        // Chuỗi ngày: chỉ cần mốc kết thúc của các phiên hoàn thành trong cửa sổ quét (tính ngày ở bộ nhớ theo giờ VN).
        var streakFrom = dayStart.AddDays(-FocusStreak.MaxDays);
        var streakEnds = await executor.ToListAsync(
            completed.Where(s => s.EndedAt >= streakFrom).Select(s => s.EndedAt),
            cancellationToken
        );
        var running = await executor.FirstOrDefaultAsync(
            mine.Where(s => s.Status == FocusStatus.Running),
            cancellationToken
        );
        var garden = await executor.ToListAsync(
            mine.Where(s => s.Status != FocusStatus.Running)
                .OrderByDescending(s => s.StartedAt)
                .Take(GardenSize)
                .Select(s => new FocusGardenItemDto(s.Status, s.StartedAt)),
            cancellationToken
        );

        return new FocusSummaryDto(
            completedToday,
            Math.Max(0, FocusRules.MaxXpSessionsPerDay - xpToday),
            totalCompleted,
            (int)(totalSeconds / 60),
            (int)totalXp,
            running is null || running.IsExpired(now) ? null : FocusMapping.ToDto(running),
            garden,
            (int)settings.SessionDuration.TotalSeconds,
            (int)xpTodayPoints,
            FocusStreak.Count(streakEnds.OfType<DateTimeOffset>(), now)
        );
    }
}
