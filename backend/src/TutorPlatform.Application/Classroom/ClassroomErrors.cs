using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Classroom;

/// <summary>
/// Lỗi phòng học (<c>classroom.*</c>). Buổi không tồn tại hoặc người gọi không phải học viên/gia sư của booking ⇒ cùng
/// <see cref="SessionNotFound"/> (chống IDOR). Hub chỉ trả mã lỗi qua <c>HubException</c>.
/// </summary>
public static class ClassroomErrors
{
    public static Error SessionNotFound { get; } =
        Error.NotFound("classroom.session_not_found", Messages.ClassroomSessionNotFound);

    /// <summary>Booking chưa/không còn <c>Confirmed</c> hoặc buổi không còn <c>Scheduled</c>.</summary>
    public static Error SessionUnavailable { get; } =
        Error.Validation("classroom.session_unavailable", Messages.ClassroomSessionUnavailable);

    public static Error OutsideWindow { get; } =
        Error.Validation("classroom.outside_window", Messages.ClassroomOutsideWindow);

    /// <summary>Kết nối chưa vào phòng của buổi này (gọi phương thức trong phòng trước <c>JoinSession</c>).</summary>
    public static Error NotJoined { get; } =
        Error.Validation("classroom.not_joined", Messages.ClassroomNotJoined);

    /// <summary>Kết nối đã ở phòng của buổi khác (mỗi kết nối một phòng).</summary>
    public static Error AlreadyInAnotherSession { get; } =
        Error.Conflict("classroom.already_in_session", Messages.ClassroomAlreadyInSession);

    public static Error DuplicateStroke { get; } =
        Error.Conflict("classroom.duplicate_stroke", Messages.ClassroomDuplicateStroke);

    public static Error BoardFull { get; } =
        Error.Validation("classroom.board_full", Messages.ClassroomBoardFull);

    public static Error StrokeNotFound { get; } =
        Error.NotFound("classroom.stroke_not_found", Messages.ClassroomStrokeNotFound);

    public static Error RateLimited { get; } =
        Error.TooManyRequests("classroom.rate_limited", Messages.ClassroomRateLimited);

    /// <summary>Ảnh chụp vượt <see cref="ClassroomSettings.MaxSnapshotBytes"/>.</summary>
    public static Error SnapshotTooLarge { get; } =
        Error.Validation("classroom.snapshot_too_large", Messages.ClassroomSnapshotTooLarge);

    /// <summary>Chỉ gia sư của booking được đặt/dừng đồng hồ giải lao.</summary>
    public static Error TutorOnly { get; } =
        Error.Forbidden("classroom.tutor_only", Messages.ClassroomTutorOnly);

    /// <summary>Chỉ gia sư của booking được bật/tắt và tải lời giảng.</summary>
    public static Error LectureTutorOnly { get; } =
        Error.Forbidden("classroom.lecture_tutor_only", Messages.ClassroomLectureTutorOnly);

    /// <summary>Tải khúc lời giảng khi gia sư chưa bật ghi trong phòng (hoặc phòng đã đóng).</summary>
    public static Error LectureNotRecording { get; } =
        Error.Validation("classroom.lecture_not_recording", Messages.ClassroomLectureNotRecording);

    /// <summary>Cảm xúc không dành cho vai trò này (gia sư chỉ được hạ tay học viên).</summary>
    public static Error ReactionNotAllowed { get; } =
        Error.Forbidden("classroom.reaction_not_allowed", Messages.ClassroomReactionNotAllowed);

    /// <summary>Người này đã mở đủ <see cref="ClassroomSettings.MaxConnectionsPerUserInRoom"/> kết nối trong phòng.</summary>
    public static Error TooManyConnections { get; } =
        Error.TooManyRequests(
            "classroom.too_many_connections",
            Messages.ClassroomTooManyConnections
        );
}
