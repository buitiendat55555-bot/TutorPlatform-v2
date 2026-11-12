using System.Globalization;
using System.Text;

namespace TutorPlatform.Application.Ai.Documents;

/// <summary>Một đoạn văn bản đã chia, mang số trang/mục nguồn.</summary>
public sealed record TextChunk(int Ordinal, int? Page, string? Section, string Text);

/// <summary>Một trang (PDF) hoặc mục (DOCX) văn bản đã trích; ghi chú là một "trang" duy nhất không số trang.</summary>
public sealed record ExtractedPage(int? Number, string? Section, string Text);

/// <summary>
/// Chia văn bản thành đoạn ~<c>ChunkChars</c> ký tự (≈ 500 token) chồng <c>OverlapChars</c> (≈ 50 token). Ưu tiên cắt ở ranh
/// giới đoạn, rồi câu, rồi dòng, rồi khoảng trắng; không bao giờ vượt qua ranh giới trang. Đoạn ngắn hơn
/// <see cref="MinChars"/> bị bỏ. Thuần, không I/O.
/// </summary>
public static class TextChunker
{
    public const int MinChars = 40;

    public static IReadOnlyList<TextChunk> Chunk(
        IEnumerable<ExtractedPage> pages,
        int chunkChars,
        int overlapChars
    )
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentOutOfRangeException.ThrowIfLessThan(chunkChars, 100);
        ArgumentOutOfRangeException.ThrowIfNegative(overlapChars);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(overlapChars, chunkChars / 2);

        var result = new List<TextChunk>();
        foreach (var page in pages)
        {
            foreach (var piece in SplitPage(page.Text, chunkChars, overlapChars))
            {
                if (piece.Length >= MinChars)
                {
                    result.Add(new TextChunk(result.Count, page.Number, page.Section, piece));
                }
            }
        }

        return result;
    }

    private static IEnumerable<string> SplitPage(string text, int size, int overlap)
    {
        var length = text.Length;
        var position = 0;
        while (position < length)
        {
            var end = Math.Min(position + size, length);
            var cut = end == length ? length : FindBreak(text, position, end, size);
            var piece = text[position..cut].Trim();
            if (piece.Length > 0)
            {
                yield return piece;
            }

            if (cut >= length)
            {
                yield break;
            }

            var next = AlignToWord(text, Math.Max(position + 1, cut - overlap), cut);
            position = Math.Max(next, position + 1);
        }
    }

    /// <summary>Vị trí cắt tốt nhất trong (start + 60% cỡ, end]: đoạn &gt; câu &gt; dòng &gt; khoảng trắng; không có thì cắt cứng.</summary>
    private static int FindBreak(string text, int start, int end, int size)
    {
        var floor = Math.Min(end - 1, start + (int)(size * 0.6));
        for (var i = end - 1; i > floor; i--)
        {
            if (text[i] == '\n' && text[i - 1] == '\n')
            {
                return i + 1;
            }
        }

        for (var i = end - 1; i > floor; i--)
        {
            if (
                text[i] is '.' or '?' or '!' or '…'
                && i + 1 < text.Length
                && char.IsWhiteSpace(text[i + 1])
            )
            {
                return i + 1;
            }
        }

        for (var i = end - 1; i > floor; i--)
        {
            if (text[i] == '\n')
            {
                return i + 1;
            }
        }

        for (var i = end - 1; i > floor; i--)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                return i + 1;
            }
        }

        // Không có điểm cắt tự nhiên (chuỗi dài không khoảng trắng): cắt cứng, không tách cặp thay thế.
        return char.IsHighSurrogate(text[end - 1]) ? end - 1 : end;
    }

    /// <summary>Đẩy điểm bắt đầu đoạn chồng tới đầu từ kế tiếp để không bắt đầu giữa một từ.</summary>
    private static int AlignToWord(string text, int from, int limit)
    {
        var i = from;
        if (i > 0 && !char.IsWhiteSpace(text[i - 1]))
        {
            while (i < limit && !char.IsWhiteSpace(text[i]))
            {
                i++;
            }
        }

        while (i < limit && char.IsWhiteSpace(text[i]))
        {
            i++;
        }

        return i >= limit ? limit : i;
    }
}

/// <summary>Chuẩn hoá văn bản trích: Unicode NFC, bỏ ký tự điều khiển, gộp khoảng trắng và dòng trống.</summary>
public static class DocumentText
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var normalized = text.Normalize(NormalizationForm.FormC)
            .Replace("\r\n", "\n")
            .Replace('\r', '\n');
        var sb = new StringBuilder(normalized.Length);
        var blankRun = 0;
        var lastWasSpace = false;
        foreach (var ch in normalized)
        {
            if (ch == '\n')
            {
                while (sb.Length > 0 && sb[^1] == ' ')
                {
                    sb.Length--;
                }

                blankRun++;
                if (blankRun <= 2 && sb.Length > 0)
                {
                    sb.Append('\n');
                }

                lastWasSpace = false;
                continue;
            }

            if (ch == '\t' || ch == ' ' || ch == ' ')
            {
                if (!lastWasSpace && sb.Length > 0 && sb[^1] != '\n')
                {
                    sb.Append(' ');
                    lastWasSpace = true;
                }

                continue;
            }

            if (
                char.IsControl(ch)
                || CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.Format
            )
            {
                continue;
            }

            blankRun = 0;
            lastWasSpace = false;
            sb.Append(ch);
        }

        return sb.ToString().Trim();
    }
}
