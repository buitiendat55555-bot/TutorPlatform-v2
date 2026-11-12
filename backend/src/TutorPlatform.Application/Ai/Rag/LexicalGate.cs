using System.Globalization;
using System.Text;

namespace TutorPlatform.Application.Ai.Rag;

/// <summary>
/// Lớp xác nhận từ khoá cho kết quả vector (chế độ lai, <c>AI:Rag:Hybrid</c>). Embedding nomic-embed-text trên tiếng Việt
/// không tách được "gần chủ đề" với "xa chủ đề" chỉ bằng ngưỡng khoảng cách (đo ở ADR 0013: câu hỏi ngoài tài liệu vẫn cách
/// 0.23 đến 0.37, trùng với câu trong tài liệu 0.15 đến 0.40). Vì vậy một đoạn chỉ được dùng khi nó còn chứa ít nhất một nửa số cặp
/// âm tiết có nghĩa (không dấu, không phân biệt hoa thường) lấy từ câu hỏi, ví dụ "dao ham", "luat newton".
/// </summary>
public static class LexicalGate
{
    private static readonly HashSet<string> StopSyllables = new(StringComparer.Ordinal)
    {
        "la",
        "gi",
        "cua",
        "the",
        "nao",
        "nhu",
        "nay",
        "kia",
        "do",
        "khi",
        "va",
        "co",
        "khong",
        "mot",
        "cac",
        "nhung",
        "de",
        "trong",
        "duoc",
        "hay",
        "bao",
        "nhieu",
        "o",
        "tai",
        "nhat",
        "cho",
        "voi",
        "ve",
        "tu",
        "den",
        "thi",
        "ma",
        "bang",
        "nhung",
        "sao",
        "ai",
        "dau",
        "phai",
        "can",
        "se",
        "da",
        "dang",
        "rat",
        "cung",
        "moi",
        "hoac",
        "neu",
        "thuc",
        "vao",
        "ra",
        "len",
        "xuong",
        "giua",
        "so",
        "sau",
        "truoc",
        "phat",
        "bieu",
        "noi",
        "hoi",
        "cach",
        "tinh",
        "dung",
        "chi",
        "khac",
    };

    /// <summary>Cụm hỏi chung chung trong mọi môn học, không phân biệt chủ đề nên không dùng để xác nhận.</summary>
    private static readonly HashSet<string> GenericPairs = new(StringComparer.Ordinal)
    {
        "tac gia",
        "cong thuc",
        "dinh nghia",
        "y nghia",
        "vi du",
        "bai tap",
        "giai thich",
        "tai lieu",
    };

    /// <summary>Đoạn có chứa ít nhất một nửa số cặp âm tiết có nghĩa của câu hỏi (một cụm chung như "phương trình" không đủ).</summary>
    public static bool Overlaps(string question, string content)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(content);
        var pairs = Pairs(question);
        if (pairs.Count == 0)
        {
            return true; // câu hỏi quá ngắn/chung chung: không đủ cơ sở để loại
        }

        var haystack = " " + string.Join(' ', Syllables(content)) + " ";
        var matched = pairs
            .Distinct()
            .Count(p => haystack.Contains(" " + p + " ", StringComparison.Ordinal));
        return matched >= (pairs.Count + 1) / 2;
    }

    internal static List<string> Pairs(string text)
    {
        var syllables = Syllables(text);
        var pairs = new List<string>();
        for (var i = 0; i + 1 < syllables.Count; i++)
        {
            if (
                !StopSyllables.Contains(syllables[i])
                && !StopSyllables.Contains(syllables[i + 1])
                && !GenericPairs.Contains(syllables[i] + " " + syllables[i + 1])
            )
            {
                pairs.Add(syllables[i] + " " + syllables[i + 1]);
            }
        }

        return pairs;
    }

    private static List<string> Syllables(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            sb.Append(
                ch == 'đ' || ch == 'Đ' ? 'd'
                : char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch)
                : ' '
            );
        }

        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
    }
}
