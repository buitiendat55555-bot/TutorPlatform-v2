namespace TutorPlatform.Application.Common.Results;

/// <summary>Loại lỗi nghiệp vụ; lớp Api ánh xạ sang mã HTTP (400, 404, 409, 401, 403, 500, 429).</summary>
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
}
