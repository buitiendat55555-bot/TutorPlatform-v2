using System.Text;

namespace TutorPlatform.Application.Ai.Structured;

/// <summary>
/// Sửa JSON model sinh khi công thức LaTeX trong chuỗi quên nhân đôi dấu gạch chéo ngược (Đợt 4, đo thật với qwen2.5 7B):
/// <c>"$\frac{7}{2}$"</c> bị JSON hiểu <c>\f</c> là ký tự form-feed, <c>"$\Delta$"</c> là escape sai làm parse lỗi (tốn lượt thử
/// lại). Chỉ sửa bên trong chuỗi JSON:
/// <list type="bullet">
/// <item>escape không hợp lệ (<c>\D</c>, <c>\s</c>, <c>\c</c>, <c>\u</c> không theo sau bởi 4 chữ số hex...) ⇒ nhân đôi;</item>
/// <item><c>\f</c>, <c>\b</c>, <c>\t</c>, <c>\r</c> ngay trước chữ cái (<c>\frac</c>, <c>\beta</c>, <c>\theta</c>, <c>\right</c>) ⇒ nhân đôi;</item>
/// <item><c>\n</c> chỉ khi theo sau là lệnh LaTeX đã biết (<c>\neq</c>, <c>\nabla</c>...), để giữ xuống dòng thật.</item>
/// </list>
/// </summary>
public static class JsonLatexRepair
{
    private static readonly string[] NewlineCommands =
    [
        "neq",
        "ne",
        "nabla",
        "nu",
        "not",
        "notin",
        "ni",
        "nmid",
        "ngeq",
        "nleq",
        "nexists",
        "neg",
        "newline",
    ];

    public static string Repair(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (!json.Contains('\\', StringComparison.Ordinal))
        {
            return json;
        }

        var output = new StringBuilder(json.Length + 16);
        var inString = false;
        for (var i = 0; i < json.Length; i++)
        {
            var c = json[i];
            if (!inString)
            {
                inString = c == '"';
                output.Append(c);
                continue;
            }

            if (c == '"')
            {
                inString = false;
                output.Append(c);
                continue;
            }

            if (c != '\\' || i + 1 >= json.Length)
            {
                output.Append(c);
                continue;
            }

            var next = json[i + 1];
            if (ShouldDouble(json, i + 1, next))
            {
                output.Append(@"\\");
                continue; // ký tự sau được chép ở vòng kế tiếp như chữ thường
            }

            output.Append(c).Append(next);
            i++;
        }

        return output.ToString();
    }

    private static bool ShouldDouble(string json, int at, char next) =>
        next switch
        {
            '"' or '\\' or '/' => false,
            'u' => !IsUnicodeEscape(json, at),
            'f' or 'b' or 't' or 'r' => FollowedByLetter(json, at),
            'n' => StartsLatexCommand(json, at),
            _ => true,
        };

    private static bool FollowedByLetter(string json, int at) =>
        at + 1 < json.Length && char.IsAsciiLetter(json[at + 1]);

    private static bool IsUnicodeEscape(string json, int at)
    {
        if (at + 4 >= json.Length)
        {
            return false;
        }

        for (var k = 1; k <= 4; k++)
        {
            if (!char.IsAsciiHexDigit(json[at + k]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool StartsLatexCommand(string json, int at)
    {
        var end = at;
        while (end < json.Length && char.IsAsciiLetter(json[end]))
        {
            end++;
        }

        var word = json[at..end];
        return NewlineCommands.Contains(word, StringComparer.Ordinal);
    }
}
