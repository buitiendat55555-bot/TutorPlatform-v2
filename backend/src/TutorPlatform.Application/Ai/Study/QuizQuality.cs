using System.Text;
using System.Text.RegularExpressions;
using TutorPlatform.Application.Ai.Study.Schemas;

namespace TutorPlatform.Application.Ai.Study;

/// <summary>
/// Kiểm chất lượng câu trắc nghiệm do model soạn, sau khi đã qua schema (Đợt 20). Lỗi gặp khi quay video Đợt 19: model 3B viết câu
/// hỏi bị cụt ("…có nghiệm khi Δ ≥"). Mỗi lỗi trả về là chỉ dẫn gửi lại model (<c>StructuredGenerator</c> sinh lại tối đa 2 lần),
/// không hiển thị cho người dùng. Luật cố tình hẹp để không bắt nhầm câu điền khuyết hợp lệ ("Nghiệm của phương trình là:").
/// <list type="bullet">
/// <item>Câu hỏi/lựa chọn <b>cụt</b>: kết thúc bằng phép toán hoặc dấu so sánh, bằng từ nối ("khi", "và", "hoặc"…), bằng "…",
/// hoặc mở ngoặc/công thức mà không đóng.</item>
/// <item>Câu hỏi <b>trùng</b> nhau (so sau khi bỏ dấu câu, khoảng trắng, hoa thường).</item>
/// <item><b>Thiếu đáp án đúng</b>: lựa chọn đúng là "tất cả/không có đáp án nào…", hoặc lời giải thích nhắc đúng nguyên văn một lựa
/// chọn khác mà không nhắc lựa chọn được đánh dấu đúng.</item>
/// </list>
/// </summary>
public static partial class QuizQuality
{
    /// <summary>Từ nối không thể đứng cuối một câu hỏi trọn vẹn. Không gồm "là", "bằng", "cho" vì câu điền khuyết hay kết thúc bằng chúng.</summary>
    private static readonly HashSet<string> DanglingWords = new(StringComparer.Ordinal)
    {
        "khi",
        "và",
        "hoặc",
        "của",
        "với",
        "thì",
        "nếu",
        "rằng",
        "để",
        "mà",
        "vì",
        "do",
        "từ",
        "tại",
        "theo",
        "nên",
        "nhưng",
        "hay",
    };

    /// <summary>Dấu/phép toán không thể đứng cuối: thiếu vế phải.</summary>
    private const string DanglingOperators = "=<>≥≤≠+−-×*/^÷,;(\\";

