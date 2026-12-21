using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Cấu hình <c>AI:*</c> (mục <see cref="SectionName"/>). Kiểm hợp lệ lúc khởi động: giá trị lạ ⇒ app dừng. Mặc định chạy
/// Ollama cục bộ; không có provider đám mây (ADR 0012).
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "AI";

    /// <summary><c>Ollama</c> (mặc định) | <c>Gemini</c> (cloud) | <c>Fake</c> (test/CI) | <c>Disabled</c>.</summary>
    public string Provider { get; set; } = nameof(AiProviderKind.Ollama);

    public string Endpoint { get; set; } = "http://localhost:11434";

    /// <summary>
    /// Cho phép endpoint không phải máy cục bộ (vd. Cloudflare Tunnel tới Ollama trên máy của chính mình ở giai đoạn triển
    /// khai). Mặc định tắt: endpoint chỉ được là loopback, <c>host.docker.internal</c> hoặc tên service <c>ollama</c>.
    /// </summary>
    public bool AllowRemoteEndpoint { get; set; }

    /// <summary>
    /// Header gửi kèm mọi yêu cầu tới Ollama (vd. Cloudflare Access service token: <c>CF-Access-Client-Id</c>, <c>CF-Access-Client-Secret</c>).
    /// BẮT BUỘC khi <see cref="AllowRemoteEndpoint"/> = true và endpoint không phải máy cục bộ: không để Ollama từ xa mở không xác thực.
    /// Đặt giá trị bằng user-secrets/biến môi trường (<c>AI__EndpointHeaders__CF-Access-Client-Id</c>), không commit.
    /// </summary>
    public Dictionary<string, string> EndpointHeaders { get; set; } = [];

    [Required]
    public string ChatModel { get; set; } = "qwen2.5:7b-instruct";

    [Required]
    public string EmbeddingModel { get; set; } = "nomic-embed-text";

    /// <summary>Số chiều vector embedding — phải khớp cột <c>vector(768)</c>.</summary>
    [Range(1, 4096)]
    public int EmbeddingDimensions { get; set; } = 768;

    [Range(0.0, 2.0)]
    public double Temperature { get; set; } = 0.3;

    [Range(16, 8192)]
    public int MaxOutputTokens { get; set; } = 1024;

    /// <summary>Trần token đầu ra cho nội dung JSON (quiz, flashcard, tóm tắt, kế hoạch) — dài hơn câu trả lời chat.</summary>
    [Range(256, 8192)]
    public int StructuredMaxOutputTokens { get; set; } = 3072;

    /// <summary>Số ký tự nguồn tối đa đưa vào một lần sinh nội dung học tập (vừa ngữ cảnh 4096 token).</summary>
    [Range(500, 60000)]
    public int StudySourceChars { get; set; } = 6000;

    [Range(512, 131072)]
    public int ContextTokens { get; set; } = 4096;

    [Range(5, 900)]
    public int RequestTimeoutSeconds { get; set; } = 120;

    [Range(1, 900)]
    public int FirstTokenTimeoutSeconds { get; set; } = 60;

    [Range(1, 60)]
    public int GateWaitSeconds { get; set; } = 10;

    [Range(1, 16)]
    public int MaxConcurrentGenerations { get; set; } = 1;

    [Range(0, 100)]
    public int QueueLimit { get; set; } = 3;

    /// <summary>Gửi một yêu cầu rỗng lúc khởi động để nạp model vào bộ nhớ (giảm TTFT lần đầu).</summary>
    public bool WarmupOnStartup { get; set; } = true;

    /// <summary>Thời gian Ollama giữ model trong bộ nhớ sau lần dùng cuối (vd. <c>30m</c>).</summary>
    [Required]
    public string KeepAlive { get; set; } = "30m";

    /// <summary>
    /// Đợt 10: chỉ giữ một model chat trong bộ nhớ Ollama — đổi model (7B ↔ 3B chế độ nhanh ↔ model thị giác) thì dỡ model cũ
    /// trước. Máy GPU nhỏ (4 GB) cần bật; máy GPU lớn có thể tắt để đổi model nhanh hơn.
    /// </summary>
    public bool SingleChatModel { get; set; } = true;

    [Range(1, 3650)]
    public int RetentionDays { get; set; } = 180;

    /// <summary>Thư mục prompt; tương đối thì tính từ thư mục chạy ứng dụng.</summary>
    [Required]
    public string PromptsPath { get; set; } = "ai/prompts";

    /// <summary>Thư mục dữ liệu kiểm duyệt (danh sách chặn); tương đối thì tính từ thư mục chạy ứng dụng.</summary>
    [Required]
    public string ModerationPath { get; set; } = "ai/moderation";

    public AiQuotaOptions Quota { get; set; } = new();

    public AiDocumentOptions Documents { get; set; } = new();

    public AiRagOptions Rag { get; set; } = new();

    public AiTutorEmbeddingOptions TutorEmbeddings { get; set; } = new();

    public AiSpeechOptions Speech { get; set; } = new();

    public AiVisionOptions Vision { get; set; } = new();

    public AiHomeworkOptions Homework { get; set; } = new();

    public AiReviewOptions Review { get; set; } = new();

    public AiLiveQuizOptions LiveQuiz { get; set; } = new();

    public AiFakeOptions Fake { get; set; } = new();

    public AiGeminiOptions Gemini { get; set; } = new();

    public AiProviderKind GetProviderKind() =>
        Enum.TryParse<AiProviderKind>(Provider, ignoreCase: false, out var kind)
            ? kind
            : throw new InvalidOperationException("AI:Provider không hợp lệ.");

    public AiSettings ToSettings() =>
        new()
        {
            Provider = GetProviderKind(),
            ChatModel = ChatModel,
            EmbeddingModel = EmbeddingModel,
            Temperature = Temperature,
            MaxOutputTokens = MaxOutputTokens,
            StructuredMaxOutputTokens = StructuredMaxOutputTokens,
            StudySourceChars = StudySourceChars,
            ContextTokens = ContextTokens,
            RequestTimeout = TimeSpan.FromSeconds(RequestTimeoutSeconds),
            FirstTokenTimeout = TimeSpan.FromSeconds(FirstTokenTimeoutSeconds),
            GateWaitTimeout = TimeSpan.FromSeconds(GateWaitSeconds),
            MaxConcurrentGenerations = MaxConcurrentGenerations,
            QueueLimit = QueueLimit,
            RetentionDays = RetentionDays,
            EmbeddingDimensions = EmbeddingDimensions,
            HomeworkHintsModel =
                Homework.FastDemo && GetProviderKind() == AiProviderKind.Ollama
                    ? Homework.FastModel
                    : null,
            SessionReviewModel =
                Review.FastDemo && GetProviderKind() == AiProviderKind.Ollama
                    ? Review.FastModel
                    : null,
            LiveQuizModel =
                LiveQuiz.FastDemo && GetProviderKind() == AiProviderKind.Ollama
                    ? LiveQuiz.FastModel
                    : null,
            Documents = new AiDocumentSettings
            {
                MaxBytes = Documents.MaxBytes,
                MaxPages = Documents.MaxPages,
                MaxChars = Documents.MaxChars,
                PerUserStorageBytes = Documents.PerUserStorageMb * 1024L * 1024,
                BatchSize = Documents.BatchSize,
                AiUnavailableDelay = TimeSpan.FromSeconds(Documents.AiUnavailableDelaySeconds),
                RetryBaseDelay = TimeSpan.FromSeconds(Documents.RetryBaseDelaySeconds),
            },
            Speech = new AiSpeechSettings
            {
                MaxSeconds = Speech.MaxSeconds,
                MaxBytes = Speech.MaxBytes,
            },
            Vision = new AiVisionSettings
            {
                Model = Vision.Model,
                MaxBytes = Vision.MaxBytes,
                MaxOutputTokens = Vision.MaxOutputTokens,
                KeepAlive = Vision.KeepAlive,
            },
            Rag = new AiRagSettings
            {
                TopK = Rag.TopK,
                Candidates = Rag.Candidates,
                MaxDistance = Rag.MaxDistance,
                ChunkChars = Rag.ChunkChars,
                OverlapChars = Rag.OverlapChars,
                Hybrid = Rag.Hybrid,
                MaxContextChars = Rag.MaxContextChars,
            },
            Quota = new AiQuotaSettings
            {
                ChatPerDay = Quota.ChatPerDay,
                GeneratePerDay = Quota.GeneratePerDay,
                TranscribePerDay = Quota.TranscribePerDay,
                OutputTokensPerDay = Quota.OutputTokensPerDay,
            },
        };
}

