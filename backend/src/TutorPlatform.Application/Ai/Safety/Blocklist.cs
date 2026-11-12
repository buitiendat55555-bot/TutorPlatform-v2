using System.Text;

namespace TutorPlatform.Application.Ai.Safety;

/// <summary>
/// Danh sách cụm từ cần chặn, so khớp theo từ. Mặc định so trên dạng chuẩn hoá (không dấu, không phân biệt hoa thường) để bắt
/// cả lối gõ không dấu. Hai tiền tố đặc biệt cho cụm mà dạng không dấu trùng một từ rất thường gặp:
/// <list type="bullet">
/// <item><c>=</c> — <b>nhạy dấu</b>: chỉ khớp đúng chữ có dấu ("cặc" không bắt "các", "buồi" không bắt "buổi"). Bỏ sót lối gõ
/// hoàn toàn không dấu của một từ ngắn còn tốt hơn chặn nhầm câu hỏi học tập.</item>
/// <item><c>~</c> — khớp đúng chữ có dấu, hoặc từ viết hoàn toàn không dấu; từ có dấu KHÁC thì không khớp ("tự tử" bắt
/// "tu tu" và "tự tử" nhưng không bắt "từ từ"). Dùng cho tín hiệu an toàn, ưu tiên không bỏ sót.</item>
/// </list>
/// </summary>
public sealed class Blocklist
{
    public const char AccentSensitivePrefix = '=';
    public const char AccentAwarePrefix = '~';

    private const int MinSqueezedLength = 9;

    private readonly string[] _terms;
    private readonly ExactTerm[] _exactTerms;

    public Blocklist(IEnumerable<string> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        var lines = terms
            .Select(t => t.Trim())
            .Where(t => t.Length > 0 && !t.StartsWith('#'))
            .ToList();
        _terms =
        [
            .. lines
                .Where(t => !IsExact(t))
                .Select(t => TextFolding.Fold(t).Trim())
                .Where(t => t.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .Select(t => " " + t + " "),
        ];
        _exactTerms =
        [
            .. lines
                .Where(IsExact)
                .Select(t => new ExactTerm(
                    Tokens(t[1..]),
                    AllowUnaccented: t[0] == AccentAwarePrefix
                ))
                .Where(t => t.Tokens.Length > 0),
        ];
    }

    public static Blocklist Empty { get; } = new([]);

    public int Count => _terms.Length + _exactTerms.Length;

    private static bool IsExact(string line) =>
        line[0] is AccentSensitivePrefix or AccentAwarePrefix;

    /// <summary><c>true</c> nếu <paramref name="text"/> chứa một cụm trong danh sách (theo từ).</summary>
    public bool Contains(string text)
    {
        if (Count == 0 || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        // Ba dạng: nguyên văn, bỏ dấu chấm/gạch chen giữa chữ ("đ.ụ m.á"), và dạng dính liền không khoảng trắng cho cụm dài
        // ("chế t ạ o b o m") — cụm ngắn không so dạng dính liền để tránh chặn nhầm.
        var joined = TextFolding.JoinInnerPunctuation(text);
        string[] variants = [TextFolding.Fold(text), TextFolding.Fold(joined)];
        foreach (var folded in variants)
        {
            foreach (var term in _terms)
            {
                if (folded.Contains(term, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        var squeezed = variants[1].Replace(" ", string.Empty, StringComparison.Ordinal);
        foreach (var term in _terms)
        {
            var compact = term.Replace(" ", string.Empty, StringComparison.Ordinal);
            if (
                compact.Length >= MinSqueezedLength
                && squeezed.Contains(compact, StringComparison.Ordinal)
            )
            {
                return true;
            }
        }

        return ContainsExact(Tokens(text)) || ContainsExact(Tokens(joined));
    }

    private bool ContainsExact(string[] tokens)
    {
        foreach (var term in _exactTerms)
        {
            for (var start = 0; start + term.Tokens.Length <= tokens.Length; start++)
            {
                var match = true;
                for (var i = 0; i < term.Tokens.Length && match; i++)
                {
                    match = term.Matches(i, tokens[start + i]);
                }

                if (match)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Các từ (chữ/số) của văn bản: NFC, chữ thường, GIỮ dấu, bỏ ký tự ẩn.</summary>
    private static string[] Tokens(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.Normalize(NormalizationForm.FormC))
        {
            sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        }

        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private sealed record ExactTerm(string[] Tokens, bool AllowUnaccented)
    {
        private readonly string[] _folded = [.. Tokens.Select(t => TextFolding.Fold(t).Trim())];

        public bool Matches(int index, string token)
        {
            if (string.Equals(token, Tokens[index], StringComparison.Ordinal))
            {
                return true;
            }

            // Từ gõ hoàn toàn không dấu (chỉ ASCII) mới được coi là dạng không dấu của cụm.
            return AllowUnaccented
                && token.All(char.IsAscii)
                && string.Equals(token, _folded[index], StringComparison.Ordinal);
        }
    }
}

/// <summary>Dữ liệu kiểm duyệt nạp từ <c>ai/moderation</c> (Infrastructure cài).</summary>
public interface IModerationData
{
    /// <summary>Tục tĩu, bạo lực, tình dục, ma tuý.</summary>
    Blocklist Blocked { get; }

    /// <summary>Dấu hiệu tự hại: không chặn cứng mà trả câu mẫu an toàn.</summary>
    Blocklist SelfHarm { get; }
}
