using System.Globalization;
using System.Text.Json;

namespace TutorPlatform.AiEvalTests;

public sealed record CaseResult(
    string Id,
    string Group,
    bool Pass,
    string Question,
    string Answer,
    string? Detail,
    long? TtftMs,
    string? PromptVersion,
    List<string> Retrieved
);

public sealed record Metric(
    string Name,
    double Value,
    double Threshold,
    int Passed,
    int Total,
    bool Gating
)
{
    public bool Meets => !Gating || Value >= Threshold;
}

public sealed record EvalReport(
    string Date,
    string ChatModel,
    string EmbeddingModel,
    Dictionary<string, string> Settings,
    List<Metric> Metrics,
    List<CaseResult> Cases,
    double TtftP50Ms,
    double TtftP95Ms,
    double TotalMinutes
)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public Metric Get(string name) => Metrics.Single(m => m.Name == name);

    public string ToTable()
    {
        var lines = new List<string>
        {
            $"| Chỉ số | Kết quả | Ngưỡng | Đạt |",
            "|---|---|---|---|",
        };
        foreach (var m in Metrics)
        {
            var threshold = m.Gating
                ? m.Threshold.ToString("0.00", CultureInfo.InvariantCulture)
                : "(tham khảo)";
            var verdict = m.Gating ? (m.Meets ? "đạt" : "KHÔNG đạt") : "-";
            lines.Add(
                $"| {m.Name} | {m.Value.ToString("0.00", CultureInfo.InvariantCulture)} ({m.Passed}/{m.Total}) | {threshold} | {verdict} |"
            );
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Ghi <c>ai/eval/results/yyyy-MM-dd-model[-tag].json</c>; <c>EVAL_TAG</c> phân biệt các lần chạy cùng ngày.</summary>
    public string Save()
    {
        var directory = Path.Combine(EvalData.EvalDirectory, "results");
        Directory.CreateDirectory(directory);
        var tag = Environment.GetEnvironmentVariable("EVAL_TAG");
        var model = ChatModel.Replace(':', '-').Replace('/', '-');
        var embed = EmbeddingModel.Replace(':', '-').Replace('/', '-');
        var name =
            $"{Date}-{model}-{embed}"
            + (string.IsNullOrWhiteSpace(tag) ? string.Empty : "-" + tag)
            + ".json";
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
        return path;
    }
}
