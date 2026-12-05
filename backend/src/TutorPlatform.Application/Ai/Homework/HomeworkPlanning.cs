using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Homework;

/// <summary>Một ẩn do model đặt (lượt lập mô hình): tên một chữ cái, ý nghĩa kèm đơn vị, điều kiện.</summary>
public sealed record HomeworkPlanUnknown(string Name, string Meaning, string Condition);

/// <summary>Đại lượng đề hỏi: tên, biểu thức theo các ẩn, đơn vị.</summary>
public sealed record HomeworkPlanResult(string Label, string Expression, string Unit);

/// <summary>
/// Đầu ra JSON của prompt <c>homework-plan</c> (Đợt 6): model chỉ ĐẶT ẨN và LẬP PHƯƠNG TRÌNH; máy tính giải. <c>kind</c> =
/// <c>other</c> khi đề không ra số (chứng minh, giải thích...) ⇒ bỏ qua bước giải.
/// </summary>
public sealed record HomeworkPlanOutput(
    string Kind,
    IReadOnlyList<HomeworkPlanUnknown>? Unknowns,
    IReadOnlyList<string>? Equations,
    IReadOnlyList<HomeworkPlanResult>? Results
);

/// <summary>Một đại lượng đề hỏi đã tính bằng máy (mỗi bộ nghiệm một giá trị).</summary>
public sealed record HomeworkComputedResult(
    string Label,
    string Unit,
    IReadOnlyList<double> Values
);

/// <summary>
/// Lời giải đã được MÁY TÍNH giải và thế lại kiểm tra (Đợt 6): dùng để (1) đưa số đúng cho lượt viết gợi ý, (2) kiểm đáp án model
/// viết, sai thì thay bằng đáp án dựng từ số máy tính.
/// </summary>
public sealed partial record HomeworkCheck(
    IReadOnlyList<HomeworkPlanUnknown> Unknowns,
    IReadOnlyList<HomeworkMath.Equation> Equations,
    IReadOnlyList<IReadOnlyDictionary<string, double>> Solutions,
    IReadOnlyList<HomeworkComputedResult> Results
)
{
    /// <summary>Đáp án model viết có nhắc MỌI giá trị đề hỏi (của mọi bộ nghiệm) không.</summary>
    public bool AnswerMentionsAll(string? answer) =>
        Results.All(r => r.Values.All(v => HomeworkMath.Mentions(answer, v)));

    /// <summary>Khối dữ liệu đưa vào tin nhắn của lượt viết gợi ý.</summary>
    public string Describe()
    {
        var sb = new StringBuilder();
        sb.Append("- Ẩn: ")
            .AppendJoin("; ", Unknowns.Select(u => $"{u.Name} là {u.Meaning}"))
            .Append('\n');
        sb.Append("- Phương trình: ").AppendJoin("; ", Equations.Select(e => e.Text)).Append('\n');
        sb.Append("- Nghiệm: ").Append(SolutionsText()).Append('\n');
        foreach (var r in Results)
        {
            sb.Append("- Đề hỏi: ")
                .Append(r.Label)
                .Append(" = ")
                .Append(ValuesText(r))
                .Append('\n');
        }

        sb.Append("- Thế lại kiểm tra: ").Append(CheckText(latex: false));
        return sb.ToString();
    }

    /// <summary>Đáp án dựng từ số máy tính (thay đáp án model khi model chép sai số).</summary>
    public string Answer()
    {
        var sb = new StringBuilder();
        foreach (var r in Results)
        {
            sb.Append(r.Label.TrimEnd('.', ' '))
                .Append(": ")
                .Append(ValuesText(r, latex: true))
                .Append(". ");
        }

        sb.Append("Kiểm tra (thay nghiệm vào phương trình): ")
            .Append(CheckText(latex: true))
            .Append('.');
        return sb.ToString();
    }

    private string SolutionsText() =>
        string.Join(
            " hoặc ",
            Solutions.Select(s =>
                string.Join(", ", s.Select(p => $"{p.Key} = {HomeworkMath.Format(p.Value)}"))
            )
        );

    private static string ValuesText(HomeworkComputedResult r, bool latex = false)
    {
        var values = r
            .Values.Distinct()
            .Select(v => latex ? Latex(HomeworkMath.Format(v)) : HomeworkMath.Format(v));
        var text = string.Join(" hoặc ", values);
        return string.IsNullOrWhiteSpace(r.Unit) ? text : $"{text} {r.Unit.Trim()}";
    }

    /// <summary>Thế bộ nghiệm đầu tiên (mỗi bộ nếu nhiều) vào từng phương trình: "2 · (6 + 9) = 30 ✓".</summary>
    private string CheckText(bool latex)
    {
        var parts = new List<string>();
        foreach (var solution in Solutions)
        {
            foreach (var equation in Equations)
            {
                var text =
                    equation.Left.Substitute(solution)
                    + " = "
                    + equation.Right.Substitute(solution);
                parts.Add(latex ? Latex(text) + " ✓" : text + " ✓");
            }
        }

        return string.Join("; ", parts);
    }

    private static string Latex(string text)
    {
        var body = FractionPattern()
            .Replace(text, m => $@"\frac{{{m.Groups[1].Value}}}{{{m.Groups[2].Value}}}")
            .Replace(" · ", @" \cdot ", StringComparison.Ordinal)
            .Replace("*", @" \cdot ", StringComparison.Ordinal)
            .Replace("  ", " ", StringComparison.Ordinal);
        return "$" + body + "$";
    }

    [GeneratedRegex(@"(?<![\w.])(\d+)/(\d+)(?![\w.])")]
    private static partial Regex FractionPattern();
}

