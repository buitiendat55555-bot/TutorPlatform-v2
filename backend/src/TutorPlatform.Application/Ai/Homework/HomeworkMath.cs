using System.Globalization;
using System.Text;

namespace TutorPlatform.Application.Ai.Homework;

/// <summary>
/// Máy tính nhỏ cho gợi ý bài tập (Đợt 6): đọc biểu thức/phương trình dạng máy tính (<c>2*(x + 3) = 30</c>, <c>x/50 + x/40 = 9</c>,
/// <c>x^2</c>, <c>20%</c>), giải hệ tối đa <see cref="MaxUnknowns"/> ẩn bằng Newton nhiều điểm xuất phát rồi THẾ LẠI kiểm tra.
/// Lý do (đo thật Đợt 5–6): qwen2.5 3B/7B lập phương trình đúng nhưng tính nhẩm sai (7B: 2·20 + 4·16 "= 100"), nên phần số học
/// giao cho code. Thuần C#, không cấp phát lớn, không gọi ra ngoài; đầu vào do model sinh nên mọi lỗi đều trả về dưới dạng
/// thông điệp, không ném.
/// </summary>
public static class HomeworkMath
{
    public const int MaxUnknowns = 4;
    public const int MaxExpressionChars = 200;
    public const int MaxSolutions = 4;

    private const int MaxIterations = 80;
    private const double ResidualTolerance = 1e-9;
    private const int MaxDenominator = 100;

    private static readonly double[] Seeds =
    [
        1,
        2,
        5,
        10,
        30,
        100,
        1000,
        10000,
        100000,
        0.5,
        0.1,
        -1,
        -10,
    ];

    // ===== Biểu thức =====

    /// <summary>Biểu thức đã đọc: hàm tính theo giá trị các ẩn + danh sách token để in lại khi thế số.</summary>
    public sealed class Expression
    {
        internal Expression(Node root, IReadOnlyList<Token> tokens, IReadOnlyList<string> names)
        {
            Root = root;
            Tokens = tokens;
            Names = names;
        }

        internal Node Root { get; }

        internal IReadOnlyList<Token> Tokens { get; }

        /// <summary>Các tên biến xuất hiện (theo thứ tự gặp).</summary>
        public IReadOnlyList<string> Names { get; }

        public double Evaluate(IReadOnlyDictionary<string, double> values) => Root.Eval(values);

        /// <summary>In lại biểu thức với mỗi biến thay bằng giá trị (để học sinh thấy phép thế lại).</summary>
        public string Substitute(IReadOnlyDictionary<string, double> values)
        {
            var sb = new StringBuilder();
            Token? previous = null;
            foreach (var token in Tokens)
            {
                var text = token.Kind switch
                {
                    TokenKind.Name when values.TryGetValue(token.Text, out var v) => Wrap(v),
                    _ => token.Text,
                };
                if (previous is { } p && NeedsSpace(p, token))
                {
                    sb.Append(' ');
                }

                // Nhân ngầm (2x, 3(x+1)) phải hiện dấu nhân sau khi thế số: 2·6 chứ không phải 26.
                if (
                    previous is { } q
                    && ImplicitMultiplication(q, token)
                    && token.Kind is TokenKind.Name or TokenKind.Number or TokenKind.Open
                )
                {
                    sb.Append(" · ");
                }

                sb.Append(text);
                previous = token;
            }

            return sb.ToString();

            static string Wrap(double v)
            {
                var text = Format(v);
                return v < 0 || text.Contains('/', StringComparison.Ordinal) ? $"({text})" : text;
            }
        }

        private static bool NeedsSpace(Token previous, Token current) =>
            current.Kind is TokenKind.Plus or TokenKind.Minus or TokenKind.Equals
            || (
                previous.Kind is TokenKind.Plus or TokenKind.Minus or TokenKind.Equals
                && !previous.Unary
            );
    }

    /// <summary>Phương trình <c>trái = phải</c>; phần dư = trái − phải.</summary>
    public sealed record Equation(string Text, Expression Left, Expression Right)
    {
        public IEnumerable<string> Names => Left.Names.Concat(Right.Names).Distinct();