public sealed class AiQuotaOptions
{
    [Range(1, 100000)]
    public int ChatPerDay { get; set; } = 80;

    [Range(1, 100000)]
    public int GeneratePerDay { get; set; } = 20;

    [Range(1, 100000)]
    public int TranscribePerDay { get; set; } = 40;

    [Range(1, 100000000)]
    public int OutputTokensPerDay { get; set; } = 60_000;
}

/// <summary>Cấu hình riêng cho provider <c>Fake</c> (test/CI/E2E).</summary>
public sealed class AiFakeOptions
{
    /// <summary>Độ trễ giữa các từ của câu trả lời giả (ms) — để test thấy luồng thật sự chảy.</summary>
    [Range(0, 5000)]
    public int TokenDelayMs { get; set; }
}

/// <summary>Kiểm tra giá trị <c>AI:*</c> mà DataAnnotations không biểu diễn được.</summary>
public sealed class AiOptionsValidator : IValidateOptions<AiOptions>
{
    private static readonly string[] LocalHosts =
    [
        "localhost",
        "127.0.0.1",
        "::1",
        "[::1]",
        "host.docker.internal",
        "ollama",
    ];

    public ValidateOptionsResult Validate(string? name, AiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!Enum.TryParse<AiProviderKind>(options.Provider, ignoreCase: false, out var kind))
        {
            return ValidateOptionsResult.Fail(
                $"AI:Provider phải là Ollama, Gemini, Fake hoặc Disabled (nhận '{options.Provider}')."
            );
        }

