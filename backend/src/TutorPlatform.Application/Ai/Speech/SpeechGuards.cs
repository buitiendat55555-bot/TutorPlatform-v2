using System.Globalization;
using System.Text;

namespace TutorPlatform.Application.Ai.Speech;

/// <summary>
/// Chặn "lời giảng ma" (Đợt 10): micro không thu được tiếng (máy ảo Android mặc định không nối micro laptop, mic bị tắt) gửi
/// lên toàn khúc im lặng; Whisper gặp im lặng hay "bịa" câu cuối video YouTube như "Để không bỏ lỡ những video hấp dẫn",
/// "hãy subscribe cho kênh…". Các câu đó lọt vào lời giảng làm "Em chưa hiểu", tóm tắt, bài ôn giải thích nội dung rác.
/// Hai lớp chặn: (1) khúc gần như im lặng thì không chạy Whisper; (2) đoạn chép ra là câu ảo đã biết thì bỏ.
/// </summary>
public static class SpeechGuards
{
    /// <summary>
    /// Ngưỡng RMS (thang [0, 1]) coi là im lặng: ~-50 dBFS. Giọng nói bình thường qua micro điện thoại ~-30…-15 dBFS; tiếng
    /// nền phòng yên tĩnh ~-60…-45 dBFS. Micro máy ảo không nối âm thanh trả toàn số 0.
    /// </summary>
    public const double SilenceRms = 0.003;

    /// <summary>
    /// Ngưỡng khi có Silero VAD (Đợt 15): ~-66 dBFS, chỉ chặn khúc gần như im hẳn; còn lại để VAD xét có tiếng người hay
    /// không. Đo trên FLEURS: 5/20 câu giọng thật thu nhỏ (RMS 0,0015–0,0026) bị ngưỡng <see cref="SilenceRms"/> bỏ nhầm.
    /// </summary>
    public const double SilenceRmsWithVad = 0.0005;

    /// <summary>Căn trung bình bình phương của PCM 16-bit little-endian, thang [0, 1].</summary>
    public static double Rms(ReadOnlySpan<byte> pcm16)
    {
        var count = pcm16.Length / 2;
        if (count == 0)
        {
            return 0;
        }

        double sum = 0;
        for (var i = 0; i < count; i++)
        {
            var sample = (short)(pcm16[2 * i] | (pcm16[(2 * i) + 1] << 8)) / 32768d;
            sum += sample * sample;
        }

        return Math.Sqrt(sum / count);
    }

    /// <summary><c>true</c> nếu khúc gần như im lặng (không đáng chạy Whisper).</summary>
    public static bool IsNearSilent(ReadOnlySpan<byte> pcm16, double threshold = SilenceRms) =>
        Rms(pcm16) < threshold;

    // Cụm đặc trưng của câu ảo Whisper tiếng Việt (so khớp sau khi bỏ dấu, chữ thường). Chỉ cụm không thể xuất hiện trong
    // lời giảng thật, để không xoá nhầm nội dung bài học.
    private static readonly string[] PhantomMarkers =
    [
        "subscribe",
        "dang ky kenh",
        "dang ki kenh",
        "bo lo nhung video",
        "video hap dan",
        "cam on cac ban da theo doi",
        "cam on cac ban da xem",
        "hen gap lai cac ban trong nhung video",
        "like va share",
        "nhan chuong thong bao",
        "ghien mi go",
        "la la school",
        "phu de boi",
        "amara.org",
    ];

    /// <summary><c>true</c> nếu đoạn chép là câu ảo đã biết của Whisper (không phải lời giảng).</summary>
    public static bool IsPhantom(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var folded = Fold(text);
        foreach (var marker in PhantomMarkers)
        {
            if (folded.Contains(marker, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Chữ thường, bỏ dấu tiếng Việt (đ → d), gộp khoảng trắng.</summary>
    public static string Fold(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var space = false;
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                if (!space && builder.Length > 0)
                {
                    builder.Append(' ');
                }

                space = true;
                continue;
            }

            space = false;
            builder.Append(c == 'đ' ? 'd' : c);
        }

        return builder.ToString().TrimEnd();
    }
}
