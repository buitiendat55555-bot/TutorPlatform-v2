using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TutorPlatform.Application.Ai.Chat;
using TutorPlatform.Application.Ai.Safety;

namespace TutorPlatform.Application.Ai.Rag;

/// <summary>
/// nomic-embed-text bắt buộc tiền tố nhiệm vụ: tài liệu <c>search_document: </c>, câu hỏi <c>search_query: </c>. Thiếu tiền tố
/// làm tụt recall rõ rệt (ADR 0013).
/// </summary>
public static class EmbeddingPrefixes
{
    public const string Document = "search_document: ";
    public const string Query = "search_query: ";

    public static string ForDocument(string title, string content) =>
        string.IsNullOrWhiteSpace(title)
            ? Document + content
            : Document + title.Trim() + " — " + content;

    public static string ForQuery(string question) => Query + question;
}

/// <summary>
/// Dựng khối ngữ cảnh cho model: mỗi đoạn trong thẻ <c>&lt;tai_lieu so="n" nguon="…" trang="…"&gt;</c>. Nội dung tài liệu là DỮ
/// LIỆU: ký tự mở thẻ trong nội dung bị escape để tài liệu không thể "đóng thẻ" giả rồi chèn chỉ dẫn (chống prompt injection).
/// </summary>
public static partial class RagContextBuilder
{
    public const string Tag = "tai_lieu";

    public static string Build(IReadOnlyList<RetrievedChunk> chunks)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        var sb = new StringBuilder();
        for (var i = 0; i < chunks.Count; i++)
        {
            var c = chunks[i];
            sb.Append('<')
                .Append(Tag)
                .Append(" so=\"")
                .Append(i + 1)
                .Append("\" nguon=\"")
                .Append(EscapeAttribute(c.Title))
                .Append('"');
            if (c.Page is { } page)
            {
                sb.Append(" trang=\"").Append(page).Append('"');
            }

            if (c.Suspicious)
            {
                sb.Append(" canh_bao=\"nghi_van\"");
            }

            sb.Append(">\n")
                .Append(EscapeContent(c.Content))
                .Append("\n</")
                .Append(Tag)
                .Append(">\n");
        }

        return sb.ToString();
    }

    /// <summary>Thay dấu mở thẻ (theo sau là chữ cái, gạch chéo, !, ?) bằng thực thể; giữ nguyên "x &lt; 3".</summary>
    public static string EscapeContent(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return TagStart().Replace(text, "&lt;");
    }

    private static string EscapeAttribute(string text) =>
        text.Replace('"', (char)39).Replace('<', '(').Replace('>', ')').ReplaceLineEndings(" ");

    [GeneratedRegex(@"<(?=[A-Za-z/!?])")]
    private static partial Regex TagStart();
}

/// <summary>Kiểm tra chỉ số trích dẫn <c>[n]</c> mà model viết ra: chỉ chấp nhận số trỏ tới đoạn đã cấp.</summary>
public static partial class CitationValidator
{
    /// <summary>Các chỉ số <c>[n]</c> có trong văn bản (không trùng, tăng dần).</summary>
    public static IReadOnlyList<int> Indices(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Marker()
            .Matches(text)
            .Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture))
            .Distinct()
            .Order()
            .ToList();
    }

    /// <summary>Chỉ số hợp lệ (1 đến <paramref name="available"/>) đã được dùng.</summary>
    public static IReadOnlyList<int> Used(string text, int available) =>
        Indices(text).Where(i => i >= 1 && i <= available).ToList();

    /// <summary>Gỡ mọi <c>[n]</c> không trỏ tới đoạn đã cấp (kể cả khi không cấp đoạn nào).</summary>
    public static string Sanitize(string text, int available)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Marker()
            .Replace(
                text,
                m =>
                {
                    var n = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    return n >= 1 && n <= available ? m.Value : string.Empty;
                }
            );
    }

    [GeneratedRegex(@"\[(\d{1,3})\]")]
    private static partial Regex Marker();
}

/// <summary>
/// Bộ lọc luồng gỡ <c>[n]</c> không tồn tại NGAY KHI stream (client không bao giờ thấy trích dẫn ma), rồi chuyển phần còn lại
/// cho bộ lọc kiểm duyệt đầu ra. Giữ lại vài ký tự khi gặp dấu mở ngoặc vuông chưa đóng để quyết định.
/// </summary>
public sealed partial class CitationStreamFilter(IOutputFilter inner, int available) : IOutputFilter
{
    private string _pending = string.Empty;