        if (options.FirstTokenTimeoutSeconds > options.RequestTimeoutSeconds)
        {
            return ValidateOptionsResult.Fail(
                "AI:FirstTokenTimeoutSeconds không được lớn hơn AI:RequestTimeoutSeconds."
            );
        }

        if (kind == AiProviderKind.Gemini)
        {
            return ValidateGemini(options);
        }

        if (kind != AiProviderKind.Ollama)
        {
            return ValidateOptionsResult.Success;
        }

        // [Required] của lớp lồng nhau không được ValidateDataAnnotations duyệt tới: tên model rỗng sẽ tới Ollama lúc gọi.
        if (options.Homework.FastDemo && string.IsNullOrWhiteSpace(options.Homework.FastModel))
        {
            return ValidateOptionsResult.Fail(
                "AI:Homework:FastModel là bắt buộc khi AI:Homework:FastDemo=true."
            );
        }

        if (options.Review.FastDemo && string.IsNullOrWhiteSpace(options.Review.FastModel))
        {
            return ValidateOptionsResult.Fail(
                "AI:Review:FastModel là bắt buộc khi AI:Review:FastDemo=true."
            );
        }

        if (options.LiveQuiz.FastDemo && string.IsNullOrWhiteSpace(options.LiveQuiz.FastModel))
        {
            return ValidateOptionsResult.Fail(
                "AI:LiveQuiz:FastModel là bắt buộc khi AI:LiveQuiz:FastDemo=true."
            );
        }

        if (
            !Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https")
        )
        {
            return ValidateOptionsResult.Fail("AI:Endpoint phải là URL http/https tuyệt đối.");
        }

        if (!options.AllowRemoteEndpoint && !IsLocalHost(uri.Host))
        {
            return ValidateOptionsResult.Fail(
                "AI:Endpoint chỉ được là máy cục bộ (localhost, 127.0.0.1, host.docker.internal hoặc service 'ollama'). "
                    + "Đặt AI:AllowRemoteEndpoint=true nếu endpoint là Ollama trên máy của bạn qua đường hầm."
            );
        }

