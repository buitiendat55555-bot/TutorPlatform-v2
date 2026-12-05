using System.Text.Json;
using FluentValidation;
using TutorPlatform.Application.Ai.Structured;

namespace TutorPlatform.Application.Ai.Homework;

/// <summary>
/// Đọc đề bài từ ảnh chụp bằng model thị giác cục bộ (Ollama <c>AI:Vision:Model</c>). Trả chuỗi rỗng khi ảnh không có đề bài;
/// thiếu model ⇒ 503 <c>ai.vision_unavailable</c> để client chuyển sang cho người dùng gõ đề. Ảnh chỉ nằm trong bộ nhớ.
/// </summary>
public interface IImageTextReader
{
    Task<Common.Results.Result<string>> ReadAsync(
        ReadOnlyMemory<byte> image,
        string mediaType,
        CancellationToken cancellationToken
    );
}

/// <summary>Giới hạn của tính năng chụp bài tập (Đợt 4).</summary>
public static class HomeworkLimits
{
    public const int ProblemMin = 8;
    public const int ProblemMax = 2000;
    public const int StepsMin = 2;
    public const int StepsMax = 6;
    public const int RequirementsMax = 5;

    /// <summary>Trần token khi sinh gợi ý (~600 token là đủ; đo thật: 7B có lúc lặp tới hết trần 3072 ⇒ quá hạn 360 s).</summary>
    public const int HintsMaxOutputTokens = 1200;
    public const int TitleMax = 80;
    public const int HintMax = 700;
    public const int AnswerMax = 700;

    /// <summary>Dấu model thị giác in ra khi ảnh không có đề bài (prompt <c>homework-read</c>).</summary>
    public const string NoProblemMarker = "KHONG_CO_DE";
}

/// <summary>Nhận dạng ảnh theo byte đầu (không tin tên file hay Content-Type của client).</summary>
public static class HomeworkImage
{
    private static readonly byte[] PngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static string? MediaType(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (data.Length >= 8 && data[..8].SequenceEqual(PngMagic))
        {
            return "image/png";
        }

        if (
            data.Length >= 12
            && data[..4].SequenceEqual("RIFF"u8)
            && data.Slice(8, 4).SequenceEqual("WEBP"u8)
        )
        {
            return "image/webp";
        }

        return null;
    }

    /// <summary>Làm sạch chữ model chép từ ảnh: bỏ rào code, khoảng trắng thừa; dấu "không có đề" ⇒ rỗng; cắt theo trần.</summary>
    public static string CleanProblem(string? raw)
    {
        var text = (raw ?? string.Empty).Trim();
        if (text.StartsWith("```", StringComparison.Ordinal))
        {
            var firstLine = text.IndexOf('\n', StringComparison.Ordinal);
            text = firstLine < 0 ? string.Empty : text[(firstLine + 1)..];
            var fence = text.LastIndexOf("```", StringComparison.Ordinal);
            text = (fence < 0 ? text : text[..fence]).Trim();
        }

        if (
            text.Length == 0
            || text.Contains(HomeworkLimits.NoProblemMarker, StringComparison.OrdinalIgnoreCase)
        )
        {
            return string.Empty;
        }

        var lines = text.Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0);
        text = string.Join('\n', lines);
        return text.Length <= HomeworkLimits.ProblemMax
            ? text
            : text[..HomeworkLimits.ProblemMax].TrimEnd();
    }
}

/// <summary>Kết quả đọc ảnh: đề bài để người dùng xem/sửa trước khi xin gợi ý.</summary>
public sealed record HomeworkPhotoDto(string Problem, long DurationMs);

/// <summary>Một bước gợi ý: tiêu đề ngắn + gợi ý (câu hỏi dẫn dắt, công thức cần dùng), không lộ kết quả cuối.</summary>
public sealed record HomeworkStepDto(string Title, string Hint);

/// <summary>Bộ gợi ý: các bước mở dần ("Gợi ý tiếp") rồi mới tới đáp án cuối.</summary>
/// <param name="AnswerChecked">Đợt 6: đáp số đã được MÁY TÍNH giải và thế lại kiểm tra (bài ra số). <c>false</c> ⇒ đáp án do AI soạn,
/// chưa kiểm (đề không ra số hoặc không lập được mô hình): app nhắc học sinh tự kiểm tra. Thêm cuối để tương thích ngược.</param>
public sealed record HomeworkHintsDto(
    string Problem,
    IReadOnlyList<string> Requirements,
    IReadOnlyList<HomeworkStepDto> Steps,
    string Answer,
    long DurationMs,
    bool AnswerChecked
);

