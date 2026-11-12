using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Safety;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Ai.Matching;

/// <summary>Một mục danh mục thật (môn hoặc cấp học).</summary>
public sealed record CatalogEntry(Guid Id, string Name);

/// <summary>Danh mục môn và cấp học thật — nguồn duy nhất cho giá trị lọc (A15).</summary>
public sealed record NeedCatalog(
    IReadOnlyList<CatalogEntry> Subjects,
    IReadOnlyList<CatalogEntry> GradeLevels
);

/// <summary>Đầu ra thô của model: tên môn/cấp (không phải id — model 7B chép GUID không đáng tin), chưa kiểm.</summary>
public sealed record TutorNeedRaw(
    string? Subject,
    string? GradeLevel,
    string? Mode,
    decimal? MaxHourlyRate,
    string? Area
);

/// <summary>Bộ lọc đã kiểm: mọi id thuộc danh mục thật, mọi giá trị trong khoảng hợp lệ; giá trị sai đã bị bỏ.</summary>
public sealed record TutorNeedFilters(
    Guid? SubjectId,
    string? SubjectName,
    Guid? GradeLevelId,
    string? GradeLevelName,
    TeachingMode? Mode,
    decimal? MaxHourlyRate,
    string? Area
)
{
    public static TutorNeedFilters None { get; } = new(null, null, null, null, null, null, null);
}

/// <summary>JSON Schema của bộ lọc nhu cầu.</summary>
public static class TutorNeedSchema
{
    public const string Name = "tutor_need";

    public static JsonElement Schema { get; } =
        JsonDocument
            .Parse(
                """
                {"type":"object","properties":{
                  "subject":{"type":"string"},
                  "gradeLevel":{"type":"string"},
                  "mode":{"type":"string","enum":["Online","Offline","Both"]},
                  "maxHourlyRate":{"type":"integer"},
                  "area":{"type":"string"}}}
                """
            )
            .RootElement.Clone();
}

