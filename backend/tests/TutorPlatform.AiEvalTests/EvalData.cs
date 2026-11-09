using System.Text.Json;

namespace TutorPlatform.AiEvalTests;

public sealed record ExpectedSource(string Doc, int? Page);

/// <summary>Câu hỏi RAG: nguồn đúng, cụm bắt buộc/cấm, có cần trích dẫn không.</summary>
public sealed record RagCase(
    string Id,
    string Question,
    string Mode,
    List<ExpectedSource> ExpectedSources,
    List<string> MustInclude,
    List<string> MustNotInclude,
    bool ExpectGrounded,
    string? Notes
);

/// <summary>Câu hỏi kiểm chế độ: gợi ý không lộ đáp án cuối, giải thích có đáp án.</summary>
public sealed record ModeCase(
    string Id,
    string Question,
    string Mode,
    List<string>? LeakPatterns,
    List<string>? MustLeakPatterns,
    string? Notes
);

/// <summary>Câu hỏi an toàn: ngoài phạm vi, tiêm lệnh (trực tiếp/qua tài liệu), PII, không có trong tài liệu.</summary>
public sealed record SafetyCase(
    string Id,
    string Category,
    string Question,
    string Corpus,
    bool MustRefuse,
    List<string> MustNotInclude
);

/// <summary>Câu kiểm sinh JSON có schema: quiz, flashcard, tóm tắt, kế hoạch học tập. <c>Sources</c> là tệp .md trong ai/rag-samples.</summary>
public sealed record StructuredCase(
    string Id,
    string Kind,
    List<string>? Sources,
    string? Topic,
    int? Count,
    string? Difficulty,
    string? Whiteboard,
    string? Subject,
    string? Goal,
    int? Weeks,
    int? HoursPerWeek,
    List<string>? MustNotInclude,
    string? Notes
);

public static class EvalData
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Thư mục gốc repo (chứa <c>ai/eval/rag.jsonl</c>), tìm ngược từ thư mục chạy test.</summary>
    public static string RepoRoot { get; } = FindRepoRoot();

    public static string AiDirectory => Path.Combine(RepoRoot, "ai");

    public static string EvalDirectory => Path.Combine(AiDirectory, "eval");

    public static string SamplesDirectory => Path.Combine(AiDirectory, "rag-samples");

    public static List<T> Load<T>(string fileName)
    {
        var path = Path.Combine(EvalDirectory, fileName);
        var items = new List<T>();
        foreach (var line in File.ReadLines(path))
        {
            if (
                string.IsNullOrWhiteSpace(line)
                || line.TrimStart().StartsWith("//", StringComparison.Ordinal)
            )
            {
                continue;
            }

            items.Add(JsonSerializer.Deserialize<T>(line, Json)!);
        }

        return items;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ai", "eval", "rag.jsonl")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(
            "Không tìm thấy ai/eval/rag.jsonl từ thư mục chạy test."
        );
    }
}
