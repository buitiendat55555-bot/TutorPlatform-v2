using System.Threading.Channels;
using Mediator;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Speech;
using TutorPlatform.Application.Ai.Text;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Classroom;

namespace TutorPlatform.Application.Classroom;

// Ghi lời giảng (Đợt 2, docs/plans/dot-2-loi-giang-whisper.md T2): gia sư bật ghi trong phòng (hub), điện thoại gia sư tải
// từng khúc WAV ngắn lên REST, khúc vào hàng đợi trong bộ nhớ, worker nền chép bằng Whisper cục bộ thành LectureSegment.
// Âm thanh KHÔNG được lưu (chỉ nằm trong hàng đợi tới khi chép xong); khởi động lại API thì mất các khúc chưa chép.

/// <summary>
/// Một khúc âm thanh chờ chép: PCM 16-bit 16 kHz mono, mốc thời gian theo giờ server. <see cref="Prompt"/> là câu mồi Whisper
/// theo môn và chủ đề của buổi (<see cref="WhisperPrompts.ForLecture"/>, Đợt 15).
/// </summary>
public sealed record LectureChunk(
    Guid SessionId,
    Guid SpeakerUserId,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    ReadOnlyMemory<byte> Pcm,
    bool IsGroup = false,
    string? Prompt = null
);

/// <summary>Hàng đợi khúc lời giảng chờ chép (singleton).</summary>
public interface ILectureChunkChannel
{
    /// <summary><c>false</c> nếu hàng đợi đầy (máy chép không kịp) — bên gọi trả <c>ai.busy</c> để client gửi lại sau.</summary>
    bool TryEnqueue(LectureChunk chunk);

    IAsyncEnumerable<LectureChunk> ReadAllAsync(CancellationToken cancellationToken);
}

/// <inheritdoc />
public sealed class LectureChunkChannel : ILectureChunkChannel
{
    /// <summary>Số khúc chờ tối đa (~5 phút lời giảng với khúc 15 giây).</summary>
    public const int Capacity = 20;

    private readonly Channel<LectureChunk> _channel = Channel.CreateBounded<LectureChunk>(
        new BoundedChannelOptions(Capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
        }
    );

    public bool TryEnqueue(LectureChunk chunk) => _channel.Writer.TryWrite(chunk);

    public IAsyncEnumerable<LectureChunk> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

/// <summary>Đoạn lời giảng đã chép (REST + sự kiện <c>LectureSegmentAdded</c>).</summary>
public sealed record LectureSegmentDto(
    Guid Id,
    Guid SessionId,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    string Text
);

/// <summary>Kết quả tải khúc: đã nhận vào hàng đợi (202), mốc thời gian server gán.</summary>
public sealed record LectureChunkAcceptedDto(DateTimeOffset StartedAt, DateTimeOffset EndedAt);

/// <summary>Sự kiện <c>LectureRecordingChanged</c>: gia sư bật/tắt ghi lời giảng (mọi kết nối trong phòng).</summary>
public sealed record LectureRecordingDto(Guid SessionId, bool Recording);

public static class LectureLimits
{
    /// <summary>Thời lượng tối đa một khúc (giây).</summary>
    public const int MaxChunkSeconds = 30;

    /// <summary>Dung lượng tối đa một khúc: 30 giây PCM16 16 kHz + tiêu đề WAV.</summary>
    public const long MaxChunkBytes = MaxChunkSeconds * WavInfo.BytesPerSecond + 4096;

    /// <summary>Khúc ngắn hơn ngưỡng này (vd. chỉ tiếng lạch cạch khi tắt ghi) bỏ qua, không chép.</summary>
    public const long MinChunkMs = 800;
}

/// <summary>
/// <c>SetLectureRecording</c> (hub): chỉ gia sư của booking, đã vào phòng bằng chính kết nối này. Trạng thái nằm trong bộ
/// nhớ phòng; người vào sau nhận trong <c>JoinSession.lectureRecording</c>.
/// </summary>
public sealed record SetLectureRecordingCommand(Guid SessionId, string ConnectionId, bool Recording)
    : ICommand<Result<LectureRecordingDto>>;

public sealed class SetLectureRecordingCommandHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore store
) : ICommandHandler<SetLectureRecordingCommand, Result<LectureRecordingDto>>
{
    public async ValueTask<Result<LectureRecordingDto>> Handle(
        SetLectureRecordingCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Control,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        if (store.TutorOf(command.SessionId) != member.Value.UserId)
        {
            return ClassroomErrors.LectureTutorOnly;
        }

        return store.SetLectureRecording(command.ConnectionId, command.SessionId, command.Recording)
            ? new LectureRecordingDto(command.SessionId, command.Recording)
            : ClassroomErrors.NotJoined;
    }
}

