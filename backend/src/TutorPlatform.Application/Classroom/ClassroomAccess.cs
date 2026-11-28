using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.GroupClasses;

namespace TutorPlatform.Application.Classroom;

/// <summary>
/// Phòng học nhìn từ một thành viên: buổi 1-1 của booking (học viên hoặc gia sư) hoặc buổi học nhóm (Đợt 3 — gia sư + học
/// viên đang giữ chỗ, <see cref="GroupStudentIds"/> khác <c>null</c>; khi đó <see cref="BookingId"/>/<see cref="StudentId"/> là
/// <see cref="Guid.Empty"/>).
/// </summary>
public sealed record ClassroomSessionInfo(
    Guid SessionId,
    Guid BookingId,
    Guid StudentId,
    Guid TutorUserId,
    BookingStatus BookingStatus,
    SessionStatus SessionStatus,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string? MeetingUrl,
    string SubjectName,
    BookingMode Mode = BookingMode.Online,
    IReadOnlyList<Guid>? GroupStudentIds = null,
    int Capacity = 1,
    string? GroupTitle = null
)
{
    public bool IsGroup => GroupStudentIds is not null;

    public ClassroomRoomRef Room => new(SessionId, IsGroup);

    /// <summary>Học viên của phòng (1-1: một người; nhóm: những người đang giữ chỗ).</summary>
    public IReadOnlyList<Guid> StudentIds => GroupStudentIds ?? [StudentId];

    /// <summary>Gia sư trước, rồi học viên.</summary>
    public IReadOnlyList<Guid> Members => [TutorUserId, .. StudentIds];

    /// <summary>Những người còn lại của phòng (trừ <paramref name="userId"/>).</summary>
    public IReadOnlyList<Guid> OthersOf(Guid userId) => [.. Members.Where(m => m != userId)];

    /// <summary>Booking <c>Online</c>, <c>Confirmed</c> và buổi <c>Scheduled</c> (R9, L3 — lịch Offline không có phòng).</summary>
    public bool IsAvailable =>
        Mode == BookingMode.Online
        && BookingStatus == BookingStatus.Confirmed
        && SessionStatus == SessionStatus.Scheduled;

    /// <summary>Người còn lại của buổi 1-1 (lớp nhóm: gia sư với học viên, học viên đầu tiên với gia sư).</summary>
    public Guid CounterpartOf(Guid userId) =>
        userId == TutorUserId ? (StudentIds.Count > 0 ? StudentIds[0] : Guid.Empty) : TutorUserId;
}

