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

    /// <summary>Chỉ gia sư của buổi được đặt ngưỡng nhắc treo máy.</summary>
    public static Error AttendanceTutorOnly { get; } =
        Error.Forbidden("classroom.attendance_tutor_only", Messages.ClassroomAttendanceTutorOnly);

    /// <summary>Gia sư không gửi báo cáo treo máy.</summary>
    public static Error AttendanceStudentsOnly { get; } =
        Error.Forbidden(
            "classroom.attendance_students_only",
            Messages.ClassroomAttendanceStudentsOnly
        );

    /// <summary>Chỉ gia sư của booking được bật/tắt và tải lời giảng.</summary>
    public static Error LectureTutorOnly { get; } =
        Error.Forbidden("classroom.lecture_tutor_only", Messages.ClassroomLectureTutorOnly);

    /// <summary>Tải khúc lời giảng khi gia sư chưa bật ghi trong phòng (hoặc phòng đã đóng).</summary>
    public static Error LectureNotRecording { get; } =
        Error.Validation("classroom.lecture_not_recording", Messages.ClassroomLectureNotRecording);

    public static Error LectureEmpty { get; } =
        Error.Conflict("classroom.lecture_empty", Messages.ClassroomLectureEmpty);

    /// <summary>Cảm xúc không dành cho vai trò này (gia sư chỉ được hạ tay học viên).</summary>
    public static Error ReactionNotAllowed { get; } =
        Error.Forbidden("classroom.reaction_not_allowed", Messages.ClassroomReactionNotAllowed);

    /// <summary>Chỉ gia sư của buổi được bắt đầu/dừng kiểm tra nhanh.</summary>
    public static Error LiveQuizTutorOnly { get; } =
        Error.Forbidden("classroom.live_quiz_tutor_only", Messages.ClassroomLiveQuizTutorOnly);

    /// <summary>Gia sư không trả lời kiểm tra nhanh.</summary>
    public static Error LiveQuizStudentsOnly { get; } =
        Error.Forbidden(
            "classroom.live_quiz_students_only",
            Messages.ClassroomLiveQuizStudentsOnly
        );

    /// <summary>Đang soạn hoặc đang chạy một lần kiểm tra nhanh khác trong phòng.</summary>
    public static Error LiveQuizActive { get; } =
        Error.Conflict("classroom.live_quiz_active", Messages.ClassroomLiveQuizActive);

    /// <summary>Chưa có lời giảng 10 phút gần đây, tài liệu hay chữ trên bảng trắng để soạn câu hỏi.</summary>
    public static Error LiveQuizNoSource { get; } =
        Error.Validation("classroom.live_quiz_no_source", Messages.ClassroomLiveQuizNoSource);

    public static Error LiveQuizNotFound { get; } =
        Error.NotFound("classroom.live_quiz_not_found", Messages.ClassroomLiveQuizNotFound);

    /// <summary>Câu chưa mở hoặc đã hết giờ.</summary>
    public static Error LiveQuizNotOpen { get; } =
        Error.Validation("classroom.live_quiz_not_open", Messages.ClassroomLiveQuizNotOpen);

    public static Error LiveQuizAlreadyAnswered { get; } =
        Error.Conflict(
            "classroom.live_quiz_already_answered",
            Messages.ClassroomLiveQuizAlreadyAnswered
        );

    public static Error LiveQuizInvalidChoice { get; } =
        Error.Validation(
            "classroom.live_quiz_invalid_choice",
            Messages.ClassroomLiveQuizInvalidChoice
        );

    /// <summary>Người này đã mở đủ <see cref="ClassroomSettings.MaxConnectionsPerUserInRoom"/> kết nối trong phòng.</summary>
    public static Error TooManyConnections { get; } =
        Error.TooManyRequests(
            "classroom.too_many_connections",
            Messages.ClassroomTooManyConnections
        );

    // Đợt 16 — khách vào lớp bằng mã QR.
    public static Error GuestTutorOnly { get; } =
        Error.Forbidden("classroom.guest_tutor_only", Messages.ClassroomGuestTutorOnly);

    /// <summary>Mã sai, hết hạn hoặc đã thu hồi (cùng một lỗi để không lộ mã nào đang tồn tại).</summary>
    public static Error GuestInviteNotFound { get; } =
        Error.NotFound("classroom.guest_invite_not_found", Messages.ClassroomGuestInviteNotFound);

    public static Error GuestInviteFull { get; } =
        Error.Conflict("classroom.guest_invite_full", Messages.ClassroomGuestInviteFull);

    public static Error GuestUnauthorized { get; } =
        Error.Unauthorized("classroom.guest_unauthorized", Messages.ClassroomGuestUnauthorized);

    public static Error GuestReactionNotAllowed { get; } =
        Error.Validation(
            "classroom.guest_reaction_not_allowed",
            Messages.ClassroomGuestReactionNotAllowed
        );

    public static Error QnaQuestionInvalid { get; } =
        Error.Validation("classroom.qna_question_invalid", Messages.ClassroomQnaQuestionInvalid);

    public static Error QnaTooFast { get; } =
        Error.Conflict("classroom.qna_too_fast", Messages.ClassroomQnaTooFast);

    public static Error QnaFull { get; } =
        Error.Conflict("classroom.qna_full", Messages.ClassroomQnaFull);

    public static Error QnaQuestionNotFound { get; } =
        Error.NotFound("classroom.qna_question_not_found", Messages.ClassroomQnaQuestionNotFound);

    public static Error QnaTutorOnly { get; } =
        Error.Forbidden("classroom.qna_tutor_only", Messages.ClassroomQnaTutorOnly);

    public static Error QnaStudentsOnly { get; } =
        Error.Forbidden("classroom.qna_students_only", Messages.ClassroomQnaStudentsOnly);

    public static Error PollInvalid { get; } =
        Error.Validation("classroom.poll_invalid", Messages.ClassroomPollInvalid);

    public static Error PollNotFound { get; } =
        Error.NotFound("classroom.poll_not_found", Messages.ClassroomPollNotFound);

    public static Error PollClosed { get; } =
        Error.Conflict("classroom.poll_closed", Messages.ClassroomPollClosed);

    public static Error PollTutorOnly { get; } =
        Error.Forbidden("classroom.poll_tutor_only", Messages.ClassroomPollTutorOnly);

    public static Error PollStudentsOnly { get; } =
        Error.Forbidden("classroom.poll_students_only", Messages.ClassroomPollStudentsOnly);
}