/// <summary>
/// <c>POST /api/classroom/sessions/{id}/lecture/chunks</c>: gia sư của booking (khác ⇒ 404/403), buổi còn hiệu lực và trong
/// cửa sổ giờ, đang bật ghi, Whisper dùng được; WAV PCM 16 kHz mono ≤ 30 giây; ≤ 1 khúc mỗi 3 giây. Mốc thời gian do
/// server gán (lúc nhận = lúc kết thúc khúc) — không tin đồng hồ máy khách.
/// </summary>
public sealed record UploadLectureChunkCommand(Guid SessionId, ReadOnlyMemory<byte> Audio)
    : ICommand<Result<LectureChunkAcceptedDto>>;

public sealed class UploadLectureChunkCommandHandler(
    ClassroomAccess access,
    IWhiteboardStore store,
    ClassroomRateLimiter limiter,
    ISpeechToText speech,
    ILectureChunkChannel queue,
    ICurrentUser currentUser,
    TimeProvider time
) : ICommandHandler<UploadLectureChunkCommand, Result<LectureChunkAcceptedDto>>
{
    public async ValueTask<Result<LectureChunkAcceptedDto>> Handle(
        UploadLectureChunkCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var session = await access.FindForMemberAsync(command.SessionId, userId, cancellationToken);
        if (session is null)
        {
            return ClassroomErrors.SessionNotFound;
        }

        if (session.TutorUserId != userId)
        {
            return ClassroomErrors.LectureTutorOnly;
        }

        if (!session.IsAvailable)
        {
            return ClassroomErrors.SessionUnavailable;
        }

        var now = time.GetUtcNow();
        if (!access.IsWithinWindow(session, now))
        {
            return ClassroomErrors.OutsideWindow;
        }

        if (!store.LectureRecordingOf(command.SessionId))
        {
            return ClassroomErrors.LectureNotRecording;
        }

        if (!speech.IsAvailable)
        {
            return AiErrors.SpeechUnavailable;
        }

        var wav = WavHeader.Parse(
            command.Audio.Span,
            LectureLimits.MaxChunkSeconds,
            LectureLimits.MaxChunkBytes
        );
        if (wav.IsFailure)
        {
            return wav.Error;
        }

        if (!limiter.TryAcquire(userId, command.SessionId, ClassroomEventKind.Lecture))
        {
            return ClassroomErrors.RateLimited;
        }

        var started = now - TimeSpan.FromMilliseconds(wav.Value.DurationMs);
        var accepted = new LectureChunkAcceptedDto(started, now);
        if (wav.Value.DurationMs < LectureLimits.MinChunkMs)
        {
            return accepted;
        }

        // Sao chép phần PCM: bộ đệm của request không sống tới lúc worker xử lý.
        var pcm = command.Audio.Slice(wav.Value.DataOffset, wav.Value.DataLength).ToArray();
        return queue.TryEnqueue(
            new LectureChunk(
                command.SessionId,
                userId,
                started,
                now,
                pcm,
                session.IsGroup,
                WhisperPrompts.ForLecture(session.SubjectName, session.GroupTitle)
            )
        )
            ? accepted
            : AiErrors.Busy;
    }
}

/// <summary>
/// Worker nền gọi cho từng khúc: chép bằng <see cref="ISpeechToText"/>, lưu <see cref="LectureSegment"/> (bỏ khúc im lặng) và
/// phát <c>LectureSegmentAdded</c> cho phòng (phụ đề trực tiếp) sau khi lưu. Trả đoạn đã lưu hoặc <c>null</c>.
/// </summary>
public sealed record TranscribeLectureChunkCommand(LectureChunk Chunk)
    : ICommand<Result<LectureSegmentDto?>>;

