using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Speech;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Speech;

namespace TutorPlatform.AiEvalTests;

/// <summary>Một câu đo WER: tệp WAV (tương đối với thư mục của bộ) và câu chuẩn; <c>Text</c> rỗng = chỉ có tiếng ồn.</summary>
public sealed record WerCase(string Id, string File, string Text, bool Noise = false);

/// <summary>Một cấu hình đem so: model, câu mồi, VAD.</summary>
public sealed record WerConfig(string Name, string ModelFile, bool Prompt, bool Vad);

/// <summary>Kết quả một câu với một cấu hình.</summary>
public sealed record WerCaseResult(
    string Config,
    string Set,
    string Id,
    string Reference,
    string Hypothesis,
    int RefWords,
    int Edits,
    int EditsMathTerms,
    double AudioSeconds,
    double ProcessSeconds
);

/// <summary>Tổng hợp theo (cấu hình, bộ).</summary>
public sealed record WerSummary(
    string Config,
    string Set,
    int Cases,
    int RefWords,
    double Wer,
    double WerMathTerms,
    double RealTimeFactor,
    double MedianSecondsPerClip,
    int NoiseOnlyWords
);

/// <summary>
/// Đo tỉ lệ lỗi từ (WER) của Whisper trước/sau Đợt 15 trên ĐÚNG đường production (<see cref="WhisperSpeechToText"/>, PCM16).
/// Hai bộ âm thanh (đều trong <c>ai/models/wer-audio</c>, gitignore — không commit giọng nói):
/// <list type="bullet">
/// <item><c>fleurs/</c>: giọng người thật đọc câu Wikipedia (FLEURS vi_vn, CC BY 4.0) — <c>ai/scripts/tai-fleurs-vi.sh</c>.</item>
/// <item><c>toan/</c>: lời giảng Toán do nhóm tự ghi theo kịch bản <c>ai/eval/speech-wer.jsonl</c> (tệp thiếu thì bỏ qua).</item>
/// </list>
/// Cấu hình: <c>base-truoc</c> (như trước Đợt 15: chỉ ép tiếng Việt), <c>base-prompt</c>, <c>base-sau</c> (câu mồi + VAD, dùng
/// cho <c>--fast</c>), <c>turbo-truoc</c>, <c>turbo-sau</c> (large-v3-turbo q5_0 + câu mồi + VAD). Model thiếu thì bỏ cấu hình đó.
/// Lọc cấu hình bằng <c>EVAL_WER_CONFIGS=base-truoc,base-sau</c>. Ghi <c>ai/eval/results/speech-wer-&lt;ngày&gt;[-tag].json</c>.
/// Không chặn theo ngưỡng: đây là phép đo để ghi báo cáo.
/// </summary>
[Trait("Category", "AI")]
public sealed class SpeechWerEvalTests(ITestOutputHelper output)
{
    private static readonly WerConfig[] AllConfigs =
    [
        new("base-truoc", "ggml-base.bin", Prompt: false, Vad: false),
        new("base-prompt", "ggml-base.bin", Prompt: true, Vad: false),
        new("base-sau", "ggml-base.bin", Prompt: true, Vad: true),
        new("turbo-truoc", "ggml-large-v3-turbo-q5_0.bin", Prompt: false, Vad: false),
        new("turbo-sau", "ggml-large-v3-turbo-q5_0.bin", Prompt: true, Vad: true),
    ];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static string ModelsDirectory =>
        Environment.GetEnvironmentVariable("AI__Speech__ModelPath") is { Length: > 0 } custom
            ? Path.GetDirectoryName(custom)!
            : Path.Combine(EvalData.AiDirectory, "models");

    private static List<(string Set, string Directory, WerCase Case)> LoadCases()
    {
        var audio = Path.Combine(ModelsDirectory, "wer-audio");
        var cases = new List<(string, string, WerCase)>();
        var fleurs = Path.Combine(audio, "fleurs");
        var fleursList = Path.Combine(fleurs, "cases.jsonl");
        if (File.Exists(fleursList))
        {
            foreach (var line in File.ReadLines(fleursList).Where(l => l.Trim().Length > 0))
            {
                cases.Add(("fleurs", fleurs, JsonSerializer.Deserialize<WerCase>(line, Json)!));
            }
        }

        var toan = Path.Combine(audio, "toan");
        foreach (var c in EvalData.Load<WerCase>("speech-wer.jsonl"))
        {
            if (File.Exists(Path.Combine(toan, c.File)))
            {
                cases.Add(("toan", toan, c));
            }
        }

        return cases;
    }

    private static WhisperSpeechToText Engine(WerConfig config) =>
        new(
            Options.Create(
                new AiOptions
                {
                    Speech = new AiSpeechOptions
                    {
                        ModelPath = Path.Combine(ModelsDirectory, config.ModelFile),
                        VadModelPath = Path.Combine(ModelsDirectory, "ggml-silero-v6.2.0.bin"),
                        VadEnabled = config.Vad,
                        PromptEnabled = config.Prompt,
                        Language = "vi",
                        TimeoutSeconds = 600,
                        Threads = int.TryParse(
                            Environment.GetEnvironmentVariable("AI__Speech__Threads"),
                            out var threads
                        )
                            ? threads
                            : 0,
                    },
                }
            ),
            new AiSettings { Provider = AiProviderKind.Ollama },
            NullLogger<WhisperSpeechToText>.Instance
        );

