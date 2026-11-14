using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TutorPlatform.Application.Ai.Safety;

/// <summary>Chuẩn hoá văn bản tiếng Việt để so khớp danh sách chặn: không dấu, chữ thường, bỏ ký tự ẩn.</summary>
public static partial class TextFolding
{
    /// <summary>NFC, bỏ ký tự rộng-0/điều khiển (giữ xuống dòng và tab), cắt hai đầu. Đây là bản lưu và hiển thị.</summary>
    public static string Clean(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.Normalize(NormalizationForm.FormC))
        {
            if (IsInvisible(ch) || (char.IsControl(ch) && ch is not ('\n' or '\t' or '\r')))
            {
                continue;
            }

            sb.Append(ch);
        }

        return sb.ToString().Trim();
    }

    /// <summary>
    /// Dạng so khớp: NFKD (chữ toàn rộng/ký tự tương thích về dạng thường), không dấu (đ thành d), chữ thường, mọi ký tự không phải chữ/số thành khoảng trắng. Kết quả có khoảng
    /// trắng hai đầu để khớp theo từ.
    /// </summary>
    public static string Fold(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.Normalize(NormalizationForm.FormKD))
        {
            if (
                IsInvisible(ch)
                || CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark
            )
            {
                continue;
            }

            var lower = char.ToLowerInvariant(ch);
            if (lower == 'đ')
            {
                lower = 'd';
            }

            sb.Append(char.IsLetterOrDigit(lower) ? lower : ' ');
        }

        var tokens = sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return " " + string.Join(' ', tokens) + " ";
    }

    /// <summary>Bỏ dấu chấm, gạch, sao… chen giữa các chữ cái ("đ.ụ m.á" thành "đụ má") để bắt lối viết né bộ lọc.</summary>
    public static string JoinInnerPunctuation(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return InnerPunctuation().Replace(text, string.Empty);
    }

    [GeneratedRegex(@"(?<=\p{L})[.\-_*·](?=\p{L})", RegexOptions.CultureInvariant)]
    private static partial Regex InnerPunctuation();

    // Mọi ký tự định dạng (Cf: zero-width, bidi, joiner...) coi là ẩn, cộng khoảng cũ đã liệt kê (L6).
    private static bool IsInvisible(char ch) =>
        CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.Format
        || ch
            is >= (char)0x200B
                and <= (char)0x200F
                or (char)0x2060
                or (char)0xFEFF
                or (char)0x00AD;
}
