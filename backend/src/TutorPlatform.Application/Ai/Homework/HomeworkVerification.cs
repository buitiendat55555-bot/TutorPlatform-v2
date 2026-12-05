using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using TutorPlatform.Application.Ai.Structured;

namespace TutorPlatform.Application.Ai.Homework;

/// <summary>Một câu dữ kiện của đề và phép thế bằng số (do model viết, máy tính kiểm đúng/sai).</summary>
public sealed record HomeworkVerifyCheck(string Fact, string Check);

/// <summary>Đầu ra JSON của prompt <c>homework-verify</c> (Đợt 7).</summary>
public sealed record HomeworkVerifyOutput(
    IReadOnlyList<HomeworkVerifyCheck>? Checks,
    [property: JsonPropertyName("asked_matches")] bool AskedMatches
);

/// <summary>Kết luận đối chiếu: <see cref="Verified"/> chỉ khi qua mọi điều kiện; <see cref="Reason"/> ghi lý do (log/eval).</summary>
public sealed record HomeworkVerdict(bool Verified, string Reason)
{
    public static HomeworkVerdict Unsure(string reason) => new(false, reason);
}

/// <summary>
/// Lượt "đối chiếu đề" (Đợt 7, ADR 0025) — lấp lỗ hổng Đợt 6: máy giải đúng HỆ model lập, nhưng hệ có thể sai đề (đọc
/// ngược "hơn/kém", quên một câu, trả lời nhầm đại lượng). Model đọc lại đề, chép TỪNG câu dữ kiện và viết phép thế bằng số;
/// MÁY TÍNH (không phải model) quyết định đúng/sai. Chỉ "đã kiểm" khi:
/// <list type="number">
/// <item>mọi phép thế là đẳng thức chỉ gồm số và đều đúng;</item>
/// <item>mọi số liệu của đề có mặt trong ít nhất một phép thế (không bỏ câu dữ kiện nào);</item>
/// <item>model xác nhận đại lượng máy tính ra đúng là thứ đề hỏi.</item>
/// </list>
/// Thiếu bất kỳ điều nào hoặc lượt này hỏng ⇒ chưa kiểm (app hiện "Em hãy tự kiểm tra lại"). Giới hạn trung thực: model chấm
/// lại có thể lặp đúng cái hiểu sai của chính nó; bước này giảm chứ không xoá được rủi ro.
/// </summary>
public static partial class HomeworkVerification
{
    public const string Name = "homework_verify";
    public const int MaxChecks = 6;
    public const int MaxOutputTokens = 500;
    public const int MaxRetries = 2;
    private const double Tolerance = 1e-6;

    public static JsonElement Schema { get; } =
        JsonDocument
            .Parse(
                """
                {"type":"object","properties":{
                  "checks":{"type":"array","maxItems":6,"items":{"type":"object","properties":{
                    "fact":{"type":"string"},"check":{"type":"string"}},"required":["fact","check"]}},
                  "asked_matches":{"type":"boolean"}},
                 "required":["checks","asked_matches"]}
                """
            )
            .RootElement.Clone();

    /// <summary>Spec cho một đề: ngoài cấu trúc còn bắt model thêm phép thế cho số liệu nào của đề chưa được dùng.</summary>
    public static StructuredSpec<HomeworkVerifyOutput> SpecFor(string problem) =>
        new(
            Name,
            "Đối chiếu lời giải máy tính với từng câu dữ kiện của đề",
            Schema,
            o => Validate(o, problem),
            MaxOutputTokens: MaxOutputTokens,
            MaxRetries: MaxRetries
        );

