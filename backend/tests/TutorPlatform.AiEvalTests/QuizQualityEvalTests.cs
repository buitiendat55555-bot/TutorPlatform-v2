using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Ai.Text;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.AiEvalTests;

/// <summary>
/// Đợt 20: đo tỉ lệ câu kiểm tra nhanh bị lỗi (cụt, trùng, thiếu đáp án đúng — <see cref="QuizQuality"/>) trên
/// <c>QUIZ_RUNS</c> lượt sinh (mặc định 20) từ lời giảng mẫu, ĐÚNG đường đi của kiểm tra nhanh trong lớp (3 câu, mức trung bình, khối
/// "Lời giảng của gia sư", 3 lời giảng ở <c>ai/eval/live-quiz.jsonl</c> xoay vòng). <c>QUIZ_QUALITY_MODE=before</c> dựng lại spec cũ (chỉ schema + luật Δ, không kiểm chất lượng) để so
/// sánh; mặc định <c>after</c> dùng <see cref="StudyJobs.QuizSpec"/> hiện tại. Chạy:
/// <c>AI__ChatModel=qwen2.5:3b-instruct AI__Temperature=0.3 EVAL_FILTER="FullyQualifiedName~QuizQuality" backend/scripts/eval-in-docker.sh</c>.
/// Ghi <c>ai/eval/results/quiz-quality-{mode}-*.json</c>.
/// </summary>
public sealed class QuizQualityEvalTests
{
    private const string LectureTitle = "Lời giảng của gia sư (chép tự động)";

    private static readonly JsonSerializerOptions ReportJson = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public sealed record Run(
        int No,
        string Case,
        bool Ok,
        int Attempts,
        long Ms,
        int DefectiveQuestions,
        int LabeledQuestions,
        List<string> Defects,
        List<string> Questions,
        string? LastRejected = null,
        List<string>? LastRejectedErrors = null
    );