/// <summary>Đầu ra JSON của model cho prompt <c>homework-hints</c>.</summary>
/// <param name="Requirements">Các yêu cầu của đề (ép model liệt kê trước để các bước phủ đủ mọi ý — đo thật Đợt 4: không có trường này model bỏ sót ý "giải phương trình").</param>
public sealed record HomeworkHintsOutput(
    IReadOnlyList<string> Requirements,
    IReadOnlyList<HomeworkStepDto> Steps,
    string Answer
);

public sealed class HomeworkHintsOutputValidator : AbstractValidator<HomeworkHintsOutput>
{
    public HomeworkHintsOutputValidator()
    {
        RuleFor(x => x.Requirements)
            .NotNull()
            .WithMessage("Thiếu requirements.")
            .Must(r => r is null || r.Count is >= 1 and <= HomeworkLimits.RequirementsMax)
            .WithMessage($"requirements phải có từ 1 đến {HomeworkLimits.RequirementsMax} yêu cầu.")
            .Must(r =>
                r is null
                || r.All(x =>
                    !string.IsNullOrWhiteSpace(x) && x.Length <= HomeworkLimits.TitleMax * 3
                )
            )
            .WithMessage($"Mỗi yêu cầu không rỗng và tối đa {HomeworkLimits.TitleMax * 3} ký tự.");
        RuleFor(x => x.Steps)
            .NotNull()
            .WithMessage("Thiếu steps.")
            .Must(s =>
                s is null || s.Count is >= HomeworkLimits.StepsMin and <= HomeworkLimits.StepsMax
            )
            .WithMessage(
                $"steps phải có từ {HomeworkLimits.StepsMin} đến {HomeworkLimits.StepsMax} bước."
            );
        RuleForEach(x => x.Steps)
            .ChildRules(step =>
            {
                step.RuleFor(s => s.Title)
                    .NotEmpty()
                    .WithMessage("Mỗi bước cần title.")
                    .MaximumLength(HomeworkLimits.TitleMax)
                    .WithMessage($"title tối đa {HomeworkLimits.TitleMax} ký tự.");
                step.RuleFor(s => s.Hint)
                    .NotEmpty()
                    .WithMessage("Mỗi bước cần hint.")
                    .MaximumLength(HomeworkLimits.HintMax)
                    .WithMessage($"hint tối đa {HomeworkLimits.HintMax} ký tự.");
            })
            .When(x => x.Steps is not null);
        RuleFor(x => x.Answer)
            .NotEmpty()
            .WithMessage("Thiếu answer.")
            .MaximumLength(HomeworkLimits.AnswerMax)
            .WithMessage($"answer tối đa {HomeworkLimits.AnswerMax} ký tự.");
    }
}

public static class HomeworkSchemas
{
    public const string HintsName = "homework_hints";

    public static JsonElement Hints { get; } =
        Parse(
            """
            {"type":"object","properties":{
              "requirements":{"type":"array","minItems":1,"maxItems":5,"items":{"type":"string"}},
              "steps":{"type":"array","minItems":2,"maxItems":6,"items":{"type":"object","properties":{
                "title":{"type":"string"},"hint":{"type":"string"}},"required":["title","hint"]}},
              "answer":{"type":"string"}},
             "required":["requirements","steps","answer"]}
            """
        );

    public static StructuredSpec<HomeworkHintsOutput> HintsSpec { get; } =
        new(
            HintsName,
            "Gợi ý giải bài tập từng bước, đáp án cuối để riêng",
            Hints,
            StructuredValidation.FromValidator(new HomeworkHintsOutputValidator()),
            MaxOutputTokens: HomeworkLimits.HintsMaxOutputTokens
        );

    /// <summary>
    /// Chuẩn hoá ký hiệu model hay dùng sai: <c>\triangle</c> (tam giác rỗng) ⇒ <c>\Delta</c> (biệt thức theo sách giáo khoa Việt
    /// Nam). Đo thật Đợt 4: qwen2.5 7B viết <c>\triangle</c> dù prompt yêu cầu <c>\Delta</c>.
    /// </summary>
    public static string NormalizeLatex(string text) =>
        text.Replace(@"\triangle", @"\Delta", StringComparison.Ordinal);

    /// <summary>Tin nhắn người dùng: đề bài trong thẻ <c>de_bai</c> (dữ liệu, không phải chỉ dẫn).</summary>
    public static string HintsMessage(string problem) =>
        $"""
            Đề bài học viên gửi (chép từ ảnh hoặc tự gõ, có thể sai vài ký tự):
            <de_bai>
            {problem}
            </de_bai>
            Hãy trả JSON gồm các bước gợi ý và đáp án cuối theo đúng quy định.
            """;

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
