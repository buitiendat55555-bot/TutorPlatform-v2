using Microsoft.Extensions.Logging;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>Log của hạ tầng AI — chỉ mã và số liệu, không có nội dung người dùng.</summary>
internal static partial class AiLog
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Thăm dò máy chạy mô hình lỗi: {ExceptionType}"
    )]
    public static partial void ProbeFailed(ILogger logger, string exceptionType);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Ngắt mạch AI mở {Seconds} giây sau {Count} lỗi kết nối liên tiếp"
    )]
    public static partial void CircuitOpened(ILogger logger, double seconds, int count);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Khởi động nóng model (chat hoặc embedding): HTTP {Status}"
    )]
    public static partial void WarmedUp(ILogger logger, System.Net.HttpStatusCode status);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Không khởi động nóng được model chat (Ollama chưa bật?): {ExceptionType}"
    )]
    public static partial void WarmupFailed(ILogger logger, string exceptionType);
}