/// <summary>
/// Kiểm quyền vào phòng (R9) dùng chung cho REST và hub: nạp buổi kèm booking chỉ khi người gọi là học viên hoặc gia sư
/// của booking (không phải ⇒ <c>null</c>, như không tồn tại); tính cửa sổ giờ theo <see cref="ClassroomSettings"/>.
/// </summary>
public sealed class ClassroomAccess(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    ClassroomSettings settings
)
{
    public async Task<ClassroomSessionInfo?> FindForMemberAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken
    ) =>
        await FindBookingSessionAsync(sessionId, userId, cancellationToken)
        ?? await FindGroupClassAsync(sessionId, userId, cancellationToken);

    private Task<ClassroomSessionInfo?> FindBookingSessionAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken
    ) =>
        executor.FirstOrDefaultAsync(
            from s in db.BookingSessions
            where s.Id == sessionId
            join b in db.Bookings on s.BookingId equals b.Id
            join t in db.TutorProfiles on b.TutorProfileId equals t.Id
            join sub in db.Subjects on b.SubjectId equals sub.Id
            where b.StudentId == userId || t.UserId == userId
            select new ClassroomSessionInfo(
                s.Id,
                b.Id,
                b.StudentId,
                t.UserId,
                b.Status,
                s.Status,
                s.StartsAt,
                s.EndsAt,
                s.MeetingUrl,
                sub.Name,
                b.Mode
            ),
            cancellationToken
        );

    /// <summary>
    /// Lớp học nhóm mà người gọi là gia sư hoặc học viên đang giữ chỗ (khác ⇒ <c>null</c>, như không tồn tại). Lớp còn mở
    /// ⇒ coi như booking <c>Confirmed</c>, buổi <c>Scheduled</c>; lớp đã huỷ ⇒ <c>Cancelled</c> (phòng không mở).
    /// </summary>
    private async Task<ClassroomSessionInfo?> FindGroupClassAsync(
        Guid groupClassId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var row = await executor.FirstOrDefaultAsync(
            from g in db.GroupClasses
            where g.Id == groupClassId
            join sub in db.Subjects on g.SubjectId equals sub.Id
            select new
            {
                g.Id,
                g.TutorUserId,
                g.Status,
                g.StartsAt,
                g.EndsAt,
                g.Capacity,
                g.Title,
                Subject = sub.Name,
                Students = g
                    .Enrollments.Where(e => e.Status == GroupEnrollmentStatus.Active)
                    .OrderBy(e => e.CreatedAt)
                    .Select(e => e.StudentId)
                    .ToList(),
            },
            cancellationToken
        );
        if (row is null || (row.TutorUserId != userId && !row.Students.Contains(userId)))
        {
            return null;
        }

        var open = row.Status == GroupClassStatus.Open;
        return new ClassroomSessionInfo(
            row.Id,
            Guid.Empty,
            Guid.Empty,
            row.TutorUserId,
            open ? BookingStatus.Confirmed : BookingStatus.Cancelled,
            open ? SessionStatus.Scheduled : SessionStatus.Cancelled,
            row.StartsAt,
            row.EndsAt,
            null,
            row.Subject,
            BookingMode.Online,
            row.Students,
            row.Capacity,
            row.Title
        );
    }

    public bool IsWithinWindow(ClassroomSessionInfo session, DateTimeOffset now) =>
        now >= settings.JoinFrom(session.StartsAt) && now <= settings.JoinUntil(session.EndsAt);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(
        ClassroomSessionInfo session,
        CancellationToken cancellationToken
    )
    {
        var found = await users.GetByIdsAsync(session.Members, cancellationToken);
        return found.ToDictionary(p => p.Key, p => p.Value.FullName);
    }
}

