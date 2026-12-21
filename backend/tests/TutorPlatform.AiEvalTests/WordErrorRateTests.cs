using System.Buffers.Binary;
using System.Text;

namespace TutorPlatform.AiEvalTests;

/// <summary>Cách tính WER là mã thuần: kiểm bằng test thường để số đo ở docs/BAO-CAO-DOT-15.md tin được.</summary>
public class WordErrorRateTests
{
    [Fact]
    public void Tokenize_LowercasesKeepsDiacritics_DropsPunctuation_SplitsHyphens()
    {
        WordErrorRate
            .Tokenize("Theo hệ thức Vi-ét, TỔNG hai nghiệm.")
            .ShouldBe(["theo", "hệ", "thức", "vi", "ét", "tổng", "hai", "nghiệm"]);
    }

    [Fact]
    public void Tokenize_WithMathTerms_MapsSpokenDeltaAndSquareToSymbols()
    {
        WordErrorRate
            .Tokenize("tính đen ta bằng b bình phương", mathTerms: true)
            .ShouldBe(["tính", "Δ", "bằng", "b²"]);
    }

    [Theory]
    [InlineData("phương trình bậc hai", "phương trình bậc hai", 0.0)]
    [InlineData("phương trình bậc hai", "phương trình bậc", 0.25)] // xoá 1
    [InlineData("phương trình bậc hai", "phương chình bậc hai", 0.25)] // thay 1
    [InlineData("phương trình bậc hai", "phương trình bậc hai nhé", 0.25)] // chèn 1
    [InlineData("nghiệm kép", "nghiêm kep", 1.0)] // sai dấu là sai từ
    [InlineData("", "", 0.0)]
    [InlineData("", "cảm ơn các bạn đã xem", 1.0)] // câu bịa trên đoạn chỉ có ồn
    public void Of_CountsInsertDeleteSubstitute(
        string reference,
        string hypothesis,
        double expected
    )
    {
        WordErrorRate.Of(reference, hypothesis).ShouldBe(expected, 1e-9);
    }

    [Fact]
    public void Of_MathTerms_TreatsSpokenAndSymbolFormsAlike()
    {
        const string reference = "nếu đen ta lớn hơn hoặc bằng không";
        const string hypothesis = "nếu Δ ≥ không";

        WordErrorRate.Of(reference, hypothesis).ShouldBeGreaterThan(0);
        WordErrorRate.Of(reference, hypothesis, mathTerms: true).ShouldBe(0);
    }

    private static byte[] Wav(ushort format, ushort bits, byte[] data)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.ASCII);
        writer.Write("RIFF"u8);
        writer.Write(36 + data.Length);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write(format);
        writer.Write((ushort)1);
        writer.Write(16_000);
        writer.Write(16_000 * bits / 8);
        writer.Write((ushort)(bits / 8));
        writer.Write(bits);
        writer.Write("data"u8);
        writer.Write(data.Length);
        writer.Write(data);
        return stream.ToArray();
    }

    [Fact]
    public void ReadPcm16_Float32_ConvertsAndClamps()
    {
        var data = new byte[12];
        BinaryPrimitives.WriteSingleLittleEndian(data, 0.5f);
        BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(4), -2f);
        BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(8), 1f);

        var (pcm, seconds) = WerAudio.ReadPcm16(Wav(3, 32, data));

        BinaryPrimitives.ReadInt16LittleEndian(pcm).ShouldBe((short)16384);
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(2)).ShouldBe(short.MinValue);
        BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(4)).ShouldBe(short.MaxValue);
        seconds.ShouldBe(3 / 16_000.0, 1e-12);
    }

    [Fact]
    public void ReadPcm16_Pcm16_PassesThrough_AndRejectsOtherRates()
    {
        byte[] data = [1, 2, 3, 4];

        WerAudio.ReadPcm16(Wav(1, 16, data)).Pcm16.ShouldBe(data);
        var stereo = Wav(1, 16, data);
        stereo[22] = 2;
        Should.Throw<InvalidDataException>(() => WerAudio.ReadPcm16(stereo));
    }
}