    public static IReadOnlyList<string> Check(QuizDto quiz)
    {
        ArgumentNullException.ThrowIfNull(quiz);
        var errors = new List<string>();
        if (quiz.Questions is null)
        {
            return errors;
        }

        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < quiz.Questions.Count; i++)
        {
            var q = quiz.Questions[i];
            if (q?.Question is null || q.Options is null)
            {
                continue;
            }

            if (IsTruncated(q.Question))
            {
                errors.Add(
                    $"questions[{i}].question: câu hỏi bị cụt (\"{Tail(q.Question)}\"). Viết lại thành câu hỏi trọn vẹn, đủ vế, kết thúc bằng dấu chấm hỏi."
                );
            }

            for (var j = 0; j < q.Options.Count; j++)
            {
                if (q.Options[j] is { } option && IsTruncated(option))
                {
                    errors.Add(
                        $"questions[{i}].options[{j}]: lựa chọn bị cụt (\"{Tail(option)}\"). Viết lựa chọn đầy đủ."
                    );
                }
            }

            if (StudyRepair.HasOptionLabels(q))
            {
                errors.Add(
                    $"questions[{i}].options: không ghi nhãn A/B/C/D trong lựa chọn (ứng dụng tự đánh nhãn)."
                );
            }

            // Các luật sau chấm trên lựa chọn đã bỏ nhãn: "{0} Một nghiệm kép" và "{3} Một nghiệm kép" là trùng.
            q = StudyRepair.StripLabels(q);
            if (
                q.Options.Where(o => o is not null)
                    .Select(OptionKey)
                    .Distinct(StringComparer.Ordinal)
                    .Count() < q.Options.Count(o => o is not null)
            )
            {
                errors.Add(
                    $"questions[{i}].options: hai lựa chọn có cùng nội dung. 4 lựa chọn phải khác nhau."
                );
            }

            // "A", "B", "C" làm lựa chọn (3B gộp đáp án vào lựa chọn đầu rồi điền nhãn vào các ô còn lại). Một ô "C" lẻ có thể là
            // đáp án thật (ký hiệu Cacbon) nên cần từ hai ô trở lên.
            if (q.Options.Count(o => o is not null && BareLabel().IsMatch(o)) >= 2)
            {
                errors.Add(
                    $"questions[{i}].options: lựa chọn chỉ là nhãn (\"A\", \"B\"…). Mỗi lựa chọn phải là một nội dung trả lời."
                );
            }

            for (var j = 0; j < q.Options.Count; j++)
            {
                if (q.Options[j] is not { } option)
                {
                    continue;
                }

                if (PackedLabel().Count(option) >= 2)
                {
                    errors.Add(
                        $"questions[{i}].options[{j}]: gộp nhiều đáp án vào một lựa chọn. Mỗi lựa chọn chỉ một nội dung."
                    );
                }
            }

            if (q.Explanation is { } explanation && EndsWithOperator(explanation))
            {
                errors.Add(
                    $"questions[{i}].explanation: lời giải thích bị cụt (\"{Tail(explanation)}\"). Viết đầy đủ."
                );
            }

            var key = Key(q.Question);
            if (key.Length > 0 && !seen.TryAdd(key, i))
            {
                errors.Add(
                    $"questions[{i}]: trùng với questions[{seen[key]}]. Thay bằng một câu hỏi khác về nội dung khác."
                );
            }

            if ((MissingCorrect(q) ?? QuadraticAnswer(q)) is { } missing)
            {
                errors.Add($"questions[{i}]: {missing}");
            }
        }

