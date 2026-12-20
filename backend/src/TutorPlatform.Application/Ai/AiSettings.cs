namespace TutorPlatform.Application.Ai;

/// <summary>Nhà cung cấp AI (cờ <c>AI:Provider</c>). Ollama cục bộ là mặc định; Gemini là lựa chọn cho bản cloud (chọn tường minh bằng AI__Provider). Giá trị lạ làm app dừng khi khởi động.</summary>
public enum AiProviderKind
{
    /// <summary>Ollama chạy cục bộ (mặc định).</summary>
    Ollama,

    /// <summary>Bản giả lập cho test/CI/E2E — không cần Ollama.</summary>
    Fake,

    /// <summary>Google Gemini qua điểm cuối tương thích OpenAI (chỉ dùng cho bản cloud không có máy chạy Ollama).</summary>
    Gemini,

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

    /// <summary>Trần token đầu ra khi sinh JSON có schema (quiz, flashcard, tóm tắt, kế hoạch).</summary>
    public int StructuredMaxOutputTokens { get; init; } = 3072;

    /// <summary>Số ký tự nguồn tối đa đưa vào một lần sinh nội dung học tập.</summary>
    public int StudySourceChars { get; init; } = 6000;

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

    /// <summary>Số chiều vector embedding (phải khớp cột <c>vector(N)</c>).</summary>
    public int EmbeddingDimensions { get; init; } = 768;

    public AiQuotaSettings Quota { get; init; } = new();

    public AiDocumentSettings Documents { get; init; } = new();

    public AiRagSettings Rag { get; init; } = new();

    public AiSpeechSettings Speech { get; init; } = new();

    public AiVisionSettings Vision { get; init; } = new();

    /// <summary>Model riêng cho gợi ý bài tập chụp ảnh; <c>null</c> = dùng <see cref="ChatModel"/>.</summary>
    public string? HomeworkHintsModel { get; init; }

    /// <summary>Model riêng cho "Tạo bài ôn từ buổi này" (Đợt 8, chế độ demo nhanh 3B); <c>null</c> = dùng <see cref="ChatModel"/>.</summary>
    public string? SessionReviewModel { get; init; }

    /// <summary>
    /// Model riêng cho kiểm tra nhanh trong lớp (Đợt 19, chế độ demo nhanh 3B: 7B soạn câu mất 98–150 s trên GPU 4 GB,
    /// app gia sư bỏ chờ ở 150 s); <c>null</c> = dùng <see cref="ChatModel"/>.
    /// </summary>
    public string? LiveQuizModel { get; init; }
}

/// <summary>Đọc ảnh đề bài bằng model thị giác cục bộ (Đợt 4: chụp bài tập → gợi ý từng bước).</summary>
public sealed record AiVisionSettings
{
    /// <summary>Model thị giác của Ollama (mặc định <c>qwen2.5vl:3b</c>, ~3,2 GB).</summary>
    public string Model { get; init; } = "qwen2.5vl:3b";

    public int MaxBytes { get; init; } = 6 * 1024 * 1024;

    public int MaxOutputTokens { get; init; } = 600;

    /// <summary>Thời gian Ollama giữ model thị giác sau khi đọc (<c>"0"</c> = dỡ ngay, nhường GPU cho model soạn gợi ý).</summary>
    public string KeepAlive { get; init; } = "0";
}

/// <summary>Hạn mức mỗi ngày (giờ Việt Nam) cho mỗi người dùng.</summary>
public sealed record AiQuotaSettings
{
    public int ChatPerDay { get; init; } = 80;

    public int GeneratePerDay { get; init; } = 20;

    public int TranscribePerDay { get; init; } = 40;

    public int OutputTokensPerDay { get; init; } = 60_000;
}

/// <summary>Giới hạn tài liệu học (nguồn RAG).</summary>
public sealed record AiDocumentSettings
{
    public long MaxBytes { get; init; } = 10 * 1024 * 1024;

    public int MaxPages { get; init; } = 100;

    /// <summary>Tổng số ký tự văn bản trích tối đa mỗi tài liệu.</summary>
    public int MaxChars { get; init; } = 200_000;

    public long PerUserStorageBytes { get; init; } = 100L * 1024 * 1024;

    /// <summary>Số tài liệu worker nhận mỗi vòng.</summary>
    public int BatchSize { get; init; } = 3;

    /// <summary>Số đoạn embed mỗi lần gọi.</summary>
    public int EmbedBatchSize { get; init; } = 16;

    /// <summary>Tài liệu ở Processing quá lâu (worker chết giữa chừng) được nhận lại sau thời gian này.</summary>
    public TimeSpan StaleProcessingAfter { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>Hạn trích văn bản một tài liệu (PDF/DOCX quái dị không được treo worker).</summary>
    public TimeSpan ExtractionTimeout { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>Chờ khi máy chạy mô hình chưa bật.</summary>
    public TimeSpan AiUnavailableDelay { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Độ lùi cơ sở khi thử lại sau lỗi (nhân đôi mỗi lần).</summary>
    public TimeSpan RetryBaseDelay { get; init; } = TimeSpan.FromSeconds(20);
}

/// <summary>Tham số truy xuất RAG.</summary>
public sealed record AiRagSettings
{
    public int TopK { get; init; } = 5;

    /// <summary>Số ứng viên lấy từ HNSW trước khi chọn top-k.</summary>
    public int Candidates { get; init; } = 20;

    /// <summary>Khoảng cách cosine tối đa để một đoạn được coi là liên quan.</summary>
    public double MaxDistance { get; init; } = 0.55;

    public int ChunkChars { get; init; } = 1500;

    public int OverlapChars { get; init; } = 150;

    /// <summary>Chế độ lai: chỉ giữ đoạn vector còn khớp từ khoá của câu hỏi (<see cref="Rag.LexicalGate"/>).</summary>
    public bool Hybrid { get; init; } = true;

    /// <summary>Trần tổng ký tự các đoạn tài liệu đưa vào prompt (0 = không giới hạn); luôn giữ ít nhất đoạn đầu.</summary>
    public int MaxContextChars { get; init; }
}

/// <summary>Giới hạn chuyển giọng nói thành chữ (A16): WAV 16 kHz mono PCM16, mặc định tối đa 60 giây và 2,5 MB.</summary>
public sealed record AiSpeechSettings
{
    public int MaxSeconds { get; init; } = 60;

    public long MaxBytes { get; init; } = 2_500_000;
}