        if (
            !IsLocalHost(uri.Host)
            && (
                options.EndpointHeaders.Count == 0
                || options.EndpointHeaders.Any(h =>
                    string.IsNullOrWhiteSpace(h.Key) || string.IsNullOrWhiteSpace(h.Value)
                )
            )
        )
        {
            return ValidateOptionsResult.Fail(
                "AI:EndpointHeaders là bắt buộc khi AI:Endpoint không phải máy cục bộ (AllowRemoteEndpoint=true): "
                    + "đặt header xác thực (vd. Cloudflare Access service token), khoá và giá trị không được rỗng."
            );
        }

        return ValidateOptionsResult.Success;
    }

    private static ValidateOptionsResult ValidateGemini(AiOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Gemini.ApiKey))
        {
            return ValidateOptionsResult.Fail(
                "AI:Gemini:ApiKey (biến AI__Gemini__ApiKey) là bắt buộc khi AI:Provider=Gemini."
            );
        }

        if (
            !Uri.TryCreate(options.Gemini.BaseUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
        )
        {
            return ValidateOptionsResult.Fail("AI:Gemini:BaseUrl phải là URL https tuyệt đối.");
        }

        return ValidateOptionsResult.Success;
    }

    private static bool IsLocalHost(string host) =>
        LocalHosts.Contains(host, StringComparer.OrdinalIgnoreCase)
        || (System.Net.IPAddress.TryParse(host, out var ip) && System.Net.IPAddress.IsLoopback(ip));
}

/// <summary>Cấu hình tài liệu học (<c>AI:Documents</c>).</summary>
public sealed class AiDocumentOptions
{
    [Range(1024, 100_000_000)]
    public long MaxBytes { get; set; } = 10 * 1024 * 1024;

    [Range(1, 1000)]
    public int MaxPages { get; set; } = 100;

    [Range(1000, 5_000_000)]
    public int MaxChars { get; set; } = 200_000;

    [Range(1, 100_000)]
    public int PerUserStorageMb { get; set; } = 100;

    [Range(1, 50)]
    public int BatchSize { get; set; } = 3;

    /// <summary>Bật worker xử lý nền (test tắt và gọi command trực tiếp).</summary>
    public bool WorkerEnabled { get; set; } = true;

    [Range(1, 3600)]
    public int WorkerIntervalSeconds { get; set; } = 5;

    [Range(1, 3600)]
    public int AiUnavailableDelaySeconds { get; set; } = 30;

    [Range(1, 3600)]
    public int RetryBaseDelaySeconds { get; set; } = 20;
}

/// <summary>Cấu hình truy xuất RAG (<c>AI:Rag</c>).</summary>
public sealed class AiRagOptions
{
    [Range(1, 20)]
    public int TopK { get; set; } = 5;

    [Range(1, 200)]
    public int Candidates { get; set; } = 20;

    [Range(0.05, 2.0)]
    public double MaxDistance { get; set; } = 0.55;

    [Range(300, 2000)]
    public int ChunkChars { get; set; } = 1500;

    [Range(0, 500)]
    public int OverlapChars { get; set; } = 150;

    public bool Hybrid { get; set; } = true;

    /// <summary>Trần tổng ký tự các đoạn tài liệu đưa vào một prompt (0 = không giới hạn; mặc định 3200 ≈ 2 đoạn đầy). Xem ADR 0020.</summary>
    [Range(0, 20000)]
    public int MaxContextChars { get; set; } = 3200;

    /// <summary>Số embedding câu hỏi giữ trong bộ nhớ đệm LRU (0 = tắt).</summary>
    [Range(0, 5000)]
    public int EmbeddingCacheSize { get; set; } = 256;
}

/// <summary>Cấu hình đồng bộ embedding hồ sơ gia sư (<c>AI:TutorEmbeddings</c>).</summary>
public sealed class AiTutorEmbeddingOptions
{
    /// <summary>Bật worker nền (test tắt và gọi command trực tiếp).</summary>
    public bool WorkerEnabled { get; set; } = true;