/// <summary>
/// Ảnh chụp bảng trắng dạng JSON <c>{"version":1,"strokes":[...]}</c> (R10): lưu vào <c>whiteboard_snapshots</c> và nạp
/// lại ảnh chụp mới nhất khi phòng được mở lại. Ảnh chụp mới nhất là loại <c>Cleared</c> (nét trước khi xoá) ⇒ bảng trống.
/// Mỗi ảnh chụp ≤ <see cref="ClassroomSettings.MaxSnapshotBytes"/>; mỗi buổi giữ tối đa
/// <see cref="ClassroomSettings.MaxSnapshotsPerSession"/> ảnh chụp — đầy thì xoá ảnh <c>Manual</c> cũ nhất (không còn
/// <c>Manual</c> thì ảnh cũ nhất bất kỳ) trong cùng lần lưu.
/// </summary>
public sealed partial class WhiteboardSnapshots(
    IAppDbContext db,
    IQueryExecutor executor,
    TimeProvider time,
    ILogger<WhiteboardSnapshots> logger,
    ClassroomSettings? settings = null
)
{
    private static readonly JsonSerializerOptions Json = WhiteboardLimits.Json;

    private readonly ClassroomSettings _settings = settings ?? ClassroomSettings.Default;

    public async Task<Result<WhiteboardSnapshot>> SaveAsync(
        Guid sessionId,
        Guid createdBy,
        WhiteboardSnapshotReason reason,
        IReadOnlyList<StrokeDto> strokes,
        CancellationToken cancellationToken
    )
    {
        var data = JsonSerializer.Serialize(new WhiteboardDocument(1, strokes), Json);
        if (Encoding.UTF8.GetByteCount(data) > _settings.MaxSnapshotBytes)
        {
            return ClassroomErrors.SnapshotTooLarge;
        }

        // Phòng của lớp nhóm (Đợt 3) hay buổi 1-1: id không trùng nhau giữa hai bảng.
        var isGroup = await executor.AnyAsync(
            db.GroupClasses.Where(g => g.Id == sessionId),
            cancellationToken
        );
        var snapshot = WhiteboardSnapshot.Create(
            new ClassroomRoomRef(sessionId, isGroup),
            createdBy,
            reason,
            data,
            strokes.Count,
            time.GetUtcNow()
        );

        var existing = await executor.CountAsync(
            db.WhiteboardSnapshots.Where(s =>
                s.BookingSessionId == sessionId || s.GroupClassId == sessionId
            ),
            cancellationToken
        );
        var excess = existing - _settings.MaxSnapshotsPerSession + 1;
        if (excess > 0)
        {
            var oldest = await executor.ToListAsync(
                db.WhiteboardSnapshots.Where(s =>
                        s.BookingSessionId == sessionId || s.GroupClassId == sessionId
                    )
                    .OrderBy(s => s.Reason == WhiteboardSnapshotReason.Manual ? 0 : 1)
                    .ThenBy(s => s.CreatedAt)
                    .ThenBy(s => s.Id)
                    .Take(excess),
                cancellationToken
            );
            foreach (var old in oldest)
            {
                db.Remove(old);
            }
        }

        db.Add(snapshot);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Bỏ theo dõi để lần lưu sau trong cùng scope không thử lại bản ghi lỗi.
            db.Remove(snapshot);
            throw;
        }

        return snapshot;
    }

    /// <summary>Lưu ảnh chụp mà không ném lỗi (dọn phòng/ngắt kết nối); <c>false</c> nếu lưu thất bại (đã log).</summary>
    public async Task<bool> TrySaveAsync(
        Guid sessionId,
        Guid createdBy,
        WhiteboardSnapshotReason reason,
        IReadOnlyList<StrokeDto> strokes,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var saved = await SaveAsync(sessionId, createdBy, reason, strokes, cancellationToken);
            if (!saved.IsSuccess)
            {
                LogTooLarge(logger, sessionId);
            }

            return saved.IsSuccess;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSaveFailed(logger, ex, sessionId);
            return false;
        }
    }

    /// <summary>Thông tin ảnh chụp mới nhất của buổi (id, số nét, thời điểm, lý do); <c>null</c> nếu chưa có.</summary>
    public Task<LatestSnapshotInfo?> LatestInfoAsync(
        Guid sessionId,
        CancellationToken cancellationToken
    ) =>
        executor.FirstOrDefaultAsync(
            db.WhiteboardSnapshots.Where(s =>
                    s.BookingSessionId == sessionId || s.GroupClassId == sessionId
                )
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Select(s => new LatestSnapshotInfo(s.Id, s.StrokeCount, s.CreatedAt, s.Reason)),
            cancellationToken
        );

    public async Task<IReadOnlyList<StrokeDto>> LoadLatestAsync(
        Guid sessionId,
        CancellationToken cancellationToken
    )
    {
        var latest = await executor.FirstOrDefaultAsync(
            db.WhiteboardSnapshots.Where(s =>
                    s.BookingSessionId == sessionId || s.GroupClassId == sessionId
                )
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Select(s => new { s.Reason, s.Data }),
            cancellationToken
        );
        if (latest is null || latest.Reason == WhiteboardSnapshotReason.Cleared)
        {
            return [];
        }

        try
        {
            var document = JsonSerializer.Deserialize<WhiteboardDocument>(latest.Data, Json);
            var validator = new StrokeDtoValidator();
            return document?.Strokes is { } strokes
                ? [.. strokes.Where(s => s is not null && validator.Validate(s).IsValid)]
                : [];
        }
        catch (JsonException ex)
        {
            LogCorrupt(logger, ex, sessionId);
            return [];
        }
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Không lưu được ảnh chụp bảng trắng buổi {SessionId}"
    )]
    private static partial void LogSaveFailed(ILogger logger, Exception exception, Guid sessionId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Ảnh chụp bảng trắng buổi {SessionId} hỏng")]
    private static partial void LogCorrupt(ILogger logger, Exception exception, Guid sessionId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Ảnh chụp bảng trắng buổi {SessionId} vượt trần dung lượng, không lưu"
    )]
    private static partial void LogTooLarge(ILogger logger, Guid sessionId);

    private sealed record WhiteboardDocument(int Version, IReadOnlyList<StrokeDto> Strokes);
}

