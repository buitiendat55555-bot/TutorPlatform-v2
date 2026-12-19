using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Speech;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Speech;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Đợt 15: câu mồi thuật ngữ theo môn cho Whisper, cắt âm thanh theo đoạn có tiếng (VAD), cấu hình VAD.</summary>
public class WhisperTuningTests
{
    // ---------- WhisperPrompts ----------

    [Theory]
    [InlineData("Toán", "nghiệm kép")]
    [InlineData("Toán 9", "phương trình bậc hai")]
    [InlineData("toan", "đạo hàm")]
    [InlineData("Vật lý", "gia tốc")]
    [InlineData("Hoá học", "dung dịch")]
    [InlineData("Hóa học", "dung dịch")]
    [InlineData("Sinh học", "nhiễm sắc thể")]
    [InlineData("Ngữ văn", "biện pháp tu từ")]
    [InlineData("Tiếng Anh", "câu bị động")]
    public void TermsFor_KnownSubject_ReturnsItsTerms(string subject, string expected)
    {
        WhisperPrompts.TermsFor(subject).ShouldContain(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Lịch sử")]
    [InlineData("Âm nhạc")]
    public void TermsFor_UnknownOrMissingSubject_UsesGeneralTerms(string? subject)
    {
        var terms = WhisperPrompts.TermsFor(subject);

        terms.ShouldContain("bài tập");
        terms.ShouldNotContain("nghiệm kép");
    }

    [Fact]
    public void ForLecture_MathWithTopic_HasSubjectTopicAndTerms()
    {
        var prompt = WhisperPrompts.ForLecture("Toán", "Ôn tập phương trình bậc hai");

        prompt.ShouldStartWith("Bài giảng môn Toán: Ôn tập phương trình bậc hai. Thuật ngữ: ");
        prompt.ShouldContain("delta");
        prompt.ShouldContain("nghiệm kép");
        prompt.ShouldContain("hệ số");
        prompt.ShouldContain("đạo hàm");
        prompt.Length.ShouldBeLessThanOrEqualTo(WhisperPrompts.MaxChars);
    }

    [Fact]
    public void ForLecture_TopicIsCleanedAndCapped_PromptStaysShort()
    {
        var longTopic = "Chủ\nđề\t" + new string('x', 500);

        var prompt = WhisperPrompts.ForLecture("Toán", longTopic);

        prompt.ShouldNotContain("\n");
        prompt.ShouldNotContain("\t");
        prompt.ShouldContain("Chủ đề ");
        prompt.ShouldNotContain(new string('x', WhisperPrompts.MaxTopicChars));
        prompt.Length.ShouldBeLessThanOrEqualTo(WhisperPrompts.MaxChars);
        prompt.ShouldEndWith(".");
    }

    [Fact]
    public void ForLecture_NoSubject_StillGivesGeneralPrompt()
    {
        WhisperPrompts
            .ForLecture(null)
            .ShouldBe("Bài giảng. Thuật ngữ: " + WhisperPrompts.TermsFor(null) + ".");
    }

    [Fact]
    public void ForQuestion_UsesMathTerms_AndFitsLimit()
    {
        var prompt = WhisperPrompts.ForQuestion();

        prompt.ShouldContain("phương trình bậc hai");
        prompt.Length.ShouldBeLessThanOrEqualTo(WhisperPrompts.MaxChars);
    }

    // ---------- SpeechSpans ----------

    private static float[] Ramp(int count) => [.. Enumerable.Range(0, count).Select(i => (float)i)];

    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

    [Fact]
    public void Extract_NoSpans_ReturnsEmpty()
    {
        SpeechSpans.Extract(Ramp(16_000), [], Ms(250)).ShouldBeEmpty();
    }

    [Fact]
    public void Extract_OneSpan_AddsPaddingBothSides()
    {
        var samples = Ramp(32_000); // 2 giây

        var cut = SpeechSpans.Extract(samples, [(Ms(500), Ms(1000))], Ms(100));

        // 0,4 s → 1,1 s = 11 200 mẫu, bắt đầu ở mẫu 6 400.
        cut.Length.ShouldBe(11_200);
        cut[0].ShouldBe(6_400f);
        cut[^1].ShouldBe(17_599f);
    }

    [Fact]
    public void Extract_PaddingClampedToChunkBounds()
    {
        var samples = Ramp(16_000);

        var cut = SpeechSpans.Extract(samples, [(Ms(0), Ms(1000))], Ms(300));

        cut.Length.ShouldBe(16_000);
        cut[0].ShouldBe(0f);
    }

    [Fact]
    public void Extract_OverlappingSpansMerged_GapsDropped_OutOfOrderSorted()
    {
        var samples = Ramp(48_000); // 3 giây

        var cut = SpeechSpans.Extract(
            samples,
            [(Ms(2000), Ms(2500)), (Ms(100), Ms(400)), (Ms(450), Ms(800))],
            Ms(50)
        );

        // Hai đoạn đầu chồng nhau sau đệm ⇒ 0,05–0,85 s (12 800 mẫu); đoạn sau 1,95–2,55 s (9 600 mẫu).
        cut.Length.ShouldBe(12_800 + 9_600);
        cut[0].ShouldBe(800f);
        cut[12_800].ShouldBe(31_200f);
    }

    [Fact]
    public void Extract_EmptyOrInvertedSpanIgnored()
    {
        var cut = SpeechSpans.Extract(Ramp(16_000), [(Ms(900), Ms(100))], TimeSpan.Zero);

        cut.ShouldBeEmpty();
    }

    // ---------- Cấu hình VAD ----------

    private static WhisperSpeechToText Whisper(AiSpeechOptions speech) =>
        new(
            Options.Create(new AiOptions { Speech = speech }),
            new AiSettings { Provider = AiProviderKind.Ollama },
            NullLogger<WhisperSpeechToText>.Instance
        );

    [Fact]
    public void SpeechOptions_Defaults_ForceVietnamese_PromptAndVadOn()
    {
        var options = new AiSpeechOptions();

        options.Language.ShouldBe("vi");
        options.PromptEnabled.ShouldBeTrue();
        options.VadEnabled.ShouldBeTrue();
        options.VadModelPath.ShouldBe("ai/models/ggml-silero-v6.2.0.bin");
        options.VadThreshold.ShouldBe(0.5f);
    }

    [Fact]
    public void VadActive_OnlyWhenEnabledAndModelFileExists()
    {
        var vad = Path.GetTempFileName();
        try
        {
            using var missing = Whisper(
                new AiSpeechOptions
                {
                    VadModelPath = Path.Combine(Path.GetTempPath(), "khong-co-vad.bin"),
                }
            );
            using var off = Whisper(new AiSpeechOptions { VadModelPath = vad, VadEnabled = false });
            using var blank = Whisper(new AiSpeechOptions { VadModelPath = "" });
            using var on = Whisper(new AiSpeechOptions { VadModelPath = vad });

            missing.VadActive.ShouldBeFalse();
            off.VadActive.ShouldBeFalse();
            blank.VadActive.ShouldBeFalse();
            on.VadActive.ShouldBeTrue();
        }
        finally
        {
            File.Delete(vad);
        }
    }
}