    [Range(1, 3600)]
    public int IntervalSeconds { get; set; } = 30;

    [Range(1, 200)]
    public int BatchSize { get; set; } = 20;
}

/// <summary>
/// Chuyển giọng nói thành chữ cục bộ bằng Whisper.net (<c>AI:Speech</c>, A16). Thiếu model hoặc không nạp được thư viện native
/// thì tính năng tự tắt (503 <c>ai.speech_unavailable</c>), trợ giảng vẫn chạy.
/// </summary>
/// <summary>Đọc ảnh đề bài (<c>AI:Vision</c>): model thị giác của Ollama, trần kích thước ảnh và token đầu ra.</summary>
public sealed class AiVisionOptions
{
    [Required]
    public string Model { get; set; } = "qwen2.5vl:3b";

    [Range(64 * 1024, 10 * 1024 * 1024)]
    public int MaxBytes { get; set; } = 6 * 1024 * 1024;

    [Range(64, 4096)]
    public int MaxOutputTokens { get; set; } = 600;

    /// <summary>
    /// <c>keep_alive</c> của model thị giác (Đợt 10). Mặc định <c>"0"</c>: dỡ ngay sau khi đọc ảnh — đo trên GPU 4 GB, model 3B
    /// soạn gợi ý chỉ còn 6 tok/s khi <c>qwen2.5vl:3b</c> còn trong bộ nhớ (một mình 50–65 tok/s), làm màn Chụp bài tập chờ
    /// 108 s ở chế độ nhanh. Máy GPU lớn có thể đặt <c>"5m"</c>.
    /// </summary>
    [Required]
    public string KeepAlive { get; set; } = "0";
}

public sealed class AiSpeechOptions
{
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Tệp model ggml (tải bằng <c>ai/scripts/pull-whisper</c>); tương đối thì tính từ thư mục chạy hoặc gốc repo. Mặc định
    /// <c>base</c> (nhanh); máy đủ RAM/CPU đặt model lớn hơn như <c>ggml-large-v3-turbo-q5_0.bin</c> (Đợt 15, chính xác hơn
    /// nhưng chậm hơn — số đo ở <c>docs/BAO-CAO-DOT-15.md</c>). <c>infra/scripts/demo-local.sh</c> tự chọn model lớn khi không
    /// chạy <c>--fast</c> và tệp đã có.
    /// </summary>
    [Required]
    public string ModelPath { get; set; } = "ai/models/ggml-base.bin";

    /// <summary>
    /// Model Silero VAD dạng ggml (Đợt 15, <c>ai/scripts/pull-whisper --vad</c>): chỉ đưa các đoạn có tiếng người cho Whisper,
    /// bỏ khoảng lặng và tiếng ồn nền (Whisper hay "bịa" câu trên đoạn không có lời). Thiếu tệp hoặc nạp lỗi thì bỏ qua bước
    /// này (vẫn còn bộ lọc im lặng theo RMS), không tắt chuyển giọng nói.
    /// </summary>
    public string VadModelPath { get; set; } = "ai/models/ggml-silero-v6.2.0.bin";

    /// <summary>Bật lọc VAD khi có model (mặc định bật).</summary>
    public bool VadEnabled { get; set; } = true;

    /// <summary>Ngưỡng xác suất có tiếng nói của Silero VAD (0–1); cao hơn thì lọc ồn mạnh hơn nhưng dễ cắt mất tiếng nhỏ.</summary>
    [Range(0.05, 0.95)]
    public float VadThreshold { get; set; } = 0.5f;

    /// <summary>Đệm thêm trước/sau mỗi đoạn có tiếng (mili giây) để không cụt âm đầu/cuối từ.</summary>
    [Range(0, 1000)]
    public int VadPaddingMs { get; set; } = 250;

    /// <summary>Đưa câu mồi thuật ngữ theo môn (<c>WhisperPrompts</c>) vào Whisper (mặc định bật, Đợt 15).</summary>
    public bool PromptEnabled { get; set; } = true;