        public double Residual(IReadOnlyDictionary<string, double> values) =>
            Left.Evaluate(values) - Right.Evaluate(values);

        /// <summary>Phần dư đủ nhỏ so với độ lớn hai vế.</summary>
        public bool Holds(IReadOnlyDictionary<string, double> values, double tolerance = 1e-7)
        {
            var left = Left.Evaluate(values);
            var right = Right.Evaluate(values);
            return double.IsFinite(left)
                && double.IsFinite(right)
                && Math.Abs(left - right) <= tolerance * (1 + Math.Abs(left) + Math.Abs(right));
        }
    }

    public static bool TryParseExpression(
        string? text,
        out Expression? expression,
        out string error
    )
    {
        expression = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            error = "biểu thức rỗng";
            return false;
        }

        if (text.Length > MaxExpressionChars)
        {
            error = $"biểu thức dài quá {MaxExpressionChars} ký tự";
            return false;
        }

        if (!Tokenize(text, out var tokens, out error))
        {
            return false;
        }

        var parser = new Parser(tokens);
        if (!parser.TryParse(out var root, out error))
        {
            return false;
        }

        expression = new Expression(
            root!,
            tokens,
            [.. tokens.Where(t => t.Kind == TokenKind.Name).Select(t => t.Text).Distinct()]
        );
        return true;
    }

    public static bool TryParseEquation(string? text, out Equation? equation, out string error)
    {
        equation = null;
        var source = (text ?? string.Empty).Trim();
        var parts = source.Split('=');
        if (parts.Length != 2)
        {
            error = "phải có đúng một dấu =";
            return false;
        }

        if (!TryParseExpression(parts[0], out var left, out error))
        {
            error = "vế trái: " + error;
            return false;
        }

        if (!TryParseExpression(parts[1], out var right, out error))
        {
            error = "vế phải: " + error;
            return false;
        }

        equation = new Equation(source, left!, right!);
        return true;
    }

    // ===== Giải hệ =====

    /// <summary>Ràng buộc của một ẩn (lọc nghiệm: độ dài âm, số con vật lẻ... bị loại).</summary>
    public enum Condition
    {
        Any,
        Positive,
        PositiveInteger,
        Digit,
    }

    public sealed record Unknown(string Name, Condition Condition);

    /// <summary>Kết quả giải: các bộ nghiệm (đã làm tròn về phân số đẹp nếu được và đã thế lại đúng).</summary>
    public sealed record SolveResult(IReadOnlyList<IReadOnlyDictionary<string, double>> Solutions);

    /// <summary>
    /// Giải hệ <paramref name="equations"/> theo <paramref name="unknowns"/> (số phương trình phải bằng số ẩn). Trả lỗi (tiếng
    /// Việt, gửi lại cho model sửa) khi: số ẩn/phương trình lệch, quá nhiều ẩn, không có nghiệm thoả điều kiện, hoặc quá nhiều
    /// nghiệm (hệ thiếu phương trình).
    /// </summary>
    public static Common.Results.Result<SolveResult> Solve(
        IReadOnlyList<Equation> equations,
        IReadOnlyList<Unknown> unknowns
    )
    {
        ArgumentNullException.ThrowIfNull(equations);
        ArgumentNullException.ThrowIfNull(unknowns);
        var names = unknowns.Select(u => u.Name).ToArray();
        if (names.Length == 0 || names.Length > MaxUnknowns)
        {
            return Fail($"cần từ 1 đến {MaxUnknowns} ẩn (đang có {names.Length})");
        }

        if (equations.Count != names.Length)
        {
            return Fail(
                $"số phương trình ({equations.Count}) phải bằng số ẩn ({names.Length}: {string.Join(", ", names)})"
            );
        }

        foreach (var name in names)
        {
            if (!equations.Any(e => e.Names.Contains(name, StringComparer.Ordinal)))
            {
                return Fail($"ẩn {name} không có trong phương trình nào");
            }
        }

        var found = new List<double[]>();
        foreach (var start in Starts(names.Length))
        {
            if (Newton(equations, names, start) is { } root && !found.Any(f => Same(f, root)))
            {
                found.Add(root);
                if (found.Count > 64)
                {
                    break;
                }
            }
        }

        var solutions = found
            .Select(root => Snap(equations, names, root))
            .Where(values => unknowns.All(u => Satisfies(values[u.Name], u.Condition)))
            .ToList();
        // Làm tròn có thể gộp hai nghiệm rất gần nhau thành một.
        solutions = solutions
            .Where((s, i) => !solutions.Take(i).Any(t => names.All(n => SameValue(s[n], t[n]))))
            .Order(Comparer<Dictionary<string, double>>.Create((a, b) => CompareBy(names, a, b)))
            .ToList();
        if (solutions.Count == 0)
        {
            return Fail(
                "hệ phương trình không có nghiệm thoả điều kiện của ẩn: kiểm tra lại từng phương trình có đúng câu chữ của đề không"
            );
        }

        if (solutions.Count > MaxSolutions)
        {
            return Fail("hệ có quá nhiều nghiệm: còn thiếu phương trình hoặc điều kiện của ẩn");
        }

        return new SolveResult([.. solutions]);

        static Common.Results.Result<SolveResult> Fail(string message) =>
            Common.Results.Error.Validation("homework.math", message);
    }

    /// <summary>Xếp nghiệm theo giá trị (ẩn đầu, rồi ẩn sau) để kết quả ổn định: 1/2 trước 3.</summary>
    private static int CompareBy(
        string[] names,
        Dictionary<string, double> a,
        Dictionary<string, double> b
    )
    {
        foreach (var name in names)
        {
            var order = a[name].CompareTo(b[name]);
            if (order != 0)
            {
                return order;
            }
        }

        return 0;
    }

    private static bool Satisfies(double value, Condition condition) =>
        condition switch
        {
            Condition.Positive => value > 1e-12,
            Condition.PositiveInteger => value >= 1 - 1e-9 && IsInteger(value),
            Condition.Digit => value is > -1e-9 and < 9 + 1e-9 && IsInteger(value),
            _ => true,
        };

    private static bool IsInteger(double value) => Math.Abs(value - Math.Round(value)) < 1e-9;

    private static IEnumerable<double[]> Starts(int n)
    {
        if (Math.Pow(Seeds.Length, n) <= 2200)
        {
            foreach (var combo in Combinations(n))
            {
                yield return combo;
            }

            yield break;
        }

        foreach (var s in Seeds)
        {
            yield return Enumerable.Repeat(s, n).ToArray();
        }

        // Xác định (seed cố định): cùng đầu vào luôn cùng kết quả.
        var random = new Random(20261205);
        for (var i = 0; i < 400; i++)
        {
            yield return Enumerable
                .Range(0, n)
                .Select(_ => Seeds[random.Next(Seeds.Length)])
                .ToArray();
        }
    }

    private static IEnumerable<double[]> Combinations(int n)
    {
        var index = new int[n];
        while (true)
        {
            yield return index.Select(i => Seeds[i]).ToArray();
            var k = n - 1;
            while (k >= 0 && ++index[k] == Seeds.Length)
            {
                index[k] = 0;
                k--;
            }

            if (k < 0)
            {
                yield break;
            }
        }
    }

    private static double[]? Newton(
        IReadOnlyList<Equation> equations,
        string[] names,
        double[] start
    )
    {
        var n = names.Length;
        var x = (double[])start.Clone();
        var values = new Dictionary<string, double>(StringComparer.Ordinal);
        var f = Residuals(equations, names, x, values);
        if (f is null)
        {
            return null;
        }

        for (var iteration = 0; iteration < MaxIterations; iteration++)
        {
            if (Converged(equations, names, x, values))
            {
                return x;
            }

            var jacobian = new double[n, n];
            for (var j = 0; j < n; j++)
            {
                var h = 1e-7 * Math.Max(1, Math.Abs(x[j]));
                var shifted = (double[])x.Clone();
                shifted[j] += h;
                var fh = Residuals(equations, names, shifted, values);
                if (fh is null)
                {
                    return null;
                }

                for (var i = 0; i < n; i++)
                {
                    jacobian[i, j] = (fh[i] - f[i]) / h;
                }
            }

            var step = SolveLinear(jacobian, [.. f.Select(v => -v)]);
            if (step is null)
            {
                return null;
            }

            // Tìm theo đường: giảm bước tới khi phần dư nhỏ đi (tránh nhảy qua lại với 1/x, x^2).
            var norm = Norm(f);
            var accepted = false;
            for (var scale = 1.0; scale > 1e-4; scale /= 2)
            {
                var candidate = x.Select((v, i) => v + (scale * step[i])).ToArray();
                var fc = Residuals(equations, names, candidate, values);
                if (fc is not null && Norm(fc) < norm)
                {
                    x = candidate;
                    f = fc;
                    accepted = true;
                    break;
                }
            }

            if (!accepted)
            {
                return Converged(equations, names, x, values) ? x : null;
            }
        }

        return Converged(equations, names, x, values) ? x : null;
    }

    private static bool Converged(
        IReadOnlyList<Equation> equations,
        string[] names,
        double[] x,
        Dictionary<string, double> values
    )
    {
        Fill(values, names, x);
        return equations.All(e => e.Holds(values, ResidualTolerance));
    }

    private static double[]? Residuals(
        IReadOnlyList<Equation> equations,
        string[] names,
        double[] x,
        Dictionary<string, double> values
    )
    {
        Fill(values, names, x);
        var result = new double[equations.Count];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = equations[i].Residual(values);
            if (!double.IsFinite(result[i]))
            {
                return null;
            }
        }

        return result;
    }

    private static void Fill(Dictionary<string, double> values, string[] names, double[] x)
    {
        for (var i = 0; i < names.Length; i++)
        {
            values[names[i]] = x[i];
        }
    }

    private static double Norm(double[] v) => v.Max(Math.Abs);

    private static bool Same(double[] a, double[] b) =>
        a.Zip(b).All(p => SameValue(p.First, p.Second));

    private static bool SameValue(double a, double b) =>
        Math.Abs(a - b) <= 1e-6 * Math.Max(1, Math.Max(Math.Abs(a), Math.Abs(b)));

    /// <summary>Gauss có chọn trụ; ma trận suy biến ⇒ null.</summary>
    private static double[]? SolveLinear(double[,] a, double[] b)
    {
        var n = b.Length;
        var m = (double[,])a.Clone();
        var r = (double[])b.Clone();
        for (var col = 0; col < n; col++)
        {
            var pivot = col;
            for (var row = col + 1; row < n; row++)
            {
                if (Math.Abs(m[row, col]) > Math.Abs(m[pivot, col]))
                {
                    pivot = row;
                }
            }

            if (Math.Abs(m[pivot, col]) < 1e-14)
            {
                return null;
            }

            if (pivot != col)
            {
                for (var k = 0; k < n; k++)
                {
                    (m[col, k], m[pivot, k]) = (m[pivot, k], m[col, k]);
                }

                (r[col], r[pivot]) = (r[pivot], r[col]);
            }

            for (var row = col + 1; row < n; row++)
            {
                var factor = m[row, col] / m[col, col];
                for (var k = col; k < n; k++)
                {
                    m[row, k] -= factor * m[col, k];
                }

                r[row] -= factor * r[col];
            }
        }

        var x = new double[n];
        for (var row = n - 1; row >= 0; row--)
        {
            var sum = r[row];
            for (var k = row + 1; k < n; k++)
            {
                sum -= m[row, k] * x[k];
            }

            x[row] = sum / m[row, row];
        }

        return x.All(double.IsFinite) ? x : null;
    }

    /// <summary>Làm tròn từng ẩn về phân số mẫu nhỏ (6, 1/2, 7/3) nếu bộ đã làm tròn vẫn thoả hệ; không thì giữ số thực.</summary>
    private static Dictionary<string, double> Snap(
        IReadOnlyList<Equation> equations,
        string[] names,
        double[] root
    )
    {
        var snapped = new Dictionary<string, double>(StringComparer.Ordinal);
        for (var i = 0; i < names.Length; i++)
        {
            snapped[names[i]] = NiceValue(root[i]);
        }

        if (equations.All(e => e.Holds(snapped)))
        {
            return snapped;
        }

        var raw = new Dictionary<string, double>(StringComparer.Ordinal);
        for (var i = 0; i < names.Length; i++)
        {
            raw[names[i]] = root[i];
        }

        return raw;
    }

    /// <summary>Phân số gần nhất có mẫu ≤ 100 nếu đủ sát (sai số tương đối 1e-7), không thì giữ nguyên.</summary>
    public static double NiceValue(double value)
    {
        if (TryFraction(value, out var p, out var q))
        {
            return (double)p / q;
        }

        return value;
    }

    private static bool TryFraction(double value, out long numerator, out long denominator)
    {
        numerator = 0;
        denominator = 1;
        if (!double.IsFinite(value) || Math.Abs(value) > 1e12)
        {
            return false;
        }

        for (long q = 1; q <= MaxDenominator; q++)
        {
            var p = Math.Round(value * q);
            if (Math.Abs(value - (p / q)) <= 1e-7 * Math.Max(1, Math.Abs(value)))
            {
                numerator = (long)p;
                denominator = q;
                return true;
            }
        }

        return false;
    }

    // ===== Hiển thị =====

    /// <summary>
    /// Số theo kiểu Việt Nam để đưa vào gợi ý: số nguyên (<c>180000</c>, không phân cách để model chép lại đúng), phân số
    /// <c>7/3</c>, số thập phân dấu phẩy làm tròn 4 chữ số (<c>1,4142</c>).
    /// </summary>
    public static string Format(double value)
    {
        if (TryFraction(value, out var p, out var q))
        {
            return q == 1
                ? p.ToString(CultureInfo.InvariantCulture)
                : $"{p.ToString(CultureInfo.InvariantCulture)}/{q.ToString(CultureInfo.InvariantCulture)}";
        }

        return Math.Round(value, 4)
            .ToString("0.####", CultureInfo.InvariantCulture)
            .Replace('.', ',');
    }

    /// <summary>
    /// Đáp án (do model viết) có nhắc tới <paramref name="value"/> không: số nguyên (kể cả "180 000", "180.000"), phân số
    /// (<c>7/3</c>, <c>\frac{7}{3}</c>) hoặc số thập phân (dấu phẩy/chấm, làm tròn 1–2 chữ số).
    /// </summary>
    public static bool Mentions(string? text, double value)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var joined = JoinThousands(text);
        var candidates = new List<string>();
        if (TryFraction(value, out var p, out var q))
        {
            var ps = p.ToString(CultureInfo.InvariantCulture);
            var qs = q.ToString(CultureInfo.InvariantCulture);
            if (q == 1)
            {
                candidates.Add(ps);
            }
            else
            {
                candidates.Add($"{ps}/{qs}");
                candidates.Add($"\\frac{{{ps}}}{{{qs}}}");
                candidates.Add($"\\dfrac{{{ps}}}{{{qs}}}");
                if (p < 0)
                {
                    var abs = (-p).ToString(CultureInfo.InvariantCulture);
                    candidates.Add($"-\\frac{{{abs}}}{{{qs}}}");
                    candidates.Add($"-{abs}/{qs}");
                }
            }
        }

        if (q != 1 || !TryFraction(value, out _, out _))
        {
            for (var digits = 1; digits <= 4; digits++)
            {
                var rounded = Math.Round(value, digits)
                    .ToString("0.####", CultureInfo.InvariantCulture);
                candidates.Add(rounded);
                candidates.Add(rounded.Replace('.', ','));
            }
        }

        var compact = joined.Replace(" ", string.Empty, StringComparison.Ordinal);
        return candidates
            .Distinct(StringComparer.Ordinal)
            .Any(c =>
                ContainsNumber(c.Contains('\\', StringComparison.Ordinal) ? compact : joined, c)
            );
    }

    private static bool ContainsNumber(string text, string number)
    {
        var at = 0;
        while ((at = text.IndexOf(number, at, StringComparison.Ordinal)) >= 0)
        {
            var before = at == 0 ? ' ' : text[at - 1];
            var end = at + number.Length;
            var after = end >= text.Length ? ' ' : text[end];
            var afterNext = end + 1 >= text.Length ? ' ' : text[end + 1];
            var digitBefore =
                char.IsAsciiDigit(before)
                || ((before is '.' or ',') && at >= 2 && char.IsAsciiDigit(text[at - 2]));
            var minusBefore = before == '-' && !number.StartsWith('-') && number != "0";
            var digitAfter =
                char.IsAsciiDigit(after) || ((after is '.' or ',') && char.IsAsciiDigit(afterNext));
            if (!digitBefore && !digitAfter && !minusBefore && before != '/' && after != '/')
            {
                return true;
            }

            at = end;
        }

        return false;
    }

    /// <summary>Bỏ dấu phân cách hàng nghìn (". ", khoảng trắng, khoảng trắng hẹp) giữa các nhóm 3 chữ số.</summary>
    internal static string JoinThousands(string text)
    {
        var sb = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (
                IsGroupSeparator(c)
                && i > 0
                && char.IsAsciiDigit(text[i - 1])
                && GroupOfThree(text, i + 1)
                && !(c == '.' && LeadingZero(text, i))
            )
            {
                continue;
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    private static bool IsGroupSeparator(char c) => c is '.' or ' ' or ' ' or ' ';

    /// <summary>"0.125" là số thập phân (phần nguyên 0), không phải "0 nghìn 125".</summary>
    private static bool LeadingZero(string text, int separator)
    {
        var start = separator;
        while (start > 0 && char.IsAsciiDigit(text[start - 1]))
        {
            start--;
        }

        return text[start..separator] == "0";
    }

    private static bool GroupOfThree(string text, int at) =>
        at + 3 <= text.Length
        && char.IsAsciiDigit(text[at])
        && char.IsAsciiDigit(text[at + 1])
        && char.IsAsciiDigit(text[at + 2])
        && (at + 3 == text.Length || !char.IsAsciiDigit(text[at + 3]));

    // ===== Đọc biểu thức =====

    internal enum TokenKind
    {
        Number,
        Name,
        Plus,
        Minus,
        Star,
        Slash,
        Caret,
        Percent,
        Open,
        Close,
        Equals,
    }

    internal sealed class Token(TokenKind kind, string text, double value = 0)
    {
        public TokenKind Kind { get; } = kind;
        public string Text { get; } = text;
        public double Value { get; } = value;

        /// <summary>Dấu trừ/cộng một ngôi (để in lại không chèn khoảng trắng: "-3").</summary>
        public bool Unary { get; set; }
    }

    private static bool Tokenize(string text, out List<Token> tokens, out string error)
    {
        tokens = [];
        error = string.Empty;
        var s = text.Replace('−', '-')
            .Replace('–', '-')
            .Replace('×', '*')
            .Replace('·', '*')
            .Replace('÷', '/')
            .Replace(':', '/')
            .Replace('[', '(')
            .Replace(']', ')')
            .Replace('{', '(')
            .Replace('}', ')')
            .Replace("²", "^2", StringComparison.Ordinal)
            .Replace("³", "^3", StringComparison.Ordinal);
        var i = 0;
        while (i < s.Length)
        {
            var c = s[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            if (
                char.IsAsciiDigit(c)
                || (c is '.' or ',' && i + 1 < s.Length && char.IsAsciiDigit(s[i + 1]))
            )
            {
                var start = i;
                while (i < s.Length && (char.IsAsciiDigit(s[i]) || s[i] is '.' or ','))
                {
                    i++;
                }

                var raw = s[start..i].TrimEnd('.', ',');
                i = start + raw.Length;
                if (!TryNumber(raw, out var number, out error))
                {
                    return false;
                }

                tokens.Add(new Token(TokenKind.Number, raw.Replace(',', '.'), number));
                continue;
            }

            if (char.IsAsciiLetter(c) || c == '_')
            {
                var start = i;
                while (i < s.Length && (char.IsAsciiLetterOrDigit(s[i]) || s[i] == '_'))
                {
                    i++;
                }

                tokens.Add(new Token(TokenKind.Name, s[start..i]));
                continue;
            }

            var kind = c switch
            {
                '+' => TokenKind.Plus,
                '-' => TokenKind.Minus,
                '*' => TokenKind.Star,
                '/' => TokenKind.Slash,
                '^' => TokenKind.Caret,
                '%' => TokenKind.Percent,
                '(' => TokenKind.Open,
                ')' => TokenKind.Close,
                _ => (TokenKind?)null,
            };
            if (kind is null)
            {
                error =
                    $"ký tự không hỗ trợ '{c}' (chỉ dùng số, chữ cái Latinh, + - * / ^ % và ngoặc)";
                return false;
            }

            tokens.Add(new Token(kind.Value, c.ToString()));
            i++;
        }

        if (tokens.Count == 0)
        {
            error = "biểu thức rỗng";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Số dạng máy tính: một dấu thập phân (chấm hoặc phẩy). "250.000" / "1,500" (nhóm đúng 3 chữ số sau dấu, phần nguyên khác 0)
    /// là mơ hồ giữa phân cách hàng nghìn và thập phân ⇒ từ chối để model viết lại, thay vì đoán sai.
    /// </summary>
    private static bool TryNumber(string raw, out double value, out string error)
    {
        value = 0;
        error = string.Empty;
        var separators = raw.Count(ch => ch is '.' or ',');
        if (separators > 1)
        {
            error = $"số '{raw}' có nhiều dấu chấm/phẩy: không viết dấu phân cách hàng nghìn";
            return false;
        }

        if (separators == 1)
        {
            var at = raw.IndexOfAny(['.', ',']);
            var integer = raw[..at];
            var fraction = raw[(at + 1)..];
            if (fraction.Length == 3 && integer.Length > 0 && integer.TrimStart('0').Length > 0)
            {
                error =
                    $"số '{raw}' mơ hồ (hàng nghìn hay thập phân?): viết số nguyên không dấu phân cách, ví dụ 250000";
                return false;
            }
        }

        if (
            !double.TryParse(
                raw.Replace(',', '.'),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out value
            )
        )
        {
            error = $"không đọc được số '{raw}'";
            return false;
        }

        return true;
    }

    internal static bool ImplicitMultiplication(Token left, Token right) =>
        left.Kind is TokenKind.Number or TokenKind.Name or TokenKind.Close or TokenKind.Percent
        && right.Kind is TokenKind.Number or TokenKind.Name or TokenKind.Open
        && !(left.Kind == TokenKind.Number && right.Kind == TokenKind.Number)
        && !(left.Kind == TokenKind.Name && right.Kind == TokenKind.Open && IsFunction(left.Text));

    private static bool IsFunction(string name) => name is "sqrt" or "can";

    internal abstract class Node
    {
        public abstract double Eval(IReadOnlyDictionary<string, double> values);
    }

    private sealed class NumberNode(double value) : Node
    {
        public override double Eval(IReadOnlyDictionary<string, double> values) => value;
    }

    private sealed class NameNode(string name) : Node
    {
        public override double Eval(IReadOnlyDictionary<string, double> values) =>
            name switch
            {
                _ when values.TryGetValue(name, out var v) => v,
                "pi" => Math.PI,
                _ => double.NaN,
            };
    }

    private sealed class UnaryNode(Node operand) : Node
    {
        public override double Eval(IReadOnlyDictionary<string, double> values) =>
            -operand.Eval(values);
    }

    private sealed class SqrtNode(Node operand) : Node
    {
        public override double Eval(IReadOnlyDictionary<string, double> values)
        {
            var v = operand.Eval(values);
            return v < 0 ? double.NaN : Math.Sqrt(v);
        }
    }

    private sealed class BinaryNode(TokenKind op, Node left, Node right) : Node
    {
        public override double Eval(IReadOnlyDictionary<string, double> values)
        {
            var a = left.Eval(values);
            var b = right.Eval(values);
            return op switch
            {
                TokenKind.Plus => a + b,
                TokenKind.Minus => a - b,
                TokenKind.Star => a * b,
                TokenKind.Slash => Math.Abs(b) < 1e-300 ? double.NaN : a / b,
                TokenKind.Caret => Power(a, b),
                _ => double.NaN,
            };
        }

        private static double Power(double a, double b)
        {
            // Số mũ chỉ hợp lệ trong khoảng nhỏ (bài lớp 6–9): chặn 2^99999 làm tràn số / chậm.
            if (Math.Abs(b) > 12)
            {
                return double.NaN;
            }

            var result = Math.Pow(a, b);
            return double.IsFinite(result) ? result : double.NaN;
        }
    }

    private sealed class Parser(List<Token> tokens)
    {
        private const int MaxDepth = 40;
        private int _at;
        private int _depth;
        private string _error = string.Empty;

        public bool TryParse(out Node? root, out string error)
        {
            root = ParseSum();
            if (root is not null && _at < tokens.Count)
            {
                _error = $"thừa '{tokens[_at].Text}'";
                root = null;
            }

            error = _error;
            return root is not null;
        }

        private Token? Peek => _at < tokens.Count ? tokens[_at] : null;

        private Node? ParseSum()
        {
            var left = ParseProduct();
            while (left is not null && Peek is { Kind: TokenKind.Plus or TokenKind.Minus } op)
            {
                _at++;
                var right = ParseProduct();
                left = right is null ? null : new BinaryNode(op.Kind, left, right);
            }

            return left;
        }

        private Node? ParseProduct()
        {
            var left = ParseUnary();
            while (left is not null)
            {
                if (Peek is { Kind: TokenKind.Star or TokenKind.Slash } op)
                {
                    _at++;
                    var right = ParseUnary();
                    left = right is null ? null : new BinaryNode(op.Kind, left, right);
                }
                else if (
                    _at > 0
                    && Peek is { } next
                    && ImplicitMultiplication(tokens[_at - 1], next)
                )
                {
                    var right = ParsePower();
                    left = right is null ? null : new BinaryNode(TokenKind.Star, left, right);
                }
                else
                {
                    break;
                }
            }

            return left;
        }

        private Node? ParseUnary()
        {
            if (Peek is { Kind: TokenKind.Minus or TokenKind.Plus } sign)
            {
                sign.Unary = true;
                _at++;
                if (++_depth > MaxDepth)
                {
                    _error = "biểu thức lồng quá sâu";
                    return null;
                }

                var operand = ParseUnary();
                _depth--;
                return operand is null ? null
                    : sign.Kind == TokenKind.Minus ? new UnaryNode(operand)
                    : operand;
            }

            return ParsePower();
        }

        private Node? ParsePower()
        {
            var baseNode = ParsePostfix();
            if (baseNode is not null && Peek is { Kind: TokenKind.Caret })
            {
                _at++;
                if (++_depth > MaxDepth)
                {
                    _error = "biểu thức lồng quá sâu";
                    return null;
                }

                var exponent = ParseUnary();
                _depth--;
                return exponent is null
                    ? null
                    : new BinaryNode(TokenKind.Caret, baseNode, exponent);
            }

            return baseNode;
        }

        private Node? ParsePostfix()
        {
            var node = ParsePrimary();
            while (node is not null && Peek is { Kind: TokenKind.Percent })
            {
                _at++;
                node = new BinaryNode(TokenKind.Slash, node, new NumberNode(100));
            }

            return node;
        }

        private Node? ParsePrimary()
        {
            if (Peek is not { } token)
            {
                _error = "thiếu số hoặc ẩn ở cuối biểu thức";
                return null;
            }

            switch (token.Kind)
            {
                case TokenKind.Number:
                    _at++;
                    return new NumberNode(token.Value);
                case TokenKind.Name
                    when IsFunction(token.Text)
                        && _at + 1 < tokens.Count
                        && tokens[_at + 1].Kind == TokenKind.Open:
                    _at++;
                    var inner = ParseGroup();
                    return inner is null ? null : new SqrtNode(inner);
                case TokenKind.Name:
                    _at++;
                    return new NameNode(token.Text);
                case TokenKind.Open:
                    return ParseGroup();
                default:
                    _error = $"không mong đợi '{token.Text}'";
                    return null;
            }
        }

        private Node? ParseGroup()
        {
            _at++; // '('
            if (++_depth > MaxDepth)
            {
                _error = "biểu thức lồng quá sâu";
                return null;
            }

            var inner = ParseSum();
            _depth--;
            if (inner is null)
            {
                return null;
            }

            if (Peek is not { Kind: TokenKind.Close })
            {
                _error = "thiếu dấu ')'";
                return null;
            }

            _at++;
            return inner;
        }
    }
}
