using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Classroom;

namespace TutorPlatform.Application.Classroom;

/// <summary>Buổi học nhìn từ một thành viên của booking (học viên hoặc gia sư).</summary>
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
    string SubjectName
)
{
    /// <summary>Booking <c>Confirmed</c> và buổi <c>Scheduled</c> (R9).</summary>
    public bool IsAvailable =>
        BookingStatus == BookingStatus.Confirmed && SessionStatus == SessionStatus.Scheduled;

    public Guid CounterpartOf(Guid userId) => userId == StudentId ? TutorUserId : StudentId;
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
    public Task<ClassroomSessionInfo?> FindForMemberAsync(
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
                sub.Name
            ),
            cancellationToken
        );

    public bool IsWithinWindow(ClassroomSessionInfo session, DateTimeOffset now) =>
        now >= settings.JoinFrom(session.StartsAt) && now <= settings.JoinUntil(session.EndsAt);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(
        ClassroomSessionInfo session,
        CancellationToken cancellationToken
    )
    {
        var found = await users.GetByIdsAsync(
            [session.StudentId, session.TutorUserId],
            cancellationToken
        );
        return found.ToDictionary(p => p.Key, p => p.Value.FullName);
    }
}

/// <summary>
/// Ảnh chụp bảng trắng dạng JSON <c>{"version":1,"strokes":[...]}</c> (R10): lưu vào <c>whiteboard_snapshots</c> và nạp
/// lại ảnh chụp mới nhất khi phòng được mở lại. Ảnh chụp mới nhất là loại <c>Cleared</c> (nét trước khi xoá) ⇒ bảng trống.
/// </summary>
public sealed partial class WhiteboardSnapshots(
    IAppDbContext db,
    IQueryExecutor executor,
    TimeProvider time,
    ILogger<WhiteboardSnapshots> logger
)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<WhiteboardSnapshot> SaveAsync(
        Guid sessionId,
        Guid createdBy,
        WhiteboardSnapshotReason reason,
        IReadOnlyList<StrokeDto> strokes,
        CancellationToken cancellationToken
    )
    {
        var snapshot = WhiteboardSnapshot.Create(
            sessionId,
            createdBy,
            reason,
            JsonSerializer.Serialize(new WhiteboardDocument(1, strokes), Json),
            strokes.Count,
            time.GetUtcNow()
        );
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
            await SaveAsync(sessionId, createdBy, reason, strokes, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSaveFailed(logger, ex, sessionId);
            return false;
        }
    }

    public async Task<IReadOnlyList<StrokeDto>> LoadLatestAsync(
        Guid sessionId,
        CancellationToken cancellationToken
    )
    {
        var latest = await executor.FirstOrDefaultAsync(
            db.WhiteboardSnapshots.Where(s => s.BookingSessionId == sessionId)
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

    private sealed record WhiteboardDocument(int Version, IReadOnlyList<StrokeDto> Strokes);
}

/// <summary>Sinh link phòng dự phòng: gốc cấu hình + tên phòng ngẫu nhiên 128 bit (khó đoán).</summary>
public static class MeetingRoomName
{
    public static string NewUrl(string baseUrl) =>
        baseUrl + "tp-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
}
