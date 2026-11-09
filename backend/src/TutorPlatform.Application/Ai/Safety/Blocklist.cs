namespace TutorPlatform.Application.Ai.Safety;

/// <summary>Danh sách cụm từ cần chặn, so khớp theo từ trên dạng đã chuẩn hoá (không dấu, không phân biệt hoa thường).</summary>
public sealed class Blocklist
{
    private readonly string[] _terms;

    public Blocklist(IEnumerable<string> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        _terms =
        [
            .. terms
                .Select(t => t.Trim())
                .Where(t => t.Length > 0 && !t.StartsWith('#'))
                .Select(t => TextFolding.Fold(t).Trim())
                .Where(t => t.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .Select(t => " " + t + " "),
        ];
    }

    public static Blocklist Empty { get; } = new([]);

    public int Count => _terms.Length;

    /// <summary><c>true</c> nếu <paramref name="text"/> chứa một cụm trong danh sách (theo từ).</summary>
    public bool Contains(string text)
    {
        if (_terms.Length == 0 || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        // Ba dạng: nguyên văn, bỏ dấu chấm/gạch chen giữa chữ ("đ.ụ m.á"), và dạng dính liền không khoảng trắng cho cụm dài
        // ("chế t ạ o b o m") — cụm ngắn không so dạng dính liền để tránh chặn nhầm.
        string[] variants =
        [
            TextFolding.Fold(text),
            TextFolding.Fold(TextFolding.JoinInnerPunctuation(text)),
        ];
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

        return false;
    }

    private const int MinSqueezedLength = 9;
}

/// <summary>Dữ liệu kiểm duyệt nạp từ <c>ai/moderation</c> (Infrastructure cài).</summary>
public interface IModerationData
{
    /// <summary>Tục tĩu, bạo lực, tình dục, ma tuý.</summary>
    Blocklist Blocked { get; }

    /// <summary>Dấu hiệu tự hại: không chặn cứng mà trả câu mẫu an toàn.</summary>
    Blocklist SelfHarm { get; }
}