    [AiFact]
    [Trait("Category", "AI")]
    public async Task LiveQuiz_DefectRate()
    {
        var mode = Environment.GetEnvironmentVariable("QUIZ_QUALITY_MODE") ?? "after";
        var runs = int.TryParse(Environment.GetEnvironmentVariable("QUIZ_RUNS"), out var n)
            ? n
            : 20;
        var transcripts = EvalData.Load<LectureCase>("live-quiz.jsonl");
        Assert.Equal(4, transcripts.Count);

        await using var host = new EvalHost();
        await host.StartAsync();
        await host.ReadModelNamesAsync();
        await using var scope = host.CreateScope();
        var generator = scope.ServiceProvider.GetRequiredService<StructuredGenerator>();
        var prompts = scope.ServiceProvider.GetRequiredService<IPromptLibrary>();
        var count = LiveQuizRules.QuestionCount;

        var results = new List<Run>();
        for (var i = 0; i < runs; i++)
        {
            var c = transcripts[i % transcripts.Count];
            var transcript = MathTerms.Normalize(c.Transcript);
            var sources = new StudySources([
                new StudySourceBlock(1, null, LectureTitle, null, transcript, false),
            ]);
            var spec =
                mode == "before"
                    ? new StructuredSpec<QuizDto>(
                        StudySchemas.QuizName,
                        "Bộ câu hỏi trắc nghiệm 4 lựa chọn",
                        StudySchemas.Quiz,
                        MathFacts.With(
                            StructuredValidation.FromValidator(
                                new QuizDtoValidator(
                                    1,
                                    StudyLimits.MinAccepted(count),
                                    count + StudyLimits.CountSlack
                                )
                            ),
                            MathFacts.Quiz
                        ),
                        Repair: StudyRepair.Quiz
                    )
                    : StudyJobs.QuizSpec(1, count);
            var watch = Stopwatch.StartNew();
            var result = await generator.GenerateAsync(
                [
                    new ChatMessage(ChatRole.System, prompts.Get(PromptIds.Quiz).Content),
                    new ChatMessage(
                        ChatRole.User,
                        StudyJobs.QuizMessage(sources, string.Empty, count, StudyDifficulty.Medium)
                    ),
                ],
                spec,
                CancellationToken.None
            );
            var run = result.IsSuccess
                ? Score(i + 1, c.Id, result.Value, watch.ElapsedMilliseconds, count)
                : new Run(
                    i + 1,
                    c.Id,
                    false,
                    StructuredGenerator.MaxRetries + 1,
                    watch.ElapsedMilliseconds,
                    0,
                    0,
                    [.. generator.LastErrors],
                    []
                );
            if (run.Attempts > 1 || !run.Ok)
            {
                // Để soát luật bắt nhầm: đầu ra bị từ chối gần nhất và lỗi của nó.
                run = run with
                {
                    LastRejected =
                        generator.LastRejectedText.Length <= 3000
                            ? generator.LastRejectedText
                            : generator.LastRejectedText[..3000],
                    LastRejectedErrors = [.. generator.LastErrors],
                };
            }

            results.Add(run);
            Console.WriteLine(
                $"[quiz-quality {mode}] {run.No}/{runs} {run.Case}: ok={run.Ok} lanThu={run.Attempts} ms={run.Ms} loi={run.DefectiveQuestions}"
            );
        }

        var ok = results.Where(r => r.Ok).ToList();
        var questions = ok.Sum(r => r.Questions.Count);
        var defective = ok.Sum(r => r.DefectiveQuestions);
        var summary = new
        {
            mode,
            chatModel = host.ChatModel,
            prompt = prompts.Get(PromptIds.Quiz).Label,
            runs,
            succeeded = ok.Count,
            failed = runs - ok.Count,
            questions,
            defectiveQuestions = defective,
            defectiveRate = questions == 0 ? 0 : Math.Round((double)defective / questions, 3),
            runsWithDefect = ok.Count(r => r.DefectiveQuestions > 0),
            labeledQuestions = ok.Sum(r => r.LabeledQuestions),
            regenerated = ok.Count(r => r.Attempts > 1),
            medianMs = Median(ok.Select(r => r.Ms).ToList()),
            results,
        };
        var dir = Path.Combine(EvalData.EvalDirectory, "results");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"quiz-quality-{mode}-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(summary, ReportJson));
        Console.WriteLine(
            $"[quiz-quality {mode}] đạt {ok.Count}/{runs}; câu lỗi {defective}/{questions}; lượt có lỗi {summary.runsWithDefect}; sinh lại {summary.regenerated}; trung vị {summary.medianMs} ms → {path}"
        );
        if (Environment.GetEnvironmentVariable("EVAL_PROGRESS") is { Length: > 0 } progress)
        {
            File.Copy(
                path,
                Path.Combine(Path.GetDirectoryName(progress)!, Path.GetFileName(path)),
                true
            );
        }

        // Spec mới: câu đã nhận không được còn lỗi chất lượng (lỗi thì đã bị sinh lại hoặc từ chối).
        if (mode != "before")
        {
            Assert.Equal(0, defective + summary.labeledQuestions);
        }
    }

    private static Run Score(int no, string id, StructuredResult<QuizDto> value, long ms, int count)
    {
        // Như kiểm tra nhanh thật: chỉ lấy `count` câu đầu.
        var quiz = new QuizDto([.. value.Value.Questions.Take(count)]);
        var defects = QuizQuality.Check(quiz).ToList();
        // Câu lỗi = cụt, trùng, thiếu/sai đáp án đúng (yêu cầu Đợt 20). Nhãn "{A}" trong lựa chọn đếm riêng (lỗi trình bày, sửa
        // được không cần gọi model).
        int Questions(Func<string, bool> kind) =>
            defects
                .Where(kind)
                .Select(d => d[..Math.Max(0, d.IndexOf(']', StringComparison.Ordinal))])
                .Distinct(StringComparer.Ordinal)
                .Count();
        var defective = Questions(d => !d.Contains("nhãn A/B/C/D", StringComparison.Ordinal));
        var labeled = Questions(d => d.Contains("nhãn A/B/C/D", StringComparison.Ordinal));
        return new Run(
            no,
            id,
            true,
            value.Attempts,
            ms,
            defective,
            labeled,
            defects,
            [
                .. quiz.Questions.Select(q =>
                    $"{q.Question} || {string.Join(" | ", q.Options)} || đúng={q.CorrectIndex}"
                ),
            ]
        );
    }

    private static long Median(List<long> values)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        values.Sort();
        return values[values.Count / 2];
    }
}
