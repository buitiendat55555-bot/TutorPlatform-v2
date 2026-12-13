using TutorPlatform.Application.Ai.Speech;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Đợt 10: chặn khúc im lặng và câu ảo Whisper khỏi lời giảng.</summary>
public class SpeechGuardsTests
{
    private static byte[] Pcm(Func<int, double> wave, int samples = 16000)
    {
        var bytes = new byte[samples * 2];
        for (var i = 0; i < samples; i++)
        {
            var value = (short)Math.Clamp(wave(i) * 32767, short.MinValue, short.MaxValue);
            bytes[2 * i] = (byte)(value & 0xFF);
            bytes[(2 * i) + 1] = (byte)((value >> 8) & 0xFF);
        }

        return bytes;
    }

    [Fact]
    public void IsNearSilent_AllZeros_FromEmulatorMic_IsTrue() =>
        SpeechGuards.IsNearSilent(new byte[32000]).ShouldBeTrue();

    [Fact]
    public void IsNearSilent_EmptyBuffer_IsTrue() =>
        SpeechGuards.IsNearSilent(ReadOnlySpan<byte>.Empty).ShouldBeTrue();

    [Fact]
    public void IsNearSilent_FaintRoomHiss_IsTrue() =>
        // ~-60 dBFS
        SpeechGuards.IsNearSilent(Pcm(i => 0.001 * Math.Sin(i * 0.7))).ShouldBeTrue();

    [Fact]
    public void IsNearSilent_SpeechLevelTone_IsFalse() =>
        // ~-23 dBFS, mức giọng nói qua micro điện thoại
        SpeechGuards
            .IsNearSilent(Pcm(i => 0.1 * Math.Sin(i * 2 * Math.PI * 220 / 16000)))
            .ShouldBeFalse();

    // Đợt 15: giọng thật thu nhỏ (FLEURS, RMS ~0,002) bị ngưỡng cũ bỏ nhầm; có VAD thì dùng ngưỡng thấp, VAD xét tiếp.
    [Fact]
    public void IsNearSilent_QuietSpeech_DroppedByDefault_KeptWithVadThreshold()
    {
        var quiet = Pcm(i => 0.0028 * Math.Sin(i * 2 * Math.PI * 220 / 16000)); // RMS ~0,002

        SpeechGuards.IsNearSilent(quiet).ShouldBeTrue();
        SpeechGuards.IsNearSilent(quiet, SpeechGuards.SilenceRmsWithVad).ShouldBeFalse();
        SpeechGuards.IsNearSilent(new byte[32000], SpeechGuards.SilenceRmsWithVad).ShouldBeTrue();
    }

    [Fact]
    public void Rms_FullScaleSquare_IsAboutOne() =>
        SpeechGuards.Rms(Pcm(i => i % 2 == 0 ? 1 : -1)).ShouldBe(1, 0.001);

    [Theory]
    [InlineData("Để không bỏ lỡ những video hấp dẫn.")]
    [InlineData("Để không nhé, hãy subscribe cho kênh Ghiền Mì Gõ Để không nhé.")]
    [InlineData("Hãy đăng ký kênh để ủng hộ mình nhé")]
    [InlineData("Cảm ơn các bạn đã theo dõi")]
    [InlineData("Phụ đề bởi cộng đồng Amara.org")]
    public void IsPhantom_KnownWhisperHallucinations_AreDropped(string text) =>
        SpeechGuards.IsPhantom(text).ShouldBeTrue();

    [Theory]
    [InlineData("Đen ta bằng b bình phương trừ bốn a c.")]
    [InlineData("Theo định lý Vi-ét, tổng hai nghiệm bằng trừ b chia a.")]
    [InlineData("Các em xem lại video bài giảng hôm trước nhé.")]
    [InlineData("")]
    [InlineData(null)]
    public void IsPhantom_RealLecture_IsKept(string? text) =>
        SpeechGuards.IsPhantom(text).ShouldBeFalse();

    [Fact]
    public void Fold_RemovesVietnameseMarks_AndCollapsesSpaces() =>
        SpeechGuards.Fold("  Đen  TA   bằng ").ShouldBe("den ta bang");
}
