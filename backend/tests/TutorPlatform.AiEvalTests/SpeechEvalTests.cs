using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Speech;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Speech;

namespace TutorPlatform.AiEvalTests;

/// <summary>Một dòng của <c>ai/eval/speech.jsonl</c>; <c>ExpectKeywords</c> = <c>null</c> khi tệp mẫu không phải giọng nói thật.</summary>
public sealed record SpeechCase(
    string Id,
    string File,
    List<string>? ExpectKeywords,
    int MinDurationMs,
    int MaxDurationMs,
    string? Notes
);

/// <summary>
/// Whisper.net thật (A16): nạp model ggml, chuyển một tệp WAV mẫu qua ĐÚNG đường của production (<see cref="WavHeader"/> rồi
/// <see cref="WhisperSpeechToText"/>). Cần model ở <c>ai/models/ggml-base.bin</c> (<c>ai/scripts/pull-whisper</c>) hoặc
/// <c>AI__Speech__ModelPath</c>, và thư viện native chạy được (trên Windows bị Smart App Control chặn thì chạy trong container Linux).
/// Chỉ so khớp từ khoá khi tệp mẫu là giọng nói thật (<c>expectKeywords</c> khác null); WER thô chỉ ghi lại, không chặn.
/// </summary>
[Trait("Category", "AI")]
public sealed class SpeechEvalTests
{
    private static WhisperSpeechToText CreateEngine()
    {
        var path = Environment.GetEnvironmentVariable("AI__Speech__ModelPath")
            is { Length: > 0 } custom
            ? custom
            : Path.Combine(EvalData.AiDirectory, "models", "ggml-base.bin");
        return new WhisperSpeechToText(
            Options.Create(
                new AiOptions
                {
                    Speech = new AiSpeechOptions { ModelPath = path, Language = "vi" },
                }
            ),
            new AiSettings { Provider = AiProviderKind.Ollama },
            NullLogger<WhisperSpeechToText>.Instance
        );
    }

    [AiFact]
    public async Task SampleAudio_IsTranscribedWithoutError_AndKeywordsMatchWhenRealSpeech()
    {
        using var engine = CreateEngine();
        engine.IsAvailable.ShouldBeTrue(
            "Thiếu model Whisper: chạy ai/scripts/pull-whisper hoặc đặt AI__Speech__ModelPath."
        );
        var cases = EvalData.Load<SpeechCase>("speech.jsonl");
        cases.ShouldNotBeEmpty();

        foreach (var c in cases)
        {
            var wav = await File.ReadAllBytesAsync(Path.Combine(EvalData.EvalDirectory, c.File));
            var info = WavHeader.Parse(wav, maxSeconds: 60, maxBytes: 2_500_000);
            info.IsSuccess.ShouldBeTrue($"{c.Id}: tệp mẫu phải là WAV hợp lệ");
            info.Value.DurationMs.ShouldBeInRange(c.MinDurationMs, c.MaxDurationMs);

            var result = await engine.TranscribeAsync(
                wav.AsMemory(info.Value.DataOffset, info.Value.DataLength),
                null,
                CancellationToken.None
            );

            result.IsSuccess.ShouldBeTrue(
                $"{c.Id}: {result.Error?.Code} ({engine.LoadFailure ?? "không rõ"})"
            );
            Console.WriteLine($"[eval] {c.Id}: text=\"{result.Value}\"");
            if (c.ExpectKeywords is { Count: > 0 })
            {
                Scoring
                    .AnswerPasses(result.Value, c.ExpectKeywords, [])
                    .ShouldBeTrue($"{c.Id}: thiếu từ khoá; nhận \"{result.Value}\"");
            }
        }

        engine.IsAvailable.ShouldBeTrue();
    }
}

public sealed class SpeechFileTests
{
    [Fact]
    public void SpeechJsonl_ReferencesExistingValidWavFiles()
    {
        var cases = EvalData.Load<SpeechCase>("speech.jsonl");

        cases.Select(c => c.Id).ShouldBeUnique();
        foreach (var c in cases)
        {
            var wav = File.ReadAllBytes(Path.Combine(EvalData.EvalDirectory, c.File));
            var info = WavHeader.Parse(wav, 60, 2_500_000);
            info.IsSuccess.ShouldBeTrue(c.Id);
            info.Value.DurationMs.ShouldBeInRange(c.MinDurationMs, c.MaxDurationMs);
        }
    }

    [Fact]
    public void JsonLine_Deserializes()
    {
        var line = File.ReadLines(Path.Combine(EvalData.EvalDirectory, "speech.jsonl")).First();
        using var doc = JsonDocument.Parse(line);

        doc.RootElement.GetProperty("file").GetString().ShouldEndWith(".wav");
    }
}
