namespace TutorPlatform.Application.Ai.Abstractions;

/// <summary>Ảnh chụp tình trạng AI tại một thời điểm.</summary>
/// <param name="Enabled">Provider khác <see cref="AiProviderKind.Disabled"/>.</param>
/// <param name="Reachable">Gọi được tới máy chạy mô hình.</param>
/// <param name="ChatModelReady">Model chat đã được tải trên máy.</param>
/// <param name="EmbeddingModelReady">Model embedding đã được tải trên máy.</param>
/// <param name="CircuitOpen">Ngắt mạch đang mở (nhiều lỗi kết nối liên tiếp) — từ chối ngay, không chờ timeout.</param>
/// <param name="Provider">Tên provider (Ollama/Fake/Disabled).</param>
/// <param name="ChatModel">Tên model chat cấu hình.</param>
/// <param name="EmbeddingModel">Tên model embedding cấu hình.</param>
/// <param name="CheckedAt">Thời điểm thăm dò gần nhất.</param>
public sealed record AiAvailabilitySnapshot(
    bool Enabled,
    bool Reachable,
    bool ChatModelReady,
    bool EmbeddingModelReady,
    bool CircuitOpen,
    string Provider,
    string ChatModel,
    string EmbeddingModel,
    DateTimeOffset CheckedAt
)
{
    /// <summary>Chat dùng được ngay.</summary>
    public bool ChatAvailable => Enabled && Reachable && ChatModelReady && !CircuitOpen;

    /// <summary>Embedding (RAG, gợi ý gia sư) dùng được ngay.</summary>
    public bool EmbeddingsAvailable => Enabled && Reachable && EmbeddingModelReady && !CircuitOpen;
}

/// <summary>
/// Tình trạng máy chạy mô hình: thăm dò (có đệm ~15 giây) + ngắt mạch (3 lỗi kết nối liên tiếp ⇒ mở 30 giây).
/// Use case hỏi trước khi nhận việc để trả 503 ngay thay vì chờ hết thời hạn.
/// </summary>
public interface IAiAvailability
{
    /// <summary>Lấy tình trạng hiện tại; thăm dò lại nếu kết quả cũ hơn thời gian đệm (và mạch không đang mở).</summary>
    Task<AiAvailabilitySnapshot> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Gọi thành công tới máy chạy mô hình: xoá bộ đếm lỗi, đóng mạch.</summary>
    void ReportSuccess();

    /// <summary>Lỗi kết nối tới máy chạy mô hình (không phải lỗi nội dung): tăng bộ đếm, đủ ngưỡng thì mở mạch.</summary>
    void ReportConnectionFailure();
}