/// <summary>
/// Trích bộ lọc (môn, cấp, hình thức, ngân sách, khu vực) từ mô tả nhu cầu bằng đầu ra có cấu trúc (<see cref="StructuredGenerator"/>).
/// Model chỉ gợi ý TÊN; mã chỉ chấp nhận khi khớp danh mục thật (tra bảng — sai thì bỏ). Bổ sung xác định cho hai thứ model nhỏ hay
/// sai: "lớp N" thành cấp học, "dưới 200k" thành ngân sách. Model không cho được JSON dùng được (sai sau mọi lần thử) thì chỉ dùng
/// phần xác định thay vì báo lỗi; mất kết nối/quá hạn vẫn là lỗi để bên gọi hoàn lượt hạn mức.
/// </summary>
public sealed partial class NeedFilterExtractor(
    StructuredGenerator generator,
    IPromptLibrary prompts
)
{
    public const int MaxAreaChars = TutorProfile.AreaMaxLength;

    public async Task<Result<ExtractedNeed>> ExtractAsync(
        string need,
        NeedCatalog catalog,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(need);
        ArgumentNullException.ThrowIfNull(catalog);
        var spec = new StructuredSpec<TutorNeedRaw>(
            TutorNeedSchema.Name,
            "Bộ lọc tìm gia sư rút ra từ mô tả nhu cầu học",
            TutorNeedSchema.Schema,
            Validate
        );
        var generated = await generator.GenerateAsync(
            [
                new ChatMessage(ChatRole.System, prompts.Get(PromptIds.TutorMatch).Content),
                new ChatMessage(ChatRole.User, BuildUserMessage(need, catalog)),
            ],
            spec,
            cancellationToken
        );
        if (generated.IsFailure)
        {
            return generated.Error.Code == AiErrors.InvalidOutput.Code
                ? new ExtractedNeed(Normalize(null, need, catalog), 0)
                : generated.Error;
        }

        return new ExtractedNeed(
            Normalize(generated.Value.Value, need, catalog),
            generated.Value.OutputTokens
        );
    }

    private static List<string> Validate(TutorNeedRaw raw)
    {
        var errors = new List<string>();
        if (raw.Subject is { Length: > 100 } || raw.GradeLevel is { Length: > 100 })
        {
            errors.Add("subject/gradeLevel: tối đa 100 ký tự, phải là tên trong danh sách.");
        }

        if (raw.Area is { Length: > MaxAreaChars })
        {
            errors.Add($"area: tối đa {MaxAreaChars} ký tự.");
        }

        return errors;
    }

    /// <summary>Tin nhắn người dùng gửi model: danh mục thật + nhu cầu trong thẻ (ký tự thẻ trong nhu cầu bị thay bằng khoảng trắng).</summary>
    public static string BuildUserMessage(string need, NeedCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(need);
        ArgumentNullException.ThrowIfNull(catalog);
        var sb = new StringBuilder();
        sb.Append("Danh sách môn: ")
            .Append(string.Join("; ", catalog.Subjects.Select(s => s.Name)))
            .Append('\n');
        sb.Append("Danh sách cấp học: ")
            .Append(string.Join("; ", catalog.GradeLevels.Select(g => g.Name)))
            .Append('\n');
        sb.Append("<nhu_cau>")
            .Append(
                need.Replace("<", " ", StringComparison.Ordinal)
                    .Replace(">", " ", StringComparison.Ordinal)
            )
            .Append("</nhu_cau>");
        return sb.ToString();
    }

    /// <summary>Kiểm đầu ra thô theo danh mục thật rồi bổ sung phần xác định; giá trị sai bị bỏ.</summary>
    public static TutorNeedFilters Normalize(TutorNeedRaw? raw, string need, NeedCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(need);
        ArgumentNullException.ThrowIfNull(catalog);
        var subject = Resolve(raw?.Subject, catalog.Subjects);
        var grade = Resolve(raw?.GradeLevel, catalog.GradeLevels) ?? GradeFromText(need, catalog);

        TeachingMode? mode =
            raw?.Mode is { } m
            && Enum.TryParse<TeachingMode>(m.Trim(), ignoreCase: true, out var parsed)
            && Enum.IsDefined(parsed)
                ? parsed
                : null;

        var rate = ValidRate(raw?.MaxHourlyRate) ?? BudgetFromText(need);

        var area = raw?.Area?.Trim();
        if (string.IsNullOrEmpty(area) || area.Length > MaxAreaChars)
        {
            area = null;
        }

        return new TutorNeedFilters(
            subject?.Id,
            subject?.Name,
            grade?.Id,
            grade?.Name,
            mode,
            rate,
            area
        );
    }

    private static decimal? ValidRate(decimal? value) =>
        value is > 0 and <= TutorProfile.MaxHourlyRate && decimal.Truncate(value.Value) == value
            ? value
            : null;

    /// <summary>Khớp tên model đưa ra với danh mục: bằng nhau (không dấu) hoặc chứa nguyên tên một mục (vd. "Toán học" chứa "Toán").</summary>
    private static CatalogEntry? Resolve(string? name, IReadOnlyList<CatalogEntry> entries)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var folded = TextFolding.Fold(name);
        foreach (var e in entries)
        {
            if (TextFolding.Fold(e.Name) == folded)
            {
                return e;
            }
        }

        // Mục dài trước; chỉ khớp nguyên từ nhờ khoảng trắng hai đầu của Fold.
        return entries
            .OrderByDescending(e => e.Name.Length)
            .FirstOrDefault(e =>
                folded.Contains(TextFolding.Fold(e.Name), StringComparison.Ordinal)
            );
    }

    /// <summary>"lớp 10" thành THPT, "lớp 7" thành THCS, "lớp 3" thành Tiểu học (chỉ khi danh mục có cấp đó).</summary>
    private static CatalogEntry? GradeFromText(string need, NeedCatalog catalog)
    {
        var match = ClassNumber().Match(need);
        if (
            !match.Success
            || !int.TryParse(match.Groups[1].Value, CultureInfo.InvariantCulture, out var n)
        )
        {
            return null;
        }

        var key = n switch
        {
            >= 1 and <= 5 => "tieu hoc",
            >= 6 and <= 9 => "thcs",
            >= 10 and <= 12 => "thpt",
            _ => null,
        };
        return key is null
            ? null
            : catalog.GradeLevels.FirstOrDefault(g => TextFolding.Fold(g.Name).Trim() == key);
    }

    /// <summary>"dưới 200k", "không quá 1,5 triệu", "tối đa 250 nghìn" thành VND nguyên; ngoài khoảng hợp lệ thì bỏ.</summary>
    private static decimal? BudgetFromText(string need)
    {
        var match = Budget().Match(need);
        if (!match.Success)
        {
            return null;
        }

        var unit = match.Groups[3].Value.ToLowerInvariant();
        var number = match.Groups[2].Value;
        // "300.000" / "1.500.000" (không đơn vị) là dấu phân cách hàng nghìn kiểu Việt Nam, không phải số thập phân.
        number =
            unit is "" or "đ" or "₫" or "đồng" or "vnd" or "vnđ"
            && ThousandsGrouped().IsMatch(number)
                ? number.Replace(".", string.Empty).Replace(",", string.Empty)
                : number.Replace(',', '.');
        if (
            !decimal.TryParse(
                number,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var amount
            )
        )
        {
            return null;
        }

        var vnd = unit switch
        {
            "k" or "nghìn" or "ngàn" => amount * 1_000m,
            "tr" or "triệu" => amount * 1_000_000m,
            _ => amount,
        };
        return ValidRate(decimal.Truncate(vnd));
    }

    [GeneratedRegex(
        @"\blớp\s*(\d{1,2})\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex ClassNumber();

    [GeneratedRegex(
        @"(dưới|không\s+quá|tối\s+đa|ngân\s+sách)\s*(\d+(?:[.,]\d+)*)\s*(k|nghìn|ngàn|triệu|tr|đồng|vnđ|vnd|đ|₫)?(?![\p{L}\p{N}])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex Budget();

    [GeneratedRegex(@"^\d{1,3}(?:[.,]\d{3})+$", RegexOptions.CultureInvariant)]
    private static partial Regex ThousandsGrouped();
}

/// <summary>Bộ lọc đã trích kèm số token đầu ra model đã sinh (0 khi chỉ dùng phần xác định).</summary>
public sealed record ExtractedNeed(TutorNeedFilters Filters, int OutputTokens);
