namespace TutorPlatform.Application.Ai.Abstractions;

/// <summary>Một prompt hệ thống nạp từ <c>ai/prompts/*.md</c> (có phiên bản).</summary>
public sealed record AiPrompt(string Id, int Version, string Content)
{
    /// <summary>Nhãn phiên bản, vd. <c>system-tutor@1</c>.</summary>
    public string Label => $"{Id}@{Version}";
}

/// <summary>Thư viện prompt, nạp một lần lúc khởi động (thiếu file ⇒ app dừng).</summary>
public interface IPromptLibrary
{
    /// <summary>Lấy prompt theo id; ném <see cref="KeyNotFoundException"/> nếu không có.</summary>
    AiPrompt Get(string id);
}

/// <summary>Id các prompt bắt buộc phải có.</summary>
public static class PromptIds
{
    public const string SystemTutor = "system-tutor";
    public const string ModeHint = "mode-hint";
    public const string ModeExplain = "mode-explain";
    public const string ModeAnswer = "mode-answer";
    public const string RagContext = "rag-context";
    public const string RagEmpty = "rag-empty";
    public const string Quiz = "quiz";
    public const string Flashcards = "flashcards";
    public const string Summary = "summary";
    public const string StudyPlan = "study-plan";
    public const string TutorMatch = "tutor-match";
    public const string LectureExplain = "lecture-explain";
    public const string HomeworkRead = "homework-read";
    public const string HomeworkHints = "homework-hints";
    public const string HomeworkPlan = "homework-plan";
    public const string HomeworkVerify = "homework-verify";

    public static IReadOnlyList<string> Required { get; } =
    [
        SystemTutor,
        ModeHint,
        ModeExplain,
        ModeAnswer,
        RagContext,
        RagEmpty,
        Quiz,
        Flashcards,
        Summary,
        StudyPlan,
        TutorMatch,
        LectureExplain,
        HomeworkRead,
        HomeworkHints,
        HomeworkPlan,
        HomeworkVerify,
    ];
}
