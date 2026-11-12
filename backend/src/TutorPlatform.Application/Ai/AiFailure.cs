namespace TutorPlatform.Application.Ai;

/// <summary>Phân loại lỗi dùng chung: lỗi mạng tới máy chạy mô hình khác lỗi cục bộ (đọc file, CSDL, dữ liệu sai).</summary>
public static class AiFailure
{
    /// <summary>
    /// Ngoại lệ (hoặc nguyên nhân bên trong) là lỗi kết nối/IO. CHỈ gọi quanh lệnh gọi tới Ollama: <see cref="IOException"/> từ
    /// đọc file hay CSDL không có nghĩa là Ollama sập.
    /// </summary>
    public static bool IsConnectionFailure(Exception ex, bool includeTaskCanceled = false)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (
                e
                    is HttpRequestException
                        or System.Net.Sockets.SocketException
                        or IOException
                        or TimeoutException
                || (includeTaskCanceled && e is TaskCanceledException)
            )
            {
                return true;
            }
        }

        return false;
    }
}