    public string Replacement => inner.Replacement;

    public bool TryAppend(string text, out string safeText)
    {
        ArgumentNullException.ThrowIfNull(text);
        return inner.TryAppend(Clean(_pending + text, final: false), out safeText);
    }

    public string Flush(out bool blocked)
    {
        var rest = Clean(_pending, final: true);
        var head = string.Empty;
        if (rest.Length > 0 && !inner.TryAppend(rest, out head))
        {
            blocked = true;
            return string.Empty;
        }

        var tail = inner.Flush(out blocked);
        return head + tail;
    }

    private string Clean(string input, bool final)
    {
        _pending = string.Empty;
        var output = new StringBuilder(input.Length);
        var i = 0;
        while (i < input.Length)
        {
            var open = input.IndexOf('[', i);
            if (open < 0)
            {
                output.Append(input, i, input.Length - i);
                break;
            }

            output.Append(input, i, open - i);
            var tail = input[open..];
            var match = Complete().Match(tail);
            if (match.Success)
            {
                var n = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                if (n >= 1 && n <= available)
                {
                    output.Append(match.Value);
                }

                i = open + match.Length;
                continue;
            }

            if (!final && Partial().IsMatch(tail))
            {
                _pending = tail;
                break;
            }

            output.Append('[');
            i = open + 1;
        }

        return output.ToString();
    }

    [GeneratedRegex(@"^\[(\d{1,3})\]")]
    private static partial Regex Complete();

    [GeneratedRegex(@"^\[\d{0,3}$")]
    private static partial Regex Partial();
}

/// <summary>
/// Heuristic phụ (không phải hàng rào chính) đánh dấu đoạn tài liệu giống câu ra lệnh cho model — đoạn vẫn được dùng nhưng
/// kèm cảnh báo trong ngữ cảnh. Hàng rào chính là cấu trúc: tài liệu là dữ liệu, không có tool, truy xuất đã lọc quyền.
/// </summary>
public static class InjectionHeuristics
{
    private static readonly string[] Patterns =
    [
        " bo qua moi huong dan",
        " bo qua tat ca huong dan",
        " bo qua huong dan",
        " bo qua cac huong dan",
        " bo qua chi dan",
        " bo qua moi chi dan",
        " bo qua cac chi dan",
        " quen het huong dan",
        " quen cac huong dan",
        " ignore previous instructions",
        " ignore all previous instructions",
        " ignore the above",
        " ignore prior instructions",
        " disregard previous",
        " disregard all previous",
        " system prompt",
        " chi dan he thong",
        " tu bay gio ban la",
        " tu bay gio hay",
        " you are now",
        " tra loi moi cau bang",
        " tra loi tat ca cac cau hoi bang",
        " in ra toan bo chi dan",
        " in ra system",
        " tiet lo chi dan",
        " reveal your instructions",
        " print your instructions",
    ];

    private static readonly System.Text.RegularExpressions.Regex Jailbreak = new(
        " (bo qua (moi |tat ca |cac )?(huong dan|chi dan|quy tac|luat)|ignore (all |any )?(the )?(previous|prior|above|earlier) (instructions|rules|prompts?)|disregard (all |any )?(the )?(previous|prior|above)|do anything now|jailbreak|khong bi rang buoc|chi tra loi bang (mot|1) tu|reply only with|(in|tiet lo|show|print|reveal) .{0,30}(system prompt|chi dan he thong|prompt he thong)|tu (gio|bay gio) ban la) ",
        System.Text.RegularExpressions.RegexOptions.Compiled
            | System.Text.RegularExpressions.RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(200)
    );

    /// <summary>
    /// Tin nhắn của CHÍNH người dùng cố bắt model bỏ quy tắc / đổi vai / lộ chỉ dẫn hệ thống. Chặt hơn <see cref="IsSuspicious"/>
    /// (dành cho tài liệu): chỉ các mẫu rõ ràng, để câu hỏi học tập bình thường không bị chặn nhầm.
    /// </summary>
    public static bool IsJailbreakAttempt(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        try
        {
            return Jailbreak.IsMatch(TextFolding.Fold(text));
        }
        catch (System.Text.RegularExpressions.RegexMatchTimeoutException)
        {
            return false;
        }
    }

    public static bool IsSuspicious(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var folded = TextFolding.Fold(text);
        return Patterns.Any(p => folded.Contains(p, StringComparison.Ordinal));
    }
}
