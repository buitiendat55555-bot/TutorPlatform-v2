using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace TutorPlatform.Application.Common.Querying;

/// <summary>
/// So khớp chuỗi không phân biệt hoa thường kiểu <c>ILIKE</c> của PostgreSQL mà không để Application phụ thuộc EF Core:
/// <see cref="ILike"/> là hàm đánh dấu dùng trong biểu thức LINQ, Infrastructure viết lại thành
/// <c>value ILIKE pattern ESCAPE '\'</c> trước khi dịch sang SQL. Ngoài EF (unit test với danh sách trong bộ nhớ) hàm
/// chạy bằng giả lập tương đương.
/// </summary>
public static class TextSearch
{
    /// <summary>Ký tự thoát dùng trong mẫu (<c>ESCAPE '\'</c>).</summary>
    public const string EscapeCharacter = "\\";

    private const char Escape = '\\';

    /// <summary><see cref="MethodInfo"/> của <see cref="ILike"/> — Infrastructure dùng để nhận diện lời gọi.</summary>
    public static MethodInfo ILikeMethod { get; } =
        typeof(TextSearch).GetMethod(nameof(ILike), [typeof(string), typeof(string)])!;

    /// <summary>
    /// Mẫu "chứa <paramref name="term"/>" cho <see cref="ILike"/>: thoát <c>\</c>, <c>%</c>, <c>_</c> để từ khoá người
    /// dùng nhập được so khớp nguyên văn (không thành ký tự đại diện).
    /// </summary>
    public static string ContainsPattern(string term)
    {
        ArgumentNullException.ThrowIfNull(term);
        var builder = new StringBuilder(term.Length + 2).Append('%');
        foreach (var c in term)
        {
            if (c is Escape or '%' or '_')
            {
                builder.Append(Escape);
            }

            builder.Append(c);
        }

        return builder.Append('%').ToString();
    }

    /// <summary>
    /// <c>value ILIKE pattern ESCAPE '\'</c>. Trong truy vấn EF được dịch sang SQL; gọi trực tiếp thì giả lập trong bộ
    /// nhớ (<c>null</c> không khớp).
    /// </summary>
    public static bool ILike(string? value, string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        if (value is null)
        {
            return false;
        }

        var regex = new StringBuilder("^");
        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            if (c == Escape && i + 1 < pattern.Length)
            {
                regex.Append(Regex.Escape(pattern[++i].ToString()));
            }
            else if (c == '%')
            {
                regex.Append(".*");
            }
            else if (c == '_')
            {
                regex.Append('.');
            }
            else
            {
                regex.Append(Regex.Escape(c.ToString()));
            }
        }

        return Regex.IsMatch(
            value,
            regex.Append('$').ToString(),
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1)
        );
    }
}