        return errors;
    }

    /// <summary>Chữ có vẻ bị cắt giữa chừng (dùng cho câu hỏi và lựa chọn).</summary>
    public static bool IsTruncated(string text)
    {
        var t = TrimEnd(text);
        if (t.Length == 0)
        {
            return true;
        }

        var raw = text.TrimEnd();
        if (raw.EndsWith("...", StringComparison.Ordinal) || raw.EndsWith('…'))
        {
            return true;
        }

        if (EndsWithOperator(text))
        {
            return true;
        }

        // Đợt 21 (lỗi thật khi quay video): "…có nghiệm khi Δ ≥ không?" — dấu so sánh thiếu vế phải, chữ đi ngay sau
        // là từ để hỏi/từ nối nên EndsWithOperator không bắt được.
        if (ComparisonMissingOperand().IsMatch(text))
        {
            return true;
        }

        // "Phương trình có nghiệm khi?" là câu hỏi ngắn hợp lệ; chữ dừng ở từ nối mà KHÔNG có dấu hỏi/hai chấm mới là cụt.
        var closed = text.TrimEnd().EndsWith('?') || text.TrimEnd().EndsWith(':');
        var lastWord = LastWord().Match(t);
        if (
            !closed
            && lastWord.Success
            && DanglingWords.Contains(lastWord.Value.ToLowerInvariant())
        )
        {
            return true;
        }

        return Unclosed(t);
    }

    /// <summary>Kết thúc bằng phép toán/dấu so sánh (bỏ qua dấu câu cuối: "Δ ≥ ?" vẫn cụt).</summary>
    private static bool EndsWithOperator(string text)
    {
        var t = TrimEnd(text);
        return t.Length > 0 && DanglingOperators.Contains(t[^1], StringComparison.Ordinal);
    }

    /// <summary>Mở ngoặc/công thức nhiều hơn đóng. "[0; 1)" (nửa khoảng) cân bằng khi gộp hai loại ngoặc.</summary>
    private static bool Unclosed(string t)
    {
        int open = 0,
            close = 0,
            braceOpen = 0,
            braceClose = 0,
            dollars = 0;
        foreach (var ch in t)
        {
            switch (ch)
            {
                case '(' or '[':
                    open++;
                    break;
                case ')' or ']':
                    close++;
                    break;
                case '{':
                    braceOpen++;
                    break;
                case '}':
                    braceClose++;
                    break;
                case '$':
                    dollars++;
                    break;
            }
        }

        return open > close || braceOpen > braceClose || dollars % 2 == 1;
    }

    private static string? MissingCorrect(QuizQuestionDto q)
    {
        if (
            q.CorrectIndex < 0
            || q.CorrectIndex >= q.Options.Count
            || q.Options[q.CorrectIndex] is not { } correct
        )
        {
            return null; // validator schema đã báo.
        }

        if (NoneOrAll().IsMatch(correct))
        {
            return "đáp án đúng không được là \"tất cả/không có đáp án nào\". Đáp án đúng phải là một nội dung cụ thể nằm trong 4 lựa chọn.";
        }

        if (q.Explanation is null)
        {
            return null;
        }

        // Lời giải thích nhắc NGUYÊN VĂN đúng một lựa chọn khác (đủ dài để không trùng tình cờ) mà không nhắc lựa chọn được đánh dấu
        // đúng ⇒ correctIndex chỉ sai chỗ hoặc thiếu đáp án đúng trong các lựa chọn.
        var explanation = Key(q.Explanation);
        var correctKey = Key(correct);
        if (
            correctKey.Length < MinQuotedChars
            || explanation.Contains(correctKey, StringComparison.Ordinal)
        )
        {
            return null;
        }

        var others = q
            .Options.Select((o, j) => (Key: Key(o ?? string.Empty), Index: j))
            .Where(o => o.Index != q.CorrectIndex && o.Key.Length >= MinQuotedChars)
            .Where(o => explanation.Contains(o.Key, StringComparison.Ordinal))
            .ToList();
        return others.Count == 1
            ? $"lời giải thích nói đáp án là options[{others[0].Index}] nhưng correctIndex là {q.CorrectIndex}. Sửa correctIndex hoặc sửa lựa chọn để đáp án đúng có trong 4 lựa chọn."
            : null;
    }

    private const int MinQuotedChars = 6;

    /// <summary>
    /// Câu hỏi về MỘT phương trình bậc hai có hệ số số (vd. "Δ của x² − 7x + 3 = 0 bằng bao nhiêu?", "… có bao nhiêu nghiệm?"):
    /// máy tự tính Δ rồi đối chiếu lựa chọn đúng. 3B từng đánh dấu Δ = 25 trong khi đúng là 37 và không lựa chọn nào là 37.
    /// Câu giả định ("Nếu Δ = 9 thì…"), Δ' hoặc có từ hai phương trình trở lên thì bỏ qua.
    /// </summary>
    private static string? QuadraticAnswer(QuizQuestionDto q)
    {
        var text = Math(q.Question);
        if (
            text.Contains("Δ'", StringComparison.Ordinal)
            || text.Contains("Δ’", StringComparison.Ordinal)
            || Hypothetical().IsMatch(text)
        )
        {
            return null;
        }

        if (q.CorrectIndex < 0 || q.CorrectIndex >= q.Options.Count)
        {
            return null;
        }

        var equations = Quadratic().Matches(text);
        if (
            equations.Count != 1
            || !TryCoefficients(equations[0], out var a, out var b, out var c)
            || a == 0
        )
        {
            return null;
        }

        var delta = (b * b) - (4 * a * c);
        var options = q.Options.Select(o => Math(o ?? string.Empty)).ToList();
        if (AsksDelta().IsMatch(text))
        {
            var values = options.Select(OptionNumber).ToList();
            if (values.Any(v => v is null))
            {
                return null; // lựa chọn không phải số: không chấm được.
            }

            var matching = values
                .Select((v, j) => (v, j))
                .Where(x => x.v == delta)
                .Select(x => x.j)
                .ToList();
            if (matching.Count == 0)
            {
                return $"thiếu đáp án đúng: Δ = b² − 4ac = {Fmt(delta)} nhưng không lựa chọn nào bằng {Fmt(delta)}. Tính lại Δ, đặt {Fmt(delta)} vào một lựa chọn và sửa correctIndex.";
            }

            return matching.Contains(q.CorrectIndex)
                ? null
                : $"đáp án sai: Δ = b² − 4ac = {Fmt(delta)} là options[{matching[0]}] nhưng correctIndex là {q.CorrectIndex}.";
        }

        if (AsksRootCount().IsMatch(text))
        {
            var kinds = options.Select(RootKind).ToList();
            var expected =
                delta > 0 ? RootCount.Two
                : delta == 0 ? RootCount.Double
                : RootCount.None;
            if (kinds[q.CorrectIndex] != expected && kinds.Contains(expected))
            {
                return $"đáp án sai: Δ = {Fmt(delta)} nên phương trình {Describe(expected)}, nhưng correctIndex chọn lựa chọn khác. Sửa correctIndex.";
            }

            if (kinds.All(k => k is not null) && !kinds.Contains(expected))
            {
                return $"thiếu đáp án đúng: Δ = {Fmt(delta)} nên phương trình {Describe(expected)}, nhưng không lựa chọn nào nói vậy.";
            }
        }

        return null;
    }

    /// <summary>
    /// Sửa nhẹ (Đợt 21, chạy trong <c>StudyRepair.Quiz</c>): qwen2.5:3b hay viết "…có nghiệm khi Δ ≥ không?" (thiếu vế phải) và lặp
    /// lại dù được báo lỗi. Khi ít nhất hai lựa chọn là một điều kiện so sánh (Δ ≥ 0, Δ &gt; 0…) thì vế phải nằm sẵn ở lựa chọn ⇒
    /// đổi đuôi câu thành "khi nào?". Không khớp thì giữ nguyên để bước kiểm chặn và model sinh lại.
    /// </summary>
    public static QuizQuestionDto FixDanglingComparison(QuizQuestionDto q)
    {
        if (q?.Question is null || q.Options is null)
        {
            return q!;
        }

        if (q.Options.Count(o => o is not null && Comparison().IsMatch(o)) < 2)
        {
            return q;
        }

        var fixedText = DanglingWhen().Replace(q.Question, "khi nào?");
        return fixedText == q.Question ? q : q with { Question = fixedText };
    }

    [GeneratedRegex(
        @"khi\s+\S{1,8}\s*[=<>≥≤≠]\s*không\s*\?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex DanglingWhen();

    [GeneratedRegex(@"[=<>≥≤≠]\s*-?\d", RegexOptions.CultureInvariant, 200)]
    private static partial Regex Comparison();

    /// <summary>
    /// Sửa nhẹ (chạy trong <c>StudyRepair.Quiz</c>): câu về một phương trình cụ thể mà correctIndex sai trong khi ĐÚNG MỘT lựa chọn
    /// khớp kết quả máy tính (giá trị Δ hoặc số nghiệm) VÀ lời giải thích của model có chính giá trị Δ đó (model tính đúng, chỉ đặt
    /// sai vị trí) ⇒ đặt lại correctIndex. Thiếu đáp án đúng hoặc lời giải thích lệch thì giữ nguyên để model sinh lại.
    /// </summary>
    public static QuizQuestionDto FixAnswer(QuizQuestionDto q)
    {
        if (q?.Question is null || q.Options is null || q.Explanation is null)
        {
            return q!;
        }

        var target = ExpectedIndex(q);
        return target is { } index && index != q.CorrectIndex ? q with { CorrectIndex = index } : q;
    }

    private static int? ExpectedIndex(QuizQuestionDto q)
    {
        if (Equation(q) is not { } delta)
        {
            return null;
        }

        var text = Math(q.Question);
        var options = q.Options.Select(o => Math(o ?? string.Empty)).ToList();
        List<int> matching;
        if (AsksDelta().IsMatch(text))
        {
            var values = options.Select(OptionNumber).ToList();
            matching =
            [
                .. values.Select((v, j) => (v, j)).Where(x => x.v == delta).Select(x => x.j),
            ];
        }
        else if (AsksRootCount().IsMatch(text))
        {
            var expected =
                delta > 0 ? RootCount.Two
                : delta == 0 ? RootCount.Double
                : RootCount.None;
            matching =
            [
                .. options
                    .Select((o, j) => (k: RootKind(o), j))
                    .Where(x => x.k == expected)
                    .Select(x => x.j),
            ];
        }
        else
        {
            return null;
        }

        var numbers = DeltaInText()
            .Matches(Math(q.Explanation).Replace(" ", string.Empty, StringComparison.Ordinal));
        var explained = numbers.Any(m =>
            decimal.TryParse(
                m.Groups["n"].Value.Replace(',', '.'),
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture,
                out var v
            )
            && v == delta
        );
        return matching.Count == 1 && explained ? matching[0] : null;
    }

    /// <summary>Δ của phương trình duy nhất trong câu hỏi (null nếu câu giả định, Δ', không có hoặc có nhiều phương trình).</summary>
    private static decimal? Equation(QuizQuestionDto q)
    {
        var text = Math(q.Question);
        if (
            text.Contains("Δ'", StringComparison.Ordinal)
            || text.Contains("Δ’", StringComparison.Ordinal)
            || Hypothetical().IsMatch(text)
        )
        {
            return null;
        }

        var equations = Quadratic().Matches(text);
        if (
            equations.Count != 1
            || !TryCoefficients(equations[0], out var a, out var b, out var c)
            || a == 0
        )
        {
            return null;
        }

        return (b * b) - (4 * a * c);
    }

    /// <summary>"Δ = 49 - 12 = 37" ⇒ mọi số đứng sau dấu "=" (đã bỏ khoảng trắng).</summary>
    [GeneratedRegex(@"=(?<n>-?\d+(?:[.,]\d+)?)(?![\d²^])", RegexOptions.CultureInvariant, 200)]
    private static partial Regex DeltaInText();

    private enum RootCount
    {
        Two,
        Double,
        None,
    }

    private static string Describe(RootCount kind) =>
        kind switch
        {
            RootCount.Two => "có hai nghiệm phân biệt",
            RootCount.Double => "có nghiệm kép",
            _ => "vô nghiệm",
        };

    private static RootCount? RootKind(string option)
    {
        var o = option.ToLowerInvariant();
        if (
            o.Contains("vô nghiệm", StringComparison.Ordinal)
            || NoRoots().IsMatch(o)
            || ZeroRoots().IsMatch(o)
        )
        {
            return RootCount.None;
        }

        if (o.Contains("kép", StringComparison.Ordinal))
        {
            return RootCount.Double;
        }

        if (o.Contains("phân biệt", StringComparison.Ordinal) || TwoRoots().IsMatch(o))
        {
            return RootCount.Two;
        }

        return null; // "một nghiệm", "vô số nghiệm"… không xếp loại được.
    }

    /// <summary>Chữ toán thống nhất: chuẩn hoá thuật ngữ, dấu trừ, x^2 → x².</summary>
    private static string Math(string text) =>
        TutorPlatform
            .Application.Ai.Text.MathTerms.Normalize(text)
            .Replace('−', '-')
            .Replace('–', '-')
            .Replace("^2", "²", StringComparison.Ordinal);

    private static bool TryCoefficients(Match m, out decimal a, out decimal b, out decimal c)
    {
        a = Coefficient(m.Groups["a"].Value, true);
        b = m.Groups["b"].Success ? Coefficient(m.Groups["b"].Value, true) : 0;
        c = m.Groups["c"].Success ? Coefficient(m.Groups["c"].Value, false) : 0;
        return true;
    }

    private static decimal Coefficient(string raw, bool withX)
    {
        var t = raw.Replace(" ", string.Empty, StringComparison.Ordinal).Replace(',', '.');
        if (withX && (t is "" or "+" || t == "-"))
        {
            return t == "-" ? -1 : 1;
        }

        return decimal.Parse(t, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static decimal? OptionNumber(string option)
    {
        var m = OptionValue().Match(option.Trim());
        return m.Success
            ? decimal.Parse(
                m.Groups["n"]
                    .Value.Replace(" ", string.Empty, StringComparison.Ordinal)
                    .Replace(',', '.'),
                System.Globalization.CultureInfo.InvariantCulture
            )
            : null;
    }

    private static string Fmt(decimal value) =>
        value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>ax² + bx + c = 0 với hệ số số (a, b có thể ẩn = 1; thiếu bx hoặc c).</summary>
    [GeneratedRegex(
        @"(?<![\w.,])(?<a>[-+]?\s*\d*(?:[.,]\d+)?)\s*x²\s*(?:(?<b>[-+]\s*\d*(?:[.,]\d+)?)\s*x(?![²\w]))?\s*(?<c>[-+]\s*\d+(?:[.,]\d+)?)?\s*=\s*0(?!\d|[.,]\d)",
        RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex Quadratic();

    /// <summary>Hỏi giá trị Δ ("Δ của … bằng bao nhiêu", "tính Δ", "giá trị của Δ").</summary>
    [GeneratedRegex(
        @"(tính|giá\s+trị\s+(của\s+)?)\s*(biệt\s+thức\s+)?Δ|Δ[^?.]{0,60}(bằng|là)\s*(bao\s+nhiêu|\?|:|$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex AsksDelta();

    [GeneratedRegex(
        @"(bao\s+nhiêu|mấy)\s+nghiệm|số\s+nghiệm|có\s+nghiệm\s+như\s+thế\s+nào|có\s+nghiệm\s+(hay\s+)?không",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex AsksRootCount();

    /// <summary>Lựa chọn chỉ là nhãn: "A", "{B}", "C.", "{3}" (số trần "0", "1" là đáp án số hợp lệ nên không tính).</summary>
    [GeneratedRegex(
        @"^\s*(?:[{(\[]?[A-D][})\].:]?|\{[0-4]\}|\([0-4]\))\s*$",
        RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex BareLabel();

    /// <summary>Nhãn nằm trong lựa chọn: "{A} a > 0, {B} a < 0…".</summary>
    /// <summary>Dấu so sánh mà ngay sau là từ để hỏi/từ nối thay cho vế phải ("Δ ≥ không?", "x = thì").</summary>
    [GeneratedRegex(
        @"[=<>≥≤≠]\s*(?:không|thì|khi|và|hoặc|hay)(?!\w)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex ComparisonMissingOperand();

    [GeneratedRegex(@"\{[A-Da-d0-4]\}", RegexOptions.CultureInvariant, 200)]
    private static partial Regex PackedLabel();

    [GeneratedRegex(
        @"^\s*(nếu|giả\s+sử|cho\s+biết)\s",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex Hypothetical();

    [GeneratedRegex(@"không\s+(có\s+)?nghiệm", RegexOptions.CultureInvariant, 200)]
    private static partial Regex NoRoots();

    [GeneratedRegex(@"^\s*0\s+nghiệm", RegexOptions.CultureInvariant, 200)]
    private static partial Regex ZeroRoots();

    [GeneratedRegex(@"(hai|2)\s+nghiệm", RegexOptions.CultureInvariant, 200)]
    private static partial Regex TwoRoots();

    /// <summary>Lựa chọn chỉ là một số (có thể kèm "Δ ="): "37", "Δ = -39", "x = 2,5".</summary>
    [GeneratedRegex(
        @"^(?:Δ\s*=\s*)?(?<n>-?\s*\d+(?:[.,]\d+)?)$",
        RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex OptionValue();

    private static string TrimEnd(string text) =>
        text.TrimEnd(' ', '\t', '\n', '\r', '?', '.', '!', '"', '\'', '”');

    private static string Tail(string text)
    {
        var t = text.Trim();
        return t.Length <= 40 ? t : "…" + t[^40..];
    }

    /// <summary>Khoá so trùng lựa chọn: giữ ký hiệu ("-b/a" khác "b/a"), chỉ gộp khoảng trắng, hoa thường và dấu chấm cuối.</summary>
    private static string OptionKey(string text) =>
        string.Join(
                ' ',
                text.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            )
            .TrimEnd('.');

    /// <summary>Khoá so trùng câu hỏi (dùng khi gom câu đạt từ nhiều lần thử).</summary>
    public static string QuestionKey(string question) => Key(question ?? string.Empty);

    /// <summary>Khoá so trùng: chữ thường, bỏ dấu câu và khoảng trắng.</summary>
    private static string Key(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.ToLowerInvariant())
        {
            if (!char.IsWhiteSpace(ch) && !char.IsPunctuation(ch))
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"[\p{L}]+$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex LastWord();

    [GeneratedRegex(
        @"^\s*(tất\s+cả(\s+các)?\s+(đáp\s+án|ý|câu|phương\s+án)|cả\s+[a-d]\s*(,|và)|không\s+có\s+(đáp\s+án|phương\s+án|ý)\s*(nào)?\s*đúng|không\s+(đáp\s+án|ý)\s+nào)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex NoneOrAll();
}