    [AiFact]
    public async Task Wer_BeforeAndAfter_PerConfig()
    {
        var cases = LoadCases();
        if (cases.Count == 0)
        {
            Assert.Skip(
                "Chưa có âm thanh đo WER: chạy ai/scripts/tai-fleurs-vi.sh hoặc ghi âm theo ai/eval/speech-wer.jsonl."
            );
        }

        var filter = Environment
            .GetEnvironmentVariable("EVAL_WER_CONFIGS")
            ?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var configs = AllConfigs
            .Where(c => filter is null || filter.Contains(c.Name))
            .Where(c => File.Exists(Path.Combine(ModelsDirectory, c.ModelFile)))
            .ToList();
        configs.ShouldNotBeEmpty("Thiếu model Whisper trong " + ModelsDirectory);

        // Đọc âm thanh một lần; prompt như buổi Toán thật (WhisperPrompts.ForLecture("Toán")).
        var prompt = WhisperPrompts.ForLecture("Toán");
        var audio = cases
            .Select(c =>
                (
                    c.Set,
                    c.Case,
                    Audio: WerAudio.ReadPcm16(
                        File.ReadAllBytes(Path.Combine(c.Directory, c.Case.File))
                    )
                )
            )
            .ToList();
        var results = new List<WerCaseResult>();
        foreach (var config in configs)
        {
            using var engine = Engine(config);
            // Nạp model trước (không tính vào thời gian chép).
            (
                await engine.TranscribeAsync(audio[0].Audio.Pcm16, null, CancellationToken.None)
            ).IsSuccess.ShouldBeTrue($"{config.Name}: không nạp được model ({engine.LoadFailure})");
            if (config.Vad)
            {
                engine.VadActive.ShouldBeTrue(
                    $"{config.Name}: thiếu ggml-silero-v6.2.0.bin (pull-whisper --vad)"
                );
            }

            foreach (var (set, c, (pcm, seconds)) in audio)
            {
                var watch = Stopwatch.StartNew();
                var text = await engine.TranscribeAsync(
                    pcm,
                    config.Prompt ? prompt : null,
                    CancellationToken.None
                );
                watch.Stop();
                text.IsSuccess.ShouldBeTrue($"{config.Name}/{c.Id}: {text.Error?.Code}");
                var reference = WordErrorRate.Tokenize(c.Text);
                var hypothesis = WordErrorRate.Tokenize(text.Value);
                results.Add(
                    new WerCaseResult(
                        config.Name,
                        set,
                        c.Id,
                        c.Text,
                        text.Value,
                        reference.Count,
                        WordErrorRate.Edits(reference, hypothesis),
                        WordErrorRate.Edits(
                            WordErrorRate.Tokenize(c.Text, mathTerms: true),
                            WordErrorRate.Tokenize(text.Value, mathTerms: true)
                        ),
                        seconds,
                        watch.Elapsed.TotalSeconds
                    )
                );
                output.WriteLine(
                    $"[{config.Name}] {c.Id} ({watch.Elapsed.TotalSeconds:0.0}s): {text.Value}"
                );
            }
        }

        var summaries = Summarize(results);
        var table = ToTable(summaries);
        output.WriteLine(table);
        Console.WriteLine(table);
        await WriteAsync(summaries, results);
        summaries.ShouldNotBeEmpty();
    }

    public static List<WerSummary> Summarize(IEnumerable<WerCaseResult> results) =>
        [
            .. results
                .GroupBy(r => (r.Config, r.Set))
                .Select(g =>
                {
                    var speech = g.Where(r => r.RefWords > 0).ToList();
                    var refWords = speech.Sum(r => r.RefWords);
                    var times = g.Select(r => r.ProcessSeconds).Order().ToList();
                    return new WerSummary(
                        g.Key.Config,
                        g.Key.Set,
                        g.Count(),
                        refWords,
                        refWords == 0 ? 0 : (double)speech.Sum(r => r.Edits) / refWords,
                        refWords == 0 ? 0 : (double)speech.Sum(r => r.EditsMathTerms) / refWords,
                        g.Sum(r => r.ProcessSeconds) / g.Sum(r => r.AudioSeconds),
                        times[times.Count / 2],
                        g.Where(r => r.RefWords == 0)
                            .Sum(r => WordErrorRate.Tokenize(r.Hypothesis).Count)
                    );
                }),
        ];

    public static string ToTable(IEnumerable<WerSummary> summaries)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "| Cấu hình | Bộ | Câu | Từ chuẩn | WER | WER (chuẩn hoá toán) | Hệ số thời gian thực | Trung vị giây/khúc | Từ bịa trên ồn |"
        );
        builder.AppendLine("|---|---|---|---|---|---|---|---|---|");
        foreach (var s in summaries)
        {
            builder.AppendLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"| {s.Config} | {s.Set} | {s.Cases} | {s.RefWords} | {s.Wer:P1} | {s.WerMathTerms:P1} | {s.RealTimeFactor:0.00} | {s.MedianSecondsPerClip:0.0} | {s.NoiseOnlyWords} |"
                )
            );
        }

        return builder.ToString();
    }

    private static async Task WriteAsync(List<WerSummary> summaries, List<WerCaseResult> results)
    {
        var directory = Path.Combine(EvalData.EvalDirectory, "results");
        Directory.CreateDirectory(directory);
        var tag = Environment.GetEnvironmentVariable("EVAL_TAG");
        var name =
            $"speech-wer-{DateTime.UtcNow:yyyy-MM-dd}{(string.IsNullOrWhiteSpace(tag) ? "" : "-" + tag)}.json";
        await File.WriteAllTextAsync(
            Path.Combine(directory, name),
            JsonSerializer.Serialize(
                new
                {
                    Date = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                    Prompt = WhisperPrompts.ForLecture("Toán"),
                    Threads = Environment.GetEnvironmentVariable("AI__Speech__Threads")
                        ?? "mặc định",
                    Summaries = summaries,
                    Cases = results,
                },
                Json
            )
        );
    }
}