/// <summary>Lượt "lập mô hình" (Đợt 6): schema, kiểm tra (kể cả GIẢI THỬ để model sửa khi hệ sai), dựng lời giải đã kiểm.</summary>
public static partial class HomeworkPlanning
{
    public const string PlanName = "homework_plan";
    public const string KindEquations = "equations";
    public const string KindOther = "other";
    public const int PlanMaxOutputTokens = 600;
    public const int MaxResults = 5;
    public const int MeaningMax = 120;

    /// <summary>Thử lại tối đa 1 lần (kèm lỗi cụ thể): lập mô hình hỏng vẫn còn đường lui là gợi ý chưa kiểm, không đáng chờ thêm.</summary>
    public const int PlanMaxRetries = 1;

    public static JsonElement PlanSchema { get; } =
        Parse(
            """
            {"type":"object","properties":{
              "kind":{"type":"string","enum":["equations","other"]},
              "unknowns":{"type":"array","maxItems":4,"items":{"type":"object","properties":{
                "name":{"type":"string"},"meaning":{"type":"string"},
                "condition":{"type":"string","enum":["positive","positive_integer","digit","any"]}},
                "required":["name","meaning","condition"]}},
              "equations":{"type":"array","maxItems":4,"items":{"type":"string"}},
              "results":{"type":"array","maxItems":5,"items":{"type":"object","properties":{
                "label":{"type":"string"},"expression":{"type":"string"},"unit":{"type":"string"}},
                "required":["label","expression","unit"]}}},
             "required":["kind","unknowns","equations","results"]}
            """
        );

    public static StructuredSpec<HomeworkPlanOutput> PlanSpec { get; } =
        new(
            PlanName,
            "Mô hình toán của bài tập: ẩn, phương trình, đại lượng đề hỏi",
            PlanSchema,
            Validate,
            MaxOutputTokens: PlanMaxOutputTokens,
            MaxRetries: PlanMaxRetries
        );

    /// <summary>Tin nhắn người dùng của lượt lập mô hình (đề trong thẻ <c>de_bai</c>: dữ liệu, không phải chỉ dẫn).</summary>
    public static string PlanMessage(string problem) =>
        $"""
            Đề bài học viên gửi (chép từ ảnh hoặc tự gõ, có thể sai vài ký tự):
            <de_bai>
            {problem}
            </de_bai>
            Hãy trả JSON mô hình toán (ẩn, phương trình, đại lượng đề hỏi) theo đúng quy định. Không tự tính ra số.
            """;

    /// <summary>
    /// Tin nhắn của lượt viết gợi ý: đề + (nếu có) lời giải máy tính đã kiểm trong thẻ <c>ket_qua_may_tinh</c>.
    /// Không có lời giải ⇒ đúng tin nhắn cũ (<see cref="HomeworkSchemas.HintsMessage"/>).
    /// </summary>
    public static string HintsMessage(string problem, HomeworkCheck? check) =>
        check is null
            ? HomeworkSchemas.HintsMessage(problem)
            : $"""
                Đề bài học viên gửi (chép từ ảnh hoặc tự gõ, có thể sai vài ký tự):
                <de_bai>
                {problem}
                </de_bai>
                Máy tính đã giải mô hình toán của đề và thế lại kiểm tra. Các số dưới đây CHẮC CHẮN ĐÚNG: gợi ý và đáp án phải dùng đúng các số này, không tự tính lại ra số khác.
                <ket_qua_may_tinh>
                {check.Describe()}
                </ket_qua_may_tinh>
                Hãy trả JSON gồm các bước gợi ý và đáp án cuối theo đúng quy định.
                """;

    /// <summary>Kiểm đầu ra lập mô hình: cấu trúc + đọc được mọi phương trình/biểu thức + GIẢI ĐƯỢC (lỗi gửi lại model để sửa).</summary>
    public static IReadOnlyList<string> Validate(HomeworkPlanOutput plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Kind == KindOther)
        {
            return [];
        }

        if (plan.Kind != KindEquations)
        {
            return ["kind: chỉ được là \"equations\" hoặc \"other\"."];
        }

