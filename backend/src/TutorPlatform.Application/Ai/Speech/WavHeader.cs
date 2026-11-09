using System.Buffers.Binary;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Speech;

/// <summary>Vị trí và độ dài dữ liệu PCM trong một tệp WAV đã kiểm.</summary>
public sealed record WavInfo(int DataOffset, int DataLength)
{
    public const int BytesPerSecond = WavHeader.SampleRate * 2;

    /// <summary>Thời lượng (mili giây) tính từ độ dài khối <c>data</c>.</summary>
    public long DurationMs => DataLength * 1000L / BytesPerSecond;
}

/// <summary>
/// Đọc và kiểm tiêu đề WAV (A16/A21): chỉ nhận RIFF/WAVE, khối <c>fmt </c> là PCM (1), 1 kênh, 16000 Hz, 16 bit; khối
/// <c>data</c> khai đúng độ dài (không vượt phần byte thực có, chẵn, lớn hơn 0). Máy khách (web/mobile) chịu trách nhiệm đổi
/// định dạng nên server không cần FFmpeg. Không đọc tệp, không ghi gì ra đĩa.
/// </summary>
public static class WavHeader
{
    public const int SampleRate = 16_000;
    public const int Channels = 1;
    public const int BitsPerSample = 16;

    /// <summary>Số khối tối đa duyệt trước khi bỏ cuộc (chặn tiêu đề độc hại tạo vòng lặp dài).</summary>
    private const int MaxChunks = 32;

    public static Result<WavInfo> Parse(ReadOnlySpan<byte> wav, int maxSeconds, long maxBytes)
    {
        if (wav.Length > maxBytes)
        {
            return AiErrors.AudioTooLong(maxSeconds);
        }

        if (
            wav.Length < 12
            || !wav[..4].SequenceEqual("RIFF"u8)
            || !wav.Slice(8, 4).SequenceEqual("WAVE"u8)
        )
        {
            return AiErrors.AudioInvalidFormat;
        }

        var position = 12;
        var formatOk = false;
        for (var chunk = 0; chunk < MaxChunks && position + 8 <= wav.Length; chunk++)
        {
            var id = wav.Slice(position, 4);
            var size = BinaryPrimitives.ReadUInt32LittleEndian(wav.Slice(position + 4, 4));
            var body = position + 8;

            if (id.SequenceEqual("fmt "u8))
            {
                if (size < 16 || body + 16 > wav.Length)
                {
                    return AiErrors.AudioInvalidFormat;
                }

                var format = BinaryPrimitives.ReadUInt16LittleEndian(wav.Slice(body, 2));
                var channels = BinaryPrimitives.ReadUInt16LittleEndian(wav.Slice(body + 2, 2));
                var rate = BinaryPrimitives.ReadUInt32LittleEndian(wav.Slice(body + 4, 4));
                var blockAlign = BinaryPrimitives.ReadUInt16LittleEndian(wav.Slice(body + 12, 2));
                var bits = BinaryPrimitives.ReadUInt16LittleEndian(wav.Slice(body + 14, 2));
                if (
                    format != 1
                    || channels != Channels
                    || rate != SampleRate
                    || bits != BitsPerSample
                    || blockAlign != Channels * BitsPerSample / 8
                )
                {
                    return AiErrors.AudioInvalidFormat;
                }

                formatOk = true;
            }
            else if (id.SequenceEqual("data"u8))
            {
                // Khối data phải đứng sau fmt; độ dài khai báo phải nằm trọn trong dữ liệu thực có (chặn data khai sai và
                // kiểu streaming 0xFFFFFFFF), chẵn và lớn hơn 0.
                if (!formatOk || size == 0 || size > (uint)(wav.Length - body) || size % 2 != 0)
                {
                    return AiErrors.AudioInvalidFormat;
                }

                var info = new WavInfo(body, (int)size);
                return info.DurationMs > maxSeconds * 1000L
                    ? AiErrors.AudioTooLong(maxSeconds)
                    : info;
            }

            // Khối kế tiếp nằm sau phần thân, căn chẵn byte theo chuẩn RIFF.
            var next = (long)body + size + (size % 2);
            if (next > wav.Length)
            {
                return AiErrors.AudioInvalidFormat;
            }

            position = (int)next;
        }

        return AiErrors.AudioInvalidFormat;
    }
}
