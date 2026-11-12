using System.Text.Json;

namespace TutorPlatform.Application.Ai.Study.Schemas;

/// <summary>Một câu trắc nghiệm: đúng 4 lựa chọn khác nhau, <see cref="CorrectIndex"/> 0 đến 3.</summary>
/// <param name="Citation">Số thứ tự đoạn nguồn (thẻ <c>tai_lieu so=</c>) mà câu hỏi dựa vào; <c>null</c> nếu không dựa nguồn.</param>
public sealed record QuizQuestionDto(
    string Question,
    IReadOnlyList<string> Options,
    int CorrectIndex,
    string Explanation,
    int? Citation = null
);

public sealed record QuizDto(IReadOnlyList<QuizQuestionDto> Questions);

public sealed record FlashcardDto(string Front, string Back, int? Citation = null);

public sealed record FlashcardDeckDto(IReadOnlyList<FlashcardDto> Cards);

public sealed record SummaryTermDto(string Term, string Meaning);

public sealed record SummaryDto(
    IReadOnlyList<string> KeyPoints,
    IReadOnlyList<SummaryTermDto> Terms,
    IReadOnlyList<string> Homework,
    IReadOnlyList<int> Citations
);

public sealed record StudyPlanTaskDto(string Title, int Minutes, string Kind);

public sealed record StudyPlanWeekDto(
    int Week,
    string Focus,
    IReadOnlyList<StudyPlanTaskDto> Tasks
);

public sealed record StudyPlanDto(
    IReadOnlyList<StudyPlanWeekDto> Weeks,
    IReadOnlyList<string> Tips
);

/// <summary>JSON Schema gửi cho Ollama (<c>format</c>) để model bị ép sinh đúng cấu trúc; validator vẫn kiểm lại mọi ràng buộc.</summary>
public static class StudySchemas
{
    public const string QuizName = "quiz";
    public const string FlashcardsName = "flashcards";
    public const string SummaryName = "summary";
    public const string StudyPlanName = "study_plan";

    public static readonly string[] TaskKinds = ["study", "practice", "review", "test"];

    public static JsonElement Quiz { get; } =
        Parse(
            """
            {"type":"object","properties":{"questions":{"type":"array","items":{"type":"object","properties":{
              "question":{"type":"string"},
              "options":{"type":"array","items":{"type":"string"},"minItems":4,"maxItems":4},
              "correctIndex":{"type":"integer","enum":[0,1,2,3]},
              "explanation":{"type":"string"},
              "citation":{"type":"integer"}},
              "required":["question","options","correctIndex","explanation"]}}},
            "required":["questions"]}
            """
        );

    public static JsonElement Flashcards { get; } =
        Parse(
            """
            {"type":"object","properties":{"cards":{"type":"array","items":{"type":"object","properties":{
              "front":{"type":"string"},"back":{"type":"string"},"citation":{"type":"integer"}},
              "required":["front","back"]}}},
            "required":["cards"]}
            """
        );

    public static JsonElement Summary { get; } =
        Parse(
            """
            {"type":"object","properties":{
              "keyPoints":{"type":"array","items":{"type":"string"},"minItems":3,"maxItems":7},
              "terms":{"type":"array","items":{"type":"object","properties":{"term":{"type":"string"},"meaning":{"type":"string"}},"required":["term","meaning"]},"maxItems":10},
              "homework":{"type":"array","items":{"type":"string"},"maxItems":5},
              "citations":{"type":"array","items":{"type":"integer"}}},
            "required":["keyPoints","terms","homework","citations"]}
            """
        );

    public static JsonElement StudyPlan { get; } =
        Parse(
            """
            {"type":"object","properties":{
              "weeks":{"type":"array","items":{"type":"object","properties":{
                "week":{"type":"integer"},"focus":{"type":"string"},
                "tasks":{"type":"array","items":{"type":"object","properties":{
                  "title":{"type":"string"},"minutes":{"type":"integer"},
                  "kind":{"type":"string","enum":["study","practice","review","test"]}},
                  "required":["title","minutes","kind"]},"minItems":1,"maxItems":8}},
                "required":["week","focus","tasks"]},"minItems":1,"maxItems":12},
              "tips":{"type":"array","items":{"type":"string"},"maxItems":5}},
            "required":["weeks","tips"]}
            """
        );

    /// <summary>Quiz không có trường <c>citation</c>: dùng khi không có tài liệu nguồn nên model không thể ghi trích dẫn (ràng buộc bởi schema, không chỉ dặn trong prompt).</summary>
    public static JsonElement QuizNoCitation { get; } = WithoutCitation(Quiz);

    public static JsonElement FlashcardsNoCitation { get; } = WithoutCitation(Flashcards);

    private static JsonElement WithoutCitation(JsonElement schema)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(schema.GetRawText())!;
        var item = node["properties"]!.AsObject().First().Value!["items"]!;
        item["properties"]!.AsObject().Remove("citation");
        return Parse(node.ToJsonString());
    }

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