/// <summary>Ảnh chụp mới nhất của một buổi (không kèm dữ liệu).</summary>
public sealed record LatestSnapshotInfo(
    Guid Id,
    int StrokeCount,
    DateTimeOffset CreatedAt,
    WhiteboardSnapshotReason Reason
);

/// <summary>Kiểm booking/buổi của phòng còn hiệu lực (<c>Confirmed</c> + <c>Scheduled</c>) trong lúc đang học.</summary>
public interface IClassroomAvailability
{
    /// <summary><c>true</c> nếu buổi <paramref name="sessionId"/> còn học được; kết quả có thể được giữ ngắn hạn.</summary>
    ValueTask<bool> IsAvailableAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>Ghi nhận kết quả vừa kiểm (vd. lúc <c>JoinSession</c>) để khỏi truy vấn lại ngay.</summary>
    void Remember(Guid sessionId, bool available);
}

/// <summary>
/// Bộ nhớ đệm (singleton) kết quả kiểm buổi học theo <see cref="ClassroomSettings.AvailabilityRecheck"/> — booking bị huỷ,
/// từ chối, hoàn tiền giữa giờ thì sau tối đa khoảng đó các thao tác trong phòng bị chặn (<c>classroom.session_unavailable</c>).
/// </summary>
public sealed class ClassroomAvailabilityCache(ClassroomSettings settings, TimeProvider time)
{
    private const int CompactThreshold = 10_000;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<
        Guid,
        (bool Available, DateTimeOffset CheckedAt)
    > _entries = new();

    public bool TryGet(Guid sessionId, out bool available)
    {
        if (
            _entries.TryGetValue(sessionId, out var entry)
            && time.GetUtcNow() - entry.CheckedAt < settings.AvailabilityRecheck
        )
        {
            available = entry.Available;
            return true;
        }

        available = false;
        return false;
    }

    public void Set(Guid sessionId, bool available)
    {
        var now = time.GetUtcNow();
        if (_entries.Count > CompactThreshold)
        {
            foreach (var (key, value) in _entries)
            {
                if (now - value.CheckedAt >= settings.AvailabilityRecheck)
                {
                    _entries.TryRemove(key, out _);
                }
            }
        }

        _entries[sessionId] = (available, now);
    }
}

/// <summary><see cref="IClassroomAvailability"/> đọc CSDL khi kết quả trong <see cref="ClassroomAvailabilityCache"/> đã cũ.</summary>
public sealed class CachedClassroomAvailability(
    IAppDbContext db,
    IQueryExecutor executor,
    ClassroomAvailabilityCache cache
) : IClassroomAvailability
{
    public async ValueTask<bool> IsAvailableAsync(
        Guid sessionId,
        CancellationToken cancellationToken
    )
    {
        if (cache.TryGet(sessionId, out var cached))
        {
            return cached;
        }

        var available =
            await executor.AnyAsync(
                from s in db.BookingSessions
                where s.Id == sessionId && s.Status == SessionStatus.Scheduled
                join b in db.Bookings on s.BookingId equals b.Id
                where b.Status == BookingStatus.Confirmed && b.Mode == BookingMode.Online
                select s.Id,
                cancellationToken
            )
            // Lớp học nhóm còn mở (gia sư huỷ giữa giờ ⇒ phòng đóng sau tối đa AvailabilityRecheck).
            || await executor.AnyAsync(
                db.GroupClasses.Where(g => g.Id == sessionId && g.Status == GroupClassStatus.Open),
                cancellationToken
            );
        cache.Set(sessionId, available);
        return available;
    }

    public void Remember(Guid sessionId, bool available) => cache.Set(sessionId, available);
}

/// <summary>Sinh link phòng dự phòng: gốc cấu hình + tên phòng ngẫu nhiên 128 bit (khó đoán).</summary>
public static class MeetingRoomName
{
    public static string NewUrl(string baseUrl) =>
        baseUrl + "tp-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
}