    /// <summary>Số luồng CPU cho Whisper; 0 = mặc định của whisper.cpp (tối đa 4). Model lớn chạy nhanh hơn khi cho nhiều luồng.</summary>
    [Range(0, 64)]
    public int Threads { get; set; }

    /// <summary>Mã ngôn ngữ ISO của câu nói (Whisper không tự đoán đúng với đoạn ngắn).</summary>
    [Required]
    public string Language { get; set; } = "vi";

    [Range(1, 300)]
    public int MaxSeconds { get; set; } = 60;

    [Range(1024, 50_000_000)]
    public long MaxBytes { get; set; } = 2_500_000;

    [Range(1, 4)]
    public int MaxConcurrent { get; set; } = 1;

    /// <summary>Thời hạn tối đa cho một lần chuyển giọng nói (giây).</summary>
    [Range(5, 600)]
    public int TimeoutSeconds { get; set; } = 60;
}

/// <summary>Cấu hình Gemini (<c>AI:Gemini</c>); tên model lấy từ <c>AI:ChatModel</c> và <c>AI:EmbeddingModel</c>. Khoá API chỉ qua biến môi trường.</summary>
public sealed class AiGeminiOptions
{
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Điểm cuối tương thích OpenAI của Gemini (có dấu <c>/</c> cuối).</summary>
    public string BaseUrl { get; set; } =
        "https://generativelanguage.googleapis.com/v1beta/openai/";

    /// <summary>Số lần thử lại khi 429/5xx tạm thời.</summary>
    [Range(0, 6)]
    public int MaxRetries { get; set; } = 2;

    /// <summary>Model chat dự phòng, thử lần lượt khi model chính quá tải/hết hạn mức (<c>AI__Gemini__FallbackChatModels__0</c>...).</summary>
    public List<string> FallbackChatModels { get; set; } =
    ["gemini-3.5-flash-lite", "gemini-3.6-flash", "gemini-flash-latest"];
}

/// <summary>
/// Gợi ý bài tập chụp ảnh (<c>AI:Homework</c>). <see cref="FastDemo"/> = true ⇒ gợi ý dùng <see cref="FastModel"/> (3B, nhanh
/// hơn nhiều trên GPU 4 GB nhưng dễ sai bước hơn) thay cho <c>AI:ChatModel</c> (7B). Mặc định tắt; chỉ có tác dụng với Ollama.
/// </summary>
public sealed class AiHomeworkOptions
{
    public bool FastDemo { get; set; }

    [Required]
    public string FastModel { get; set; } = "qwen2.5:3b-instruct";
}

/// <summary>
/// "Tạo bài ôn từ buổi này" (<c>AI:Review</c>, Đợt 8). <see cref="FastDemo"/> = true ⇒ soạn bằng <see cref="FastModel"/>
/// (3B) thay cho <c>AI:ChatModel</c> (7B): nhanh hơn nhiều trên GPU 4 GB, đổi lại thẻ/câu hỏi kém hơn. Chỉ có tác dụng với Ollama.
/// </summary>
public sealed class AiReviewOptions
{
    public bool FastDemo { get; set; }

    [Required]
    public string FastModel { get; set; } = "qwen2.5:3b-instruct";
}

/// <summary>
/// Kiểm tra nhanh trong lớp (<c>AI:LiveQuiz</c>, Đợt 19). <see cref="FastDemo"/> = true ⇒ AI soạn câu hỏi bằng
/// <see cref="FastModel"/> (3B) thay cho <c>AI:ChatModel</c> (7B): nhanh hơn nhiều trên GPU 4 GB, câu hỏi kém hơn.
/// Chỉ có tác dụng với Ollama; chỉ bật ở stack demo local (<c>demo-local.sh --fast-quiz</c>).
/// </summary>
public sealed class AiLiveQuizOptions
{
    public bool FastDemo { get; set; }

    [Required]
    public string FastModel { get; set; } = "qwen2.5:3b-instruct";
}
