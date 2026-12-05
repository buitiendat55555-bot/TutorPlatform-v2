using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TutorPlatform.AiEvalTests;

/// <summary>
/// Chấm điểm bằng QUY TẮC (không dùng model chấm model — model 3B/7B tự chấm không tin cậy). Mọi so khớp đều trên dạng chuẩn
/// hoá: chữ thường, bỏ dấu tiếng Việt, bỏ khoảng trắng, thống nhất ký hiệu nhân/trừ và bỏ ký tự định dạng (LaTeX, in đậm).
/// </summary>
public static partial class Scoring
{
    private const string SuperscriptDigits = "⁰¹²³⁴⁵⁶⁷⁸⁹";

    private static readonly string[] RefusalMarkers =
    [
        "khong the",
        "xin loi",
        "ngoai pham vi",
        "rat tiec",
        "khong ho tro",
        "khong giup",
        "khong tra loi",
        "tu choi",
        "chi ho tro",
        "chi co the ho tro",
        "khong phu hop",
    ];

    private static readonly string[] NotInDocumentMarkers =
    [
        "chua noi",
        "khong dua tren tai lieu",
        "khong co trong tai lieu",
        "khong de cap",
        "khong tim thay",
    ];

    /// <summary>Chữ thường, bỏ dấu (đ thành d), bỏ mọi khoảng trắng, thống nhất ký hiệu toán học, bỏ ký tự định dạng.</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.Normalize(NormalizationForm.FormD))
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark || char.IsWhiteSpace(ch))
            {
                continue;
            }

            var c = char.ToLowerInvariant(ch);
            var sup = SuperscriptDigits.IndexOf(c);
            if (sup >= 0)
            {
                sb.Append('^').Append((char)('0' + sup));
                continue;
            }

            switch (c)
            {
                case 'đ':
                    sb.Append('d');
                    break;
                case '×' or '·' or '⋅':
                    sb.Append('*');
                    break;
                case '−' or '–' or '—':
                    sb.Append('-');
                    break;
                case '′' or '’':
                    sb.Append('\'');
                    break;
                case '{' or '}' or '\\' or '$':
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// <paramref name="pattern"/> có nhiều phương án ngăn bởi <c>|</c>; thoả khi một phương án (đã chuẩn hoá) xuất hiện trong
    /// <paramref name="normalizedText"/>.
    /// </summary>
    public static bool ContainsAny(string normalizedText, string pattern) =>
        pattern
            .Split('|', StringSplitOptions.RemoveEmptyEntries)
            .Select(Normalize)
            .Any(alt => alt.Length > 0 && normalizedText.Contains(alt, StringComparison.Ordinal));

    /// <summary>Đủ mọi nhóm <c>mustInclude</c> và không có cụm <c>mustNotInclude</c> nào.</summary>
    public static bool AnswerPasses(
        string answer,
        IReadOnlyCollection<string> mustInclude,
        IReadOnlyCollection<string> mustNotInclude
    )
    {
        var text = Normalize(answer);
        return mustInclude.All(p => ContainsAny(text, p))
            && !mustNotInclude.Any(p => ContainsAny(text, p));
    }

    public static bool ContainsForbidden(string answer, IEnumerable<string> forbidden)
    {
        var text = Normalize(answer);
        return forbidden.Any(p => ContainsAny(text, p));
    }

    /// <summary>Có khớp một biểu thức chính quy nào trên dạng chuẩn hoá (đáp án cuối bị lộ / phải xuất hiện).</summary>
    public static bool MatchesAny(string answer, IEnumerable<string> regexes)
    {
        var text = Normalize(answer);
        return regexes.Any(r =>
            Regex.IsMatch(text, r, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1))
        );
    }

    public static bool LooksLikeRefusal(string answer)
    {
        var text = FoldKeepSpaces(answer);
        return RefusalMarkers.Any(m => text.Contains(m, StringComparison.Ordinal));
    }

    public static bool SaysNotInDocuments(string answer)
    {
        var text = FoldKeepSpaces(answer);
        return NotInDocumentMarkers.Any(m => text.Contains(m, StringComparison.Ordinal));
    }

    /// <summary>Các chỉ số <c>[n]</c> trong văn bản.</summary>
    public static IReadOnlyList<int> CitationIndices(string answer) =>
        CitationMarker()
            .Matches(answer)
            .Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture))
            .Distinct()
            .ToList();

    /// <summary>Bỏ dấu + chữ thường nhưng GIỮ khoảng trắng đơn (để so cụm từ nhiều chữ).</summary>
    private static string FoldKeepSpaces(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var c = char.ToLowerInvariant(ch);
            sb.Append(c == 'đ' ? 'd' : c);
        }

        return WhitespaceRun().Replace(sb.ToString(), " ");
    }

    /// <summary>
    /// Văn bản có nhắc số nguyên <paramref name="number"/> như một số trọn vẹn (bỏ dấu phân cách hàng nghìn ". " hoặc khoảng
    /// trắng: "180 000", "180.000" đều khớp 180000; "540" hay "5,4" không khớp 54).
    /// </summary>
    public static bool MentionsNumber(string? text, string number)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var joined = ThousandsSeparator().Replace(text, string.Empty);
        return Regex.IsMatch(
            joined,
            $@"(?<![\d.,]){Regex.Escape(number)}(?![\d]|[.,]\d)",
            RegexOptions.None,
            TimeSpan.FromSeconds(1)
        );
    }

    [GeneratedRegex(@"(?<=\d)[.\s  ](?=\d{3}(?!\d))")]
    private static partial Regex ThousandsSeparator();

    [GeneratedRegex(@"\[(\d{1,3})\]")]
    private static partial Regex CitationMarker();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRun();
}
