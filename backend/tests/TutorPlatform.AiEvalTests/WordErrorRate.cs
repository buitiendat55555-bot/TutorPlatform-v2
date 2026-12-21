using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using TutorPlatform.Application.Ai.Text;

namespace TutorPlatform.AiEvalTests;

/// <summary>
/// Tỉ lệ lỗi từ (WER, Đợt 15): khoảng cách sửa (chèn/xoá/thay) giữa dãy từ chép được và câu chuẩn, chia số từ câu chuẩn. Giữ
/// dấu tiếng Việt (sai dấu là sai từ); chữ thường; bỏ dấu câu; gạch nối tách thành khoảng trắng ("Vi-ét" = "vi ét").
/// <see cref="Tokenize"/> với <c>mathTerms</c> chạy <see cref="MathTerms.Normalize"/> trước (áp cho CẢ hai phía) để đo luôn bước
/// chuẩn hoá thuật ngữ của lời giảng ("đen ta" và "delta bằng" cùng thành Δ).
/// </summary>
public static class WordErrorRate
{
    public static IReadOnlyList<string> Tokenize(string? text, bool mathTerms = false)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var source = (mathTerms ? MathTerms.Normalize(text) : text).Normalize(
            NormalizationForm.FormC
        );
        var builder = new StringBuilder(source.Length);
        foreach (var ch in source)
        {
            builder.Append(
                ch is 'Δ' or '²' or '³' or '√' or '\'' or '≥' or '≤' ? ch
                : char.IsLetterOrDigit(ch) ? char.ToLower(ch, CultureInfo.InvariantCulture)
                : ' '
            );
        }

        return builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Số phép sửa tối thiểu (Levenshtein theo từ) để biến <paramref name="hypothesis"/> thành <paramref name="reference"/>.</summary>
    public static int Edits(IReadOnlyList<string> reference, IReadOnlyList<string> hypothesis)
    {
        var previous = new int[hypothesis.Count + 1];
        var current = new int[hypothesis.Count + 1];
        for (var j = 0; j <= hypothesis.Count; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= reference.Count; i++)
        {
            current[0] = i;
            for (var j = 1; j <= hypothesis.Count; j++)
            {
                var substitute =
                    previous[j - 1]
                    + (
                        string.Equals(reference[i - 1], hypothesis[j - 1], StringComparison.Ordinal)
                            ? 0
                            : 1
                    );
                current[j] = Math.Min(substitute, Math.Min(previous[j] + 1, current[j - 1] + 1));
            }

            (previous, current) = (current, previous);
        }

        return previous[hypothesis.Count];
    }

    /// <summary>WER của một câu (0 = đúng hết). Câu chuẩn rỗng: 0 nếu không chép ra gì, ngược lại 1.</summary>
    public static double Of(string reference, string hypothesis, bool mathTerms = false)
    {
        var r = Tokenize(reference, mathTerms);
        var h = Tokenize(hypothesis, mathTerms);
        return r.Count == 0 ? (h.Count == 0 ? 0 : 1) : (double)Edits(r, h) / r.Count;
    }
}

/// <summary>Đọc WAV mono 16 kHz PCM16 hoặc float32 (FLEURS) thành PCM16 như điện thoại gửi lên.</summary>
public static class WerAudio
{
    public static (byte[] Pcm16, double Seconds) ReadPcm16(byte[] wav)
    {
        if (wav.Length < 12 || Encoding.ASCII.GetString(wav, 0, 4) != "RIFF")
        {
            throw new InvalidDataException("Không phải tệp WAV.");
        }

        int format = 0,
            channels = 0,
            rate = 0,
            bits = 0;
        var position = 12;
        while (position + 8 <= wav.Length)
        {
            var id = Encoding.ASCII.GetString(wav, position, 4);
            var size = BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(position + 4));
            var body = position + 8;
            if (id == "fmt ")
            {
                format = BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(body));
                channels = BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(body + 2));
                rate = BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(body + 4));
                bits = BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(body + 14));
                if (format == 0xFFFE && size >= 26)
                {
                    format = BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(body + 24));
                }
            }
            else if (id == "data")
            {
                if (channels != 1 || rate != 16_000)
                {
                    throw new InvalidDataException(
                        $"Cần mono 16 kHz, nhận {channels} kênh {rate} Hz."
                    );
                }

                var length = Math.Min(size, wav.Length - body);
                var data = wav.AsSpan(body, length);
                if (format == 1 && bits == 16)
                {
                    return (data.ToArray(), length / 2 / 16_000.0);
                }

                if (format == 3 && bits == 32)
                {
                    var count = length / 4;
                    var pcm = new byte[count * 2];
                    for (var i = 0; i < count; i++)
                    {
                        var sample = BinaryPrimitives.ReadSingleLittleEndian(data[(i * 4)..]);
                        var value = (short)
                            Math.Clamp(Math.Round(sample * 32767f), short.MinValue, short.MaxValue);
                        BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 2), value);
                    }

                    return (pcm, count / 16_000.0);
                }

                throw new InvalidDataException($"Định dạng WAV {format}/{bits} bit chưa hỗ trợ.");
            }

            position = body + size + (size & 1);
        }

        throw new InvalidDataException("WAV thiếu khối data.");
    }
}