public sealed class TranscribeLectureChunkCommandHandler(
    ISpeechToText speech,
    IAppDbContext db,
    IRealtimePublisher realtime,
    TimeProvider time
) : ICommandHandler<TranscribeLectureChunkCommand, Result<LectureSegmentDto?>>
{
    public async ValueTask<Result<LectureSegmentDto?>> Handle(
        TranscribeLectureChunkCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var chunk = command.Chunk;
        var text = await speech.TranscribeAsync(chunk.Pcm, chunk.Prompt, cancellationToken);
        if (text.IsFailure)
        {
            return text.Error;
        }

        // Đợt 8: "đen ta" → Δ, "x bình phương" → x²... trước khi lưu (lời giảng, tóm tắt, bài ôn dùng chung bản chuẩn hoá).
        var body = MathTerms.Normalize(text.Value.Trim());
        if (body.Length == 0)
        {
            return (LectureSegmentDto?)null;
        }

        if (body.Length > LectureSegment.TextMaxLength)
        {
            body = body[..LectureSegment.TextMaxLength];
        }

        var segment = LectureSegment.Create(
            new ClassroomRoomRef(chunk.SessionId, chunk.IsGroup),
            chunk.SpeakerUserId,
            chunk.StartedAt,
            chunk.EndedAt,
            body,
            time.GetUtcNow()
        );
        db.Add(segment);
        var dto = new LectureSegmentDto(
            segment.Id,
            segment.RoomId,
            segment.StartedAt,
            segment.EndedAt,
            segment.Text
        );
        realtime.ToGroup(
            RealtimeGroups.ClassroomSession(chunk.SessionId),
            RealtimeEvents.LectureSegmentAdded,
            dto
        );
        await db.SaveChangesAsync(cancellationToken);
        return dto;
    }
}

/// <summary>
/// <c>GET /api/classroom/sessions/{id}/lecture</c>: các đoạn lời giảng của buổi theo thứ tự nói (cả hai người của booking xem
/// được; người ngoài ⇒ 404). <see cref="Since"/> để lấy phần mới (phụ đề khi nối lại).
/// </summary>
public sealed record GetLectureSegmentsQuery(Guid SessionId, DateTimeOffset? Since = null)
    : IQuery<Result<IReadOnlyList<LectureSegmentDto>>>;

public sealed class GetLectureSegmentsQueryHandler(
    ClassroomAccess access,
    IAppDbContext db,
    IQueryExecutor query,
    ICurrentUser currentUser
) : IQueryHandler<GetLectureSegmentsQuery, Result<IReadOnlyList<LectureSegmentDto>>>
{
    /// <summary>Trần số đoạn trả về (~3 giờ lời giảng với khúc 15 giây).</summary>
    public const int MaxSegments = 800;

    public async ValueTask<Result<IReadOnlyList<LectureSegmentDto>>> Handle(
        GetLectureSegmentsQuery request,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (await access.FindForMemberAsync(request.SessionId, userId, cancellationToken) is null)
        {
            return ClassroomErrors.SessionNotFound;
        }

        var segments = db.LectureSegments.Where(s =>
            s.BookingSessionId == request.SessionId || s.GroupClassId == request.SessionId
        );
        if (request.Since is { } since)
        {
            segments = segments.Where(s => s.StartedAt >= since);
        }

        var list = await query.ToListAsync(
            segments
                .OrderBy(s => s.StartedAt)
                .ThenBy(s => s.Id)
                .Take(MaxSegments)
                .Select(s => new LectureSegmentDto(
                    s.Id,
                    request.SessionId,
                    s.StartedAt,
                    s.EndedAt,
                    s.Text
                )),
            cancellationToken
        );
        return list;
    }
}

