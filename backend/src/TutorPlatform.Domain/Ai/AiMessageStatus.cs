namespace TutorPlatform.Domain.Ai;

/// <summary>Kết cục của một tin nhắn do trợ giảng sinh ra.</summary>
public enum AiMessageStatus
{
    /// <summary>Sinh xong bình thường.</summary>
    Completed = 0,

    /// <summary>Người dùng ngắt giữa chừng; giữ phần đã có.</summary>
    Cancelled = 1,

    /// <summary>Hết thời hạn (chờ token đầu hoặc tổng thời gian); giữ phần đã có.</summary>
    TimedOut = 2,

    /// <summary>Lỗi (mất kết nối tới máy chạy mô hình, lỗi nội bộ).</summary>
    Failed = 3,

    /// <summary>Bộ lọc đầu ra chặn; không lưu nội dung bị chặn.</summary>
    Moderated = 4,
}
