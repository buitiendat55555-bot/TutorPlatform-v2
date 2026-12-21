using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Classroom;

/// <summary>
/// Một đoạn lời giảng của gia sư đã được chép thành chữ bằng Whisper chạy cục bộ (Đợt 2): khoảng thời gian nói
/// [<see cref="StartedAt"/>, <see cref="EndedAt"/>] theo giờ server (UTC) và văn bản. Âm thanh gốc KHÔNG được lưu — chỉ giữ
/// chữ, dùng cho "Em chưa hiểu" và tóm tắt buổi học. Bất biến sau khi tạo.
/// </summary>
public sealed class LectureSegment : Entity
{
    /// <summary>Độ dài văn bản tối đa của một đoạn (khúc ≤ 30 giây nói không vượt quá con số này).</summary>
    public const int TextMaxLength = 4000;

    /// <summary>Thời lượng tối đa một đoạn.</summary>
    public static readonly TimeSpan MaxDuration = TimeSpan.FromSeconds(60);

    private LectureSegment() { }

    private LectureSegment(
        ClassroomRoomRef room,
        Guid speakerUserId,
        DateTimeOffset startedAt,
        DateTimeOffset endedAt,
        string text,
        DateTimeOffset createdAt
    )
    {
        BookingSessionId = room.BookingSessionId;
        GroupClassId = room.GroupClassId;
        SpeakerUserId = speakerUserId;
        StartedAt = startedAt;
        EndedAt = endedAt;
        Text = text;
        CreatedAt = createdAt;
    }

    /// <summary>Buổi 1-1 của phòng (<c>null</c> nếu là lớp nhóm).</summary>
    public Guid? BookingSessionId { get; private set; }

    /// <summary>Buổi học nhóm của phòng (<c>null</c> nếu là buổi 1-1).</summary>
    public Guid? GroupClassId { get; private set; }

    /// <summary>Id phòng học (buổi 1-1 hoặc lớp nhóm).</summary>
    public Guid RoomId => BookingSessionId ?? GroupClassId ?? Guid.Empty;

    /// <summary>Người nói (gia sư của buổi, <c>users.id</c>).</summary>
    public Guid SpeakerUserId { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    public DateTimeOffset EndedAt { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Đoạn lời giảng của buổi 1-1.</summary>
    public static LectureSegment Create(
        Guid bookingSessionId,
        Guid speakerUserId,
        DateTimeOffset startedAt,
        DateTimeOffset endedAt,
        string? text,
        DateTimeOffset now
    ) =>
        Create(
            ClassroomRoomRef.Session(bookingSessionId),
            speakerUserId,
            startedAt,
            endedAt,
            text,
            now
        );

    public static LectureSegment Create(
        ClassroomRoomRef room,
        Guid speakerUserId,
        DateTimeOffset startedAt,
        DateTimeOffset endedAt,
        string? text,
        DateTimeOffset now
    )
    {
        const string code = "classroom.invalid_lecture_segment";
        DomainGuard.NotEmpty(room.Id, code, DomainMessages.ClassroomInvalidLectureSegment);
        DomainGuard.NotEmpty(speakerUserId, code, DomainMessages.ClassroomInvalidLectureSegment);
        var body = DomainGuard.RequiredText(
            text,
            TextMaxLength,
            code,
            DomainMessages.ClassroomInvalidLectureSegment
        );
        if (endedAt <= startedAt || endedAt - startedAt > MaxDuration)
        {
            throw new DomainException(code, DomainMessages.ClassroomInvalidLectureSegment);
        }

        return new LectureSegment(
            room,
            speakerUserId,
            startedAt.ToUniversalTime(),
            endedAt.ToUniversalTime(),
            body,
            now.ToUniversalTime()
        );
    }
}
