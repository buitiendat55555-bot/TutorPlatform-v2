namespace TutorPlatform.Domain.Notifications;

/// <summary>Loại thông báo (R5) — nội dung tiếng Việt dựng từ resx theo loại; lưu dạng chuỗi.</summary>
public enum NotificationType
{
    /// <summary>Gia sư: có lịch đặt mới đã thanh toán, chờ xác nhận.</summary>
    BookingPaid = 0,
    BookingConfirmed = 1,
    BookingRejected = 2,
    BookingCancelled = 3,
    BookingExpired = 4,
    SessionReminder = 5,
    SessionAutoCompleted = 6,
    PayoutReleased = 7,
    DisputeOpened = 8,
    DisputeResolved = 9,
    WithdrawalPaid = 10,
    WithdrawalRejected = 11,
    TutorProfileApproved = 12,
    TutorProfileRejected = 13,

    /// <summary>Tin nhắn mới khi người nhận không mở kết nối chat.</summary>
    NewMessage = 14,

    /// <summary>Tài liệu học đã xử lý xong, dùng được cho trợ giảng.</summary>
    DocumentProcessed = 15,

    /// <summary>Tài liệu học không xử lý được.</summary>
    DocumentFailed = 16,

    /// <summary>Nhận huy hiệu mới (gamification).</summary>
    BadgeEarned = 17,

    /// <summary>Học viên: gia sư vừa giao bài tập mới.</summary>
    AssignmentAssigned = 18,

    /// <summary>Gia sư: học viên vừa nộp (hoặc nộp lại) bài tập.</summary>
    AssignmentSubmitted = 19,

    /// <summary>Học viên: gia sư đã chấm điểm cuối bài tập.</summary>
    AssignmentGraded = 20,

    /// <summary>Học viên: gia sư huỷ lớp học nhóm mình đã giữ chỗ (Đợt 3).</summary>
    GroupClassCancelled = 22,

    /// <summary>Học viên: tóm tắt buổi học tự động (từ lời giảng đã chép) đã sẵn sàng (Đợt 2).</summary>
    LectureSummaryReady = 21,

    /// <summary>Học viên: bài ôn từ buổi học (soạn nền) đã xong (Đợt 8).</summary>
    SessionReviewReady = 23,

    /// <summary>Học viên: không soạn được bài ôn từ buổi học (Đợt 8) — kèm lý do.</summary>
    SessionReviewFailed = 24,
}
