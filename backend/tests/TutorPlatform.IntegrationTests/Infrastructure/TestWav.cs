namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>Dựng tệp WAV trong bộ nhớ cho test chuyển giọng nói (mặc định đúng 16 kHz mono PCM16).</summary>
public static class TestWav
{
    public static byte[] Wav(
        int seconds = 1,
        ushort format = 1,
        ushort channels = 1,
        uint rate = 16_000,
        ushort bits = 16,
        int? dataBytes = null,
        uint? declaredData = null,
        byte[]? chunkBeforeData = null,
        byte[]? chunkAfterData = null
    )
    {
        var length = dataBytes ?? (seconds * 16_000 * 2);
        var data = new byte[length];
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8);
        w.Write(36 + length);
        w.Write("WAVE"u8);
        w.Write("fmt "u8);
        w.Write(16);
        w.Write(format);
        w.Write(channels);
        w.Write(rate);
        w.Write(rate * channels * bits / 8);
        w.Write((ushort)(channels * bits / 8));
        w.Write(bits);
        if (chunkBeforeData is not null)
        {
            w.Write("LIST"u8);
            w.Write(chunkBeforeData.Length);
            w.Write(chunkBeforeData);
        }

        w.Write("data"u8);
        w.Write(declaredData ?? (uint)length);
        w.Write(data);
        if (chunkAfterData is not null)
        {
            w.Write("LIST"u8);
            w.Write(chunkAfterData.Length);
            w.Write(chunkAfterData);
        }

        return ms.ToArray();
    }
}