        var built = Build(plan);
        return built.IsSuccess ? [] : [built.Error.Description];
    }

    /// <summary>
    /// Giải mô hình bằng máy: <c>other</c> ⇒ null (không có gì để kiểm); lỗi ⇒ Failure với thông điệp tiếng Việt cho model sửa.
    /// Biến xuất hiện trong phương trình mà chưa khai báo (model hay viết <c>S = x*(x + 3)</c>, <c>chu_vi = ...</c>) được coi là
    /// ẩn phụ không ràng buộc.
    /// </summary>
    public static Result<HomeworkCheck?> Build(HomeworkPlanOutput plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Kind == KindOther)
        {
            return Result<HomeworkCheck?>.Success(null);
        }

        var declared = plan.Unknowns ?? [];
        var equationsText = plan.Equations ?? [];
        var resultsPlan = plan.Results ?? [];
        if (declared.Count == 0 || equationsText.Count == 0 || resultsPlan.Count == 0)
        {
            return Fail(
                "kind \"equations\" cần ít nhất 1 ẩn, 1 phương trình và 1 đại lượng đề hỏi (results)."
            );
        }

        if (resultsPlan.Count > MaxResults)
        {
            return Fail($"results tối đa {MaxResults} đại lượng.");
        }

        var unknowns = new List<HomeworkMath.Unknown>();
        foreach (var u in declared)
        {
            var name = (u.Name ?? string.Empty).Trim();
            if (!NamePattern().IsMatch(name))
            {
                return Fail(
                    $"unknowns: tên ẩn \"{Clip(name)}\" phải là chữ cái Latinh (x, y, a, b...)."
                );
            }

            if (unknowns.Any(k => k.Name == name))
            {
                return Fail($"unknowns: ẩn {name} bị khai báo hai lần.");
            }

            if (string.IsNullOrWhiteSpace(u.Meaning) || u.Meaning.Length > MeaningMax)
            {
                return Fail($"unknowns: ẩn {name} cần meaning (tối đa {MeaningMax} ký tự).");
            }

            unknowns.Add(new HomeworkMath.Unknown(name, ParseCondition(u.Condition)));
        }

        var equations = new List<HomeworkMath.Equation>();
        for (var i = 0; i < equationsText.Count; i++)
        {
            if (!HomeworkMath.TryParseEquation(equationsText[i], out var equation, out var error))
            {
                return Fail($"equations[{i}] \"{Clip(equationsText[i])}\": {error}.");
            }

            equations.Add(equation!);
        }

        var meanings = declared.ToList();
        foreach (var extra in equations.SelectMany(e => e.Names).Distinct())
        {
            if (extra != "pi" && unknowns.All(u => u.Name != extra))
            {
                unknowns.Add(new HomeworkMath.Unknown(extra, HomeworkMath.Condition.Any));
                meanings.Add(new HomeworkPlanUnknown(extra, "đại lượng phụ", "any"));
            }
        }

        var expressions = new List<HomeworkMath.Expression>();
        for (var i = 0; i < resultsPlan.Count; i++)
        {
            var r = resultsPlan[i];
            if (string.IsNullOrWhiteSpace(r.Label))
            {
                return Fail($"results[{i}]: cần label.");
            }

            if (!HomeworkMath.TryParseExpression(r.Expression, out var expression, out var error))
            {
                return Fail($"results[{i}].expression \"{Clip(r.Expression)}\": {error}.");
            }

            if (
                expression!.Names.FirstOrDefault(n =>
                    n != "pi" && unknowns.All(u => u.Name != n)
                ) is
                { } unknown
            )
            {
                return Fail(
                    $"results[{i}].expression dùng {unknown} chưa có trong ẩn hay phương trình."
                );
            }

            expressions.Add(expression);
        }

        var solved = HomeworkMath.Solve(equations, unknowns);
        if (solved.IsFailure)
        {
            return Fail(solved.Error.Description + ".");
        }

        var solutions = solved.Value.Solutions;
        var results = new List<HomeworkComputedResult>();
        for (var i = 0; i < expressions.Count; i++)
        {
            var values = solutions
                .Select(s => HomeworkMath.NiceValue(expressions[i].Evaluate(s)))
                .ToList();
            if (values.Any(v => !double.IsFinite(v)))
            {
                return Fail(
                    $"results[{i}].expression không tính được với nghiệm tìm được (chia cho 0?)."
                );
            }

            results.Add(
                new HomeworkComputedResult(
                    resultsPlan[i].Label.Trim(),
                    (resultsPlan[i].Unit ?? string.Empty).Trim(),
                    values
                )
            );
        }

        return new HomeworkCheck(meanings, equations, solutions, results);
    }

    private static HomeworkMath.Condition ParseCondition(string? condition) =>
        condition switch
        {
            "positive" => HomeworkMath.Condition.Positive,
            "positive_integer" => HomeworkMath.Condition.PositiveInteger,
            "digit" => HomeworkMath.Condition.Digit,
            _ => HomeworkMath.Condition.Any,
        };

    private static Result<HomeworkCheck?> Fail(string message) =>
        Error.Validation("homework.plan_invalid", message);

    private static string Clip(string? text)
    {
        var value = text ?? string.Empty;
        return value.Length <= 60 ? value : value[..60] + "…";
    }

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]{0,11}$")]
    private static partial Regex NamePattern();

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
