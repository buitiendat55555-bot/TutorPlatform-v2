using System.Text.Json;
using FluentValidation.Results;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Structured;

/// <summary>
/// Mô tả một đầu ra có cấu trúc: tên + JSON Schema gửi cho model (<c>ChatResponseFormat.ForJsonSchema</c>, Ollama nhận qua
/// <c>format</c>) và hàm kiểm tra nghiệp vụ trả danh sách lỗi (rỗng = hợp lệ). <c>MaxRetries</c> (nếu có) hạ số lần thử lại của
/// riêng spec (không vượt <see cref="StructuredGenerator.MaxRetries"/>): lượt lập mô hình của gợi ý bài tập chỉ thử lại 1 lần vì đã có
/// đường lui. <c>Salvage</c> (nếu có) chạy SAU lần thử cuối vẫn lỗi: nhận mọi kết quả đã parse được của các lần thử (mới nhất
/// trước) và ghép phần đạt thành một kết quả; kết quả ghép phải qua <c>Validate</c> mới được nhận (quiz Đợt 20: gom câu đạt).
/// </summary>
public sealed record StructuredSpec<T>(
    string Name,
    string Description,
    JsonElement Schema,
    Func<T, IReadOnlyList<string>> Validate,
    int? MaxOutputTokens = null,
    int? MaxRetries = null,
    Func<T, T>? Repair = null,
    Func<IReadOnlyList<T>, T?>? Salvage = null
)
    where T : class { }

/// <summary>Dựng hàm kiểm của <see cref="StructuredSpec{T}"/> từ validator FluentValidation (lỗi dạng "trường: thông điệp").</summary>
public static class StructuredValidation
{
    public static Func<T, IReadOnlyList<string>> FromValidator<T>(
        FluentValidation.IValidator<T> validator
    )
    {
        ArgumentNullException.ThrowIfNull(validator);
        return value => Errors(validator.Validate(value));
    }

    private static List<string> Errors(ValidationResult result) =>
        [
            .. result
                .Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}")
                .Distinct(StringComparer.Ordinal)
                .Take(StructuredGenerator.MaxFeedbackErrors),
        ];
}

/// <summary>Kết quả sinh có cấu trúc đã qua kiểm tra.</summary>
public sealed record StructuredResult<T>(
    T Value,
    string Json,
    int Attempts,
    int InputTokens,
    int OutputTokens,
    long DurationMs
);

