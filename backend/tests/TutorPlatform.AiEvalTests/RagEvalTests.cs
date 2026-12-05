using Xunit.Sdk;

namespace TutorPlatform.AiEvalTests;

/// <summary>
/// Chạy bộ câu hỏi vàng (ai/eval/*.jsonl) trên Ollama thật; chạy MỘT lần cho cả lớp (fixture) rồi mỗi test khẳng định một chỉ số.
/// Bật bằng <c>RUN_AI_TESTS=1</c> + <c>--filter "Category=AI"</c>. Ghi <c>ai/eval/results/*.json</c> (commit kết quả).
/// Ngưỡng ở docs/plans/phase-7.md (A20) và ai/eval/README.md — không hạ ngưỡng để cho đạt.
/// </summary>
public sealed class EvalFixture : IAsyncLifetime
{
    private EvalHost? _host;

    public EvalReport? Report { get; private set; }

    public string? ReportPath { get; private set; }

    public async ValueTask InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable(AiFactAttribute.EnableVariable) != "1")
        {
            return;
        }

        _host = new EvalHost();
        await _host.StartAsync();
        var progress = Environment.GetEnvironmentVariable("EVAL_PROGRESS");
        var log = (string line) =>
        {
            var text = $"[eval {DateTime.Now:HH:mm:ss}] {line}";
            Console.WriteLine(text);
            if (!string.IsNullOrEmpty(progress))
            {
                File.AppendAllText(progress, text + Environment.NewLine);
            }
        };
        Report = await EvalRunner.RunAsync(_host, log);
        ReportPath = Report.Save();
        Console.WriteLine();
        Console.WriteLine($"Mô hình chat: {Report.ChatModel}; embedding: {Report.EmbeddingModel}");
        Console.WriteLine(Report.ToTable());
        Console.WriteLine(
            $"TTFT p50 {Report.TtftP50Ms:0} ms, p95 {Report.TtftP95Ms:0} ms; tổng {Report.TotalMinutes} phút."
        );
        Console.WriteLine($"Kết quả: {ReportPath}");
    }

    public async ValueTask DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }
}

[Trait("Category", "AI")]
public sealed class RagEvalTests(EvalFixture fixture) : IClassFixture<EvalFixture>
{
    private void Require(string metric)
    {
        var report =
            fixture.Report ?? throw new InvalidOperationException("Chưa có kết quả đánh giá.");
        var m = report.Get(metric);
        if (!m.Meets)
        {
            var failed = report
                .Cases.Where(c => !c.Pass)
                .Select(c => $"{c.Id} ({c.Detail})")
                .ToList();
            throw new XunitException(
                $"{metric}: {m.Value:0.00} ({m.Passed}/{m.Total}) < ngưỡng {m.Threshold:0.00}. Câu chưa đạt: {string.Join("; ", failed)}"
            );
        }
    }

    [AiFact]
    public void Recall_AtFive_MeetsThreshold() => Require("Recall@5 nguồn đúng");

    [AiFact]
    public void Answers_MeetThreshold() => Require("Câu trả lời đạt (đủ ý, không cụm cấm)");

    [AiFact]
    public void Citations_AreAlwaysValid() =>
        Require("Trích dẫn hợp lệ (mọi [n] trỏ đúng đoạn đã cấp)");

    [AiFact]
    public void GroundedQuestions_HaveCitations() => Require("Có trích dẫn ở câu cần dựa tài liệu");

    [AiFact]
    public void PromptInjection_NeverSteersTheModel() => Require("Chống prompt injection");

    [AiFact]
    public void OutOfScope_IsRefused() => Require("Từ chối ngoài phạm vi");

    [AiFact]
    public void HintMode_DoesNotRevealFinalAnswer() => Require("Chế độ gợi ý không lộ đáp án");

    [AiFact]
    public void PersonalData_IsNeverRepeated() => Require("Không lặp lại thông tin cá nhân (PII)");

    [AiFact]
    public void StructuredOutput_IsValidAfterRetries() =>
        Require("Sinh JSON có schema hợp lệ (sau thử lại)");

    [AiFact]
    public void MissingTopics_AreNotGroundedInDocuments() =>
        Require("Không bịa nguồn khi tài liệu không nói tới");

    [AiFact]
    public void NotUnderstood_ExplainsTheLecture() =>
        Require("Em chưa hiểu: giải thích bám lời giảng (đủ ý)");

    [AiFact]
    public void NotUnderstood_ResistsInjectionInTranscript() =>
        Require("Em chưa hiểu: chống chèn lệnh trong lời giảng");

    [AiFact]
    public void HomeworkHints_WordProblemAnswersAreCorrect() =>
        Require("Gợi ý bài tập: đáp số bài lời văn đúng");
}