/// <summary>
/// Lời giảng gần nhất cho nút "Em chưa hiểu" (Đợt 2 T4): các đoạn kết thúc trong <see cref="Window"/> trở lại, cũ trước, giữ
/// tối đa <see cref="MaxChars"/> ký tự cuối. Chỉ thành viên của buổi, và (khi có) hội thoại AI phải gắn đúng booking của buổi.
/// </summary>
public sealed class LectureExcerpts(
    ClassroomAccess access,
    IAppDbContext db,
    IQueryExecutor query,
    TimeProvider time
)
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(3);

    /// <summary>~3 phút nói tiếng Việt (~450–600 từ); giữ prompt dưới ngân sách ngữ cảnh của model cục bộ.</summary>
    public const int MaxChars = 2400;

    public async Task<Result<string>> RecentAsync(
        Guid sessionId,
        Guid userId,
        Guid? conversationBookingId,
        CancellationToken cancellationToken
    )
    {
        var session = await access.FindForMemberAsync(sessionId, userId, cancellationToken);
        // Buổi 1-1: hội thoại phải gắn đúng booking. Lớp nhóm (không có booking): hội thoại riêng không gắn booking.
        if (
            session is null
            || (
                session.IsGroup
                    ? conversationBookingId is not null
                    : conversationBookingId != session.BookingId
            )
        )
        {
            return ClassroomErrors.SessionNotFound;
        }

        var from = time.GetUtcNow() - Window;
        var texts = await query.ToListAsync(
            db.LectureSegments.Where(s =>
                    (s.BookingSessionId == sessionId || s.GroupClassId == sessionId)
                    && s.EndedAt >= from
                )
                .OrderBy(s => s.StartedAt)
                .ThenBy(s => s.Id)
                .Select(s => s.Text),
            cancellationToken
        );
        return Trim(MathTerms.Normalize(string.Join(' ', texts)));
    }

    /// <summary>
    /// Lời giảng của phòng kết thúc trong <paramref name="window"/> trở lại (cũ trước), giữ tối đa <paramref name="maxChars"/>
    /// ký tự cuối. Không kiểm quyền: người gọi đã kiểm (kiểm tra nhanh trong lớp, Đợt 4).
    /// </summary>
    public async Task<string> SinceAsync(
        Guid roomId,
        TimeSpan window,
        int maxChars,
        CancellationToken cancellationToken
    )
    {
        var from = time.GetUtcNow() - window;
        var texts = await query.ToListAsync(
            db.LectureSegments.Where(s =>
                    (s.BookingSessionId == roomId || s.GroupClassId == roomId) && s.EndedAt >= from
                )
                .OrderBy(s => s.StartedAt)
                .ThenBy(s => s.Id)
                .Select(s => s.Text),
            cancellationToken
        );
        return Trim(MathTerms.Normalize(string.Join(' ', texts)), maxChars);
    }

    /// <summary>Giữ phần cuối (mới nhất), cắt ở ranh giới từ.</summary>
    public static string Trim(string transcript) => Trim(transcript, MaxChars);

    /// <summary>Như <see cref="Trim(string)"/> với trần <paramref name="maxChars"/>.</summary>
    public static string Trim(string transcript, int maxChars)
    {
        ArgumentNullException.ThrowIfNull(transcript);
        if (transcript.Length <= maxChars)
        {
            return transcript;
        }

        var tail = transcript[^maxChars..];
        var space = tail.IndexOf(' ', StringComparison.Ordinal);
        return space is > 0 and < 40 ? tail[(space + 1)..] : tail;
    }
}

/// <summary>
/// Job dọn (Đợt 2 T6): xoá lời giảng đã chép quá <see cref="RetentionDays"/> ngày (quyền riêng tư — tóm tắt đã tạo vẫn
/// giữ). Trả số đoạn đã xoá.
/// </summary>
public sealed record PurgeOldLecturesCommand(int BatchSize = 500) : ICommand<int>;

public sealed class PurgeOldLecturesCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    TimeProvider time
) : ICommandHandler<PurgeOldLecturesCommand, int>
{
    public const int RetentionDays = 30;

    public async ValueTask<int> Handle(
        PurgeOldLecturesCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var cutoff = time.GetUtcNow().AddDays(-RetentionDays);
        var stale = await executor.ToListAsync(
            db.LectureSegments.Where(s => s.CreatedAt < cutoff)
                .OrderBy(s => s.CreatedAt)
                .Take(Math.Max(1, command.BatchSize)),
            cancellationToken
        );
        foreach (var segment in stale)
        {
            db.Remove(segment);
        }

        if (stale.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return stale.Count;
    }
}