/// <summary>
/// Sinh JSON có schema: gọi model (không stream) → bóc JSON → parse → kiểm tra. Lỗi parse/kiểm ⇒ thử lại tối đa
/// <see cref="MaxRetries"/> lần, mỗi lần kèm lỗi cụ thể trong tin bổ sung; vẫn lỗi ⇒ 502 <c>ai.invalid_output</c>. Trường thừa
/// trong JSON bị bỏ qua. <see cref="StructuredSpec{T}.MaxOutputTokens"/> (nếu có) hạ trần token của riêng spec đó. Mất kết nối ⇒ báo ngắt mạch + 503; quá hạn ⇒ 503 <c>ai.timeout</c>; client huỷ ⇒ ném
/// <see cref="OperationCanceledException"/>. Không bao giờ log nội dung (chỉ số lần thử, mã lỗi, token).
/// </summary>
public sealed partial class StructuredGenerator(
    IChatClient chat,
    IAiAvailability availability,
    AiSettings settings,
    TimeProvider time,
    ILogger<StructuredGenerator> logger
)
{
    /// <summary>Số lần thử lại tối đa sau lần đầu (tổng tối đa 3 lần gọi model).</summary>
    public const int MaxRetries = 2;

    public const int MaxFeedbackErrors = 6;

    /// <summary>Lỗi kiểm tra của lần thử gần nhất bị từ chối (đường dẫn trường + thông điệp cố định, không có nội dung do model sinh) — chẩn đoán cho eval và log.</summary>
    public IReadOnlyList<string> LastErrors { get; private set; } = [];

    /// <summary>Văn bản model trả ở lần bị loại gần nhất (chẩn đoán/eval; không ghi log vì có thể chứa nội dung học viên).</summary>
    public string LastRejectedText { get; private set; } = string.Empty;

    private const int MaxEchoChars = 2500;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
    };

    public async Task<Result<StructuredResult<T>>> GenerateAsync<T>(
        IReadOnlyList<ChatMessage> messages,
        StructuredSpec<T> spec,
        CancellationToken cancellationToken,
        string? modelId = null
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(spec);

        var started = time.GetTimestamp();
        var conversation = new List<ChatMessage>(messages);
        var options = new ChatOptions
        {
            // null = model mặc định của client (AI:ChatModel); gợi ý bài tập ở chế độ demo nhanh đặt model 3B.
            ModelId = modelId,
            Temperature = (float)Math.Min(settings.Temperature, 0.2),
            // Trần riêng của spec (vd. gợi ý bài tập 1200): một lượt model lặp vô hạn không ăn hết thời gian của các lượt thử lại.
            MaxOutputTokens = Math.Min(
                spec.MaxOutputTokens ?? settings.StructuredMaxOutputTokens,
                settings.StructuredMaxOutputTokens
            ),
            ResponseFormat = ChatResponseFormat.ForJsonSchema(
                spec.Schema,
                spec.Name,
                spec.Description
            ),
        };
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var maxRetries = Math.Clamp(spec.MaxRetries ?? MaxRetries, 0, MaxRetries);
        deadline.CancelAfter(settings.RequestTimeout * (maxRetries + 1));

        int inputTokens = 0,
            outputTokens = 0;
        var parsed = new List<T>();
        for (var attempt = 1; attempt <= maxRetries + 1; attempt++)
        {
            ChatResponse response;
            try
            {
                response = await chat.GetResponseAsync(conversation, options, deadline.Token);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                Log.TimedOut(logger, spec.Name, attempt);
                return AiErrors.Timeout;
            }
            catch (Exception ex) when (AiFailure.IsConnectionFailure(ex))
            {
                availability.ReportConnectionFailure();
                Log.ConnectionLost(logger, spec.Name, ex.GetType().Name);
                return AiErrors.Unavailable;
            }

            availability.ReportSuccess();
            inputTokens += (int)(response.Usage?.InputTokenCount ?? 0);
            outputTokens += (int)(response.Usage?.OutputTokenCount ?? 0);
            var text = response.Text ?? string.Empty;
            if (outputTokens == 0)
            {
                outputTokens = Chat.AssistantGenerator.EstimateTokens(text);
            }

            var (value, errors) = Parse(text, spec);
            if (value is not null)
            {
                parsed.Insert(0, value);
            }

            if (value is not null && errors.Count == 0)
            {
                var elapsed = (long)time.GetElapsedTime(started).TotalMilliseconds;
                Log.Succeeded(logger, spec.Name, attempt, outputTokens, elapsed);
                return new StructuredResult<T>(
                    value,
                    ExtractJson(text) ?? text,
                    attempt,
                    inputTokens,
                    outputTokens,
                    elapsed
                );
            }

            LastErrors = errors;
            LastRejectedText = text;
            Log.Rejected(logger, spec.Name, attempt, errors.Count);
            if (attempt > maxRetries)
            {
                break;
            }

            conversation.Add(
                new ChatMessage(
                    ChatRole.Assistant,
                    text.Length <= MaxEchoChars ? text : text[..MaxEchoChars]
                )
            );
            conversation.Add(new ChatMessage(ChatRole.User, Feedback(errors)));
        }

        if (spec.Salvage?.Invoke(parsed) is { } salvaged && spec.Validate(salvaged).Count == 0)
        {
            var elapsed = (long)time.GetElapsedTime(started).TotalMilliseconds;
            Log.Salvaged(logger, spec.Name, parsed.Count);
            return new StructuredResult<T>(
                salvaged,
                JsonSerializer.Serialize(salvaged, Json),
                maxRetries + 1,
                inputTokens,
                outputTokens,
                elapsed
            );
        }

        return AiErrors.InvalidOutput;
    }

    private static (T? Value, List<string> Errors) Parse<T>(string text, StructuredSpec<T> spec)
        where T : class
    {
        var json = ExtractJson(text);
        if (json is null)
        {
            return (null, ["Kết quả không chứa đối tượng JSON."]);
        }

        T? value;
        try
        {
            value = JsonSerializer.Deserialize<T>(json, Json);
        }
        catch (JsonException ex)
        {
            return (null, [$"JSON không hợp lệ hoặc sai kiểu dữ liệu tại {ex.Path ?? "$"}."]);
        }

        if (value is null)
        {
            return (null, ["JSON rỗng."]);
        }

        var errors = spec.Validate(value);
        // Sửa nhẹ (vd. bỏ thẻ trùng): model nhỏ hay lặp; bỏ phần lặp mà vẫn qua kiểm thì nhận, khỏi gọi lại model.
        // Bản sửa không qua kiểm thì giữ lỗi của bản gốc — phản hồi cụ thể hơn cho lần soạn lại.
        if (errors.Count > 0 && spec.Repair is not null)
        {
            var repaired = spec.Repair(value);
            if (spec.Validate(repaired).Count == 0)
            {
                return (repaired, []);
            }
        }

        return (value, [.. errors]);
    }

    private static string Feedback(List<string> errors) =>
        "Kết quả trước KHÔNG hợp lệ:\n"
        + string.Join('\n', errors.Take(MaxFeedbackErrors).Select(e => "- " + e))
        + "\nHãy sinh lại TOÀN BỘ kết quả, sửa các lỗi trên. Chỉ trả về một đối tượng JSON đúng schema, không thêm chữ nào khác.";

    /// <summary>Bóc đối tượng JSON ngoài cùng, bỏ hàng rào mã (<c>```json</c>) và chữ thừa quanh nó.</summary>
    public static string? ExtractJson(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var start = text.IndexOf('{', StringComparison.Ordinal);
        var end = text.LastIndexOf('}');
        // Sửa LaTeX quên nhân đôi dấu gạch chéo ngược (frac thành form-feed, Delta làm parse lỗi) trước khi parse.
        return start >= 0 && end > start ? JsonLatexRepair.Repair(text[start..(end + 1)]) : null;
    }

    private static partial class Log
    {
        [LoggerMessage(
            Level = LogLevel.Information,
            Message = "Sinh JSON xong: schema={Schema} lanThu={Attempt} outputTokens={OutputTokens} durationMs={DurationMs}"
        )]
        public static partial void Succeeded(
            ILogger logger,
            string schema,
            int attempt,
            int outputTokens,
            long durationMs
        );

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "JSON bị từ chối: schema={Schema} lanThu={Attempt} soLoi={ErrorCount}"
        )]
        public static partial void Rejected(
            ILogger logger,
            string schema,
            int attempt,
            int errorCount
        );

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Sinh JSON quá hạn: schema={Schema} lanThu={Attempt}"
        )]
        public static partial void TimedOut(ILogger logger, string schema, int attempt);

        [LoggerMessage(
            Level = LogLevel.Information,
            Message = "Ghép kết quả đạt từ các lần thử: schema={Schema} soLanParse={Parsed}"
        )]
        public static partial void Salvaged(ILogger logger, string schema, int parsed);

        [LoggerMessage(
            Level = LogLevel.Warning,
            Message = "Mất kết nối khi sinh JSON: schema={Schema} {ExceptionType}"
        )]
        public static partial void ConnectionLost(
            ILogger logger,
            string schema,
            string exceptionType
        );
    }
}
