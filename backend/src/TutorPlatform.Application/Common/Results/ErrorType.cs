namespace TutorPlatform.Application.Common.Results;

/// <summary>Loại lỗi nghiệp vụ; lớp Api ánh xạ sang mã HTTP (400, 404, 409, 401, 403, 500, 429, 503).</summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    Failure,

    /// <summary>Vượt giới hạn tần suất do use case tự kiểm (vd. gửi tin nhắn chat — dùng chung REST và hub).</summary>
    TooManyRequests,

    /// <summary>Dịch vụ phụ thuộc chưa sẵn sàng (vd. máy chạy mô hình AI tắt/bận) — 503, có thể kèm <c>Retry-After</c>.</summary>
    ServiceUnavailable,

    /// <summary>Dịch vụ phụ thuộc trả kết quả không dùng được (vd. AI sinh JSON sai schema sau mọi lần thử lại) — 502.</summary>
    BadGateway,
}
