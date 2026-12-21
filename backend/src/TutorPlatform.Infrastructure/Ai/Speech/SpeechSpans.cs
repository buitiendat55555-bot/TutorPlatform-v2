namespace TutorPlatform.Infrastructure.Ai.Speech;

/// <summary>
/// Cắt mẫu âm thanh theo các đoạn có tiếng người (kết quả Silero VAD, Đợt 15): đệm thêm hai đầu mỗi đoạn để không cụt âm,
/// gộp đoạn chồng nhau, ghép lại liền mạch. Hàm thuần để kiểm thử không cần model.
/// </summary>
public static class SpeechSpans
{
    /// <summary>Tần số lấy mẫu Whisper dùng.</summary>
    public const int SampleRate = 16_000;

    /// <summary>
    /// Ghép các đoạn <paramref name="spans"/> (thời điểm tính từ đầu khúc) của <paramref name="samples"/>, mỗi đoạn nới thêm
    /// <paramref name="padding"/> hai đầu, cắt theo biên khúc. Không có đoạn nào ⇒ mảng rỗng (khúc chỉ có lặng/ồn).
    /// </summary>
    public static float[] Extract(
        float[] samples,
        IReadOnlyList<(TimeSpan Start, TimeSpan End)> spans,
        TimeSpan padding
    )
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentNullException.ThrowIfNull(spans);
        var ranges = new List<(int From, int To)>();
        foreach (var (start, end) in spans.OrderBy(s => s.Start))
        {
            var from = Math.Clamp(ToIndex(start - padding), 0, samples.Length);
            var to = Math.Clamp(ToIndex(end + padding), 0, samples.Length);
            if (to <= from)
            {
                continue;
            }

            if (ranges.Count > 0 && from <= ranges[^1].To)
            {
                ranges[^1] = (ranges[^1].From, Math.Max(ranges[^1].To, to));
            }
            else
            {
                ranges.Add((from, to));
            }
        }

        var result = new float[ranges.Sum(r => r.To - r.From)];
        var offset = 0;
        foreach (var (from, to) in ranges)
        {
            Array.Copy(samples, from, result, offset, to - from);
            offset += to - from;
        }

        return result;
    }

    private static int ToIndex(TimeSpan time) =>
        (int)Math.Round(time.TotalSeconds * SampleRate, MidpointRounding.AwayFromZero);
}
