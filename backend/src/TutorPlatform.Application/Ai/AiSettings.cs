namespace TutorPlatform.Application.Ai;

/// <summary>Nhà cung cấp AI (cờ <c>AI:Provider</c>). Không có provider đám mây: mọi giá trị khác làm app dừng khi khởi động.</summary>
public enum AiProviderKind
{
    /// <summary>Ollama chạy cục bộ (mặc định).</summary>
    Ollama,

    /// <summary>Bản giả lập cho test/CI/E2E — không cần Ollama.</summary>
    Fake,

    /// <summary>Tắt toàn bộ AI: mọi endpoint AI trả 503 <c>ai.disabled</c>.</summary>
    Disabled,
}

/// <summary>
/// Cấu hình trợ giảng AI mà Application cần (dựng từ <c>AI:*</c> ở Infrastructure, đã kiểm hợp lệ lúc khởi động). Application
/// không biết endpoint hay kiểu client cụ thể.
/// </summary>
public sealed record AiSettings
{
    public AiProviderKind Provider { get; init; } = AiProviderKind.Ollama;

    public string ChatModel { get; init; } = "qwen2.5:7b-instruct";

    public string EmbeddingModel { get; init; } = "nomic-embed-text";

    public double Temperature { get; init; } = 0.3;

    public int MaxOutputTokens { get; init; } = 1024;

    public int ContextTokens { get; init; } = 4096;

    /// <summary>Thời hạn tối đa cho một lượt sinh.</summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(120);

    /// <summary>Thời hạn chờ token đầu (nạp model 7B trên CPU có thể ~30 s).</summary>
    public TimeSpan FirstTokenTimeout { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>Chờ tối đa trong hàng đợi sinh trước khi trả 503 <c>ai.busy</c>.</summary>
    public TimeSpan GateWaitTimeout { get; init; } = TimeSpan.FromSeconds(10);

    public int MaxConcurrentGenerations { get; init; } = 1;

    public int QueueLimit { get; init; } = 3;

    /// <summary>Số ngày không hoạt động tối đa của hội thoại trước khi job dọn xoá.</summary>
    public int RetentionDays { get; init; } = 180;

    /// <summary>Số tin gần nhất tối đa gửi cho model.</summary>
    public int MaxHistoryMessages { get; init; } = 10;

    /// <summary>Ngân sách ngữ cảnh lịch sử (token ước lượng).</summary>
    public int HistoryTokenBudget { get; init; } = 2500;

    public AiQuotaSettings Quota { get; init; } = new();
}

/// <summary>Hạn mức mỗi ngày (giờ Việt Nam) cho mỗi người dùng.</summary>
public sealed record AiQuotaSettings
{
    public int ChatPerDay { get; init; } = 80;

    public int GeneratePerDay { get; init; } = 20;

    public int TranscribePerDay { get; init; } = 40;

    public int OutputTokensPerDay { get; init; } = 60_000;
}