    /// <summary>Tin nhắn người dùng: đề + nghiệm máy tính (theo ý nghĩa từng ẩn), KHÔNG kèm phương trình của lượt lập mô hình.</summary>
    public static string Message(string problem, HomeworkCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);
        return $"""
            Đề bài:
            <de_bai>
            {problem}
            </de_bai>
            Các con số máy tính đã giải ra:
            <nghiem>
            {DescribeSolution(check)}
            </nghiem>
            Hãy trả JSON: với từng câu dữ kiện có số của đề, chép câu đó và viết phép thế chỉ gồm số; rồi cho biết đại lượng "Đề hỏi" có đúng thứ đề hỏi không.
            """;
    }

    /// <summary>Ý nghĩa ẩn = giá trị (mỗi bộ nghiệm một dòng) và đại lượng đề hỏi = giá trị. Không lộ phương trình.</summary>
    public static string DescribeSolution(HomeworkCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);
        var sb = new StringBuilder();
        for (var i = 0; i < check.Solutions.Count; i++)
        {
            var solution = check.Solutions[i];
            sb.Append(check.Solutions.Count > 1 ? $"- Bộ nghiệm {i + 1}: " : "- Nghiệm: ")
                .AppendJoin(
                    "; ",
                    check
                        .Unknowns.Where(u => solution.ContainsKey(u.Name.Trim()))
                        .Select(u =>
                            $"{u.Meaning.Trim()} = {HomeworkMath.Format(solution[u.Name.Trim()])}"
                        )
                )
                .Append('\n');
        }

        foreach (var r in check.Results)
        {
            sb.Append("- Đề hỏi: ")
                .Append(r.Label.Trim())
                .Append(" = ")
                .AppendJoin(" hoặc ", r.Values.Distinct().Select(HomeworkMath.Format))
                .Append(string.IsNullOrWhiteSpace(r.Unit) ? string.Empty : " " + r.Unit.Trim())
                .Append('\n');
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// Kiểm ĐỦ và ĐÚNG DẠNG (lỗi gửi lại model để sửa): có phép thế, mỗi phép thế là đẳng thức chỉ gồm số đọc được, và (có
    /// <paramref name="problem"/>) mọi số liệu của đề đều được dùng. KHÔNG báo phép thế nào đúng/sai — để model không chỉnh số
    /// cho "khớp"; đúng/sai do <see cref="Judge"/> quyết sau cùng.
    /// </summary>
    public static IReadOnlyList<string> Validate(
        HomeworkVerifyOutput output,
        string? problem = null
    )
    {
        ArgumentNullException.ThrowIfNull(output);
        var checks = output.Checks ?? [];
        if (checks.Count == 0)
        {
            return ["checks: cần ít nhất một câu dữ kiện kèm phép thế."];
        }

        if (checks.Count > MaxChecks)
        {
            return [$"checks: tối đa {MaxChecks} phần tử."];
        }

        var errors = new List<string>();
        for (var i = 0; i < checks.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(checks[i].Fact))
            {
                errors.Add($"checks[{i}].fact: phải chép câu dữ kiện của đề.");
            }

            if (!TryParseNumeric(checks[i].Check, out _, out var error))
            {
                errors.Add($"checks[{i}].check \"{checks[i].Check}\": {error}");
            }
        }

        if (
            errors.Count == 0
            && problem is not null
            && Missing(problem, checks) is { Count: > 0 } missing
        )
        {
            errors.Add(
                $"checks: chưa có phép thế nào dùng số liệu {string.Join(", ", missing)} của đề. Thêm phần tử cho câu dữ kiện chứa số đó (giữ các phần tử cũ)."
            );
        }

        return errors;
    }

    /// <summary>Máy tính kết luận (xem điều kiện ở mô tả lớp).</summary>
    public static HomeworkVerdict Judge(string problem, HomeworkVerifyOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (!output.AskedMatches)
        {
            return HomeworkVerdict.Unsure("model báo đại lượng tính ra không phải thứ đề hỏi");
        }

        var checks = output.Checks ?? [];
        if (checks.Count == 0)
        {
            return HomeworkVerdict.Unsure("không có phép thế");
        }

        foreach (var c in checks)
        {
            if (!TryParseNumeric(c.Check, out var equation, out var error))
            {
                return HomeworkVerdict.Unsure($"phép thế không đọc được: {error}");
            }

            if (!equation!.Holds(EmptyValues, Tolerance))
            {
                return HomeworkVerdict.Unsure($"sai với đề: {c.Fact.Trim()} ({c.Check.Trim()})");
            }
        }

        var missing = Missing(problem, checks);
        return missing.Count > 0
            ? HomeworkVerdict.Unsure("chưa đối chiếu số liệu: " + string.Join(", ", missing))
            : new HomeworkVerdict(true, "khớp mọi câu dữ kiện");
    }

    /// <summary>Số liệu của đề chưa có mặt trong phép thế nào (xem <see cref="Covered"/>).</summary>
    public static IReadOnlyList<string> Missing(
        string problem,
        IReadOnlyList<HomeworkVerifyCheck> checks
    )
    {
        ArgumentNullException.ThrowIfNull(checks);
        var literals = new List<double>();
        foreach (var n in checks.SelectMany(c => Numbers(c.Check ?? string.Empty)))
        {
            literals.Add(n.Value);
            if (n.Numerator is { } a && n.Denominator is { } b)
            {
                literals.Add(a);
                literals.Add(b);
            }
        }

        return
        [
            .. ProblemNumbers(problem)
                .Where(n => !Covered(n, literals))
                .Select(n => n.Text)
                .Distinct(),
        ];
    }

    /// <summary>Một số liệu trong chữ: giá trị, có phải phần trăm, (nếu là phân số) tử/mẫu.</summary>
    public sealed record Number(
        string Text,
        double Value,
        bool Percent,
        double? Numerator,
        double? Denominator
    );

    /// <summary>Số liệu của đề (gộp "250 000", bỏ số thứ tự "Bài 3."/"Câu 2:" ở đầu).</summary>
    public static IReadOnlyList<Number> ProblemNumbers(string problem)
    {
        var text = LabelPrefix().Replace(problem ?? string.Empty, string.Empty);
        return Numbers(text);
    }

    private static readonly Dictionary<string, double> EmptyValues = [];

    private static List<Number> Numbers(string text)
    {
        var joined = HomeworkMath.JoinThousands(text);
        var result = new List<Number>();
        foreach (Match m in NumberPattern().Matches(joined))
        {
            var whole = Parse(m.Groups["a"].Value);
            if (m.Groups["b"].Success)
            {
                var den = Parse(m.Groups["b"].Value);
                if (den != 0)
                {
                    result.Add(new Number(m.Value, whole / den, false, whole, den));
                    continue;
                }
            }

            result.Add(new Number(m.Value, whole, m.Groups["p"].Success, null, null));
        }

        return result;
    }

    private static double Parse(string s) =>
        double.Parse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);

    /// <summary>Số liệu đề có mặt trong phép thế: đúng giá trị; phần trăm p dưới dạng p, p/100, 1 ± p/100; phân số a/b theo giá trị hoặc cả a lẫn b.</summary>
    private static bool Covered(Number n, IReadOnlyList<double> literals)
    {
        bool Has(double v) => literals.Any(l => Math.Abs(l - v) <= Tolerance * (1 + Math.Abs(v)));
        if (Has(n.Value))
        {
            return true;
        }

        if (n.Percent)
        {
            var f = n.Value / 100;
            return Has(f) || Has(1 + f) || Has(1 - f) || Has(100 + n.Value) || Has(100 - n.Value);
        }

        return n.Numerator is { } a && n.Denominator is { } b && Has(a) && Has(b);
    }

    private static bool TryParseNumeric(
        string? text,
        out HomeworkMath.Equation? equation,
        out string error
    )
    {
        if (
            !HomeworkMath.TryParseEquation(
                HomeworkMath.JoinThousands(text ?? string.Empty),
                out equation,
                out error
            )
        )
        {
            return false;
        }

        if (equation!.Names.Any())
        {
            error = "chỉ được dùng số (thay giá trị vào), không dùng chữ cái";
            equation = null;
            return false;
        }

        return true;
    }

    [GeneratedRegex(@"(?<a>[0-9]+(?:[.,][0-9]+)?)(?:\s*/\s*(?<b>[0-9]+))?(?<p>\s*%)?")]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"^\s*(?:Bài|Câu|Ví dụ)\s*[0-9]+[a-z]?\s*[.:)]", RegexOptions.IgnoreCase)]
    private static partial Regex LabelPrefix();
}
