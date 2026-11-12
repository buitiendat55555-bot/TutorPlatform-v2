using System.Text.Json;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Study;

/// <summary>Độ khó câu hỏi khi sinh quiz.</summary>
public enum StudyDifficulty
{
    Easy = 0,
    Medium = 1,
    Hard = 2,
}

/// <summary>
/// Câu hỏi nhìn từ người xem. <see cref="CorrectIndex"/> và <see cref="Explanation"/> là <c>null</c> với quiz do gia sư chia sẻ
/// cho tới khi người xem nộp bài ít nhất một lần (chống xem đáp án trước khi làm).
/// </summary>
public sealed record QuizQuestionViewDto(
    string Question,
    IReadOnlyList<string> Options,
    int? CorrectIndex,
    string? Explanation,
    int? Citation
);

public sealed record QuizViewDto(IReadOnlyList<QuizQuestionViewDto> Questions);

/// <summary>Một dòng trong danh sách nội dung học tập (không kèm nội dung).</summary>
public sealed record StudyItemSummaryDto(
    Guid Id,
    StudyItemKind Kind,
    string Title,
    Guid? BookingId,
    bool SharedWithBooking,
    bool IsMine,
    int ItemCount,
    string PromptVersion,
    string Model,
    DateTimeOffset CreatedAt
);

/// <summary>Chi tiết nội dung học tập; đúng một trong bốn trường nội dung có giá trị, theo <see cref="Kind"/>.</summary>
public sealed record StudyItemDto(
    Guid Id,
    StudyItemKind Kind,
    string Title,
    Guid? BookingId,
    bool SharedWithBooking,
    bool IsMine,
    IReadOnlyList<Guid> SourceDocumentIds,
    string PromptVersion,
    string Model,
    DateTimeOffset CreatedAt,
    QuizViewDto? Quiz,
    FlashcardDeckDto? Flashcards,
    SummaryDto? Summary,
    StudyPlanDto? StudyPlan,
    QuizAttemptDto? LastAttempt
);

/// <summary>Kết quả chấm một câu: lựa chọn của người làm, đáp án đúng và giải thích.</summary>
public sealed record QuizAnswerResultDto(
    int Chosen,
    int CorrectIndex,
    bool Correct,
    string Explanation
);

/// <summary>Một lần làm quiz đã chấm ở server.</summary>
public sealed record QuizAttemptDto(
    Guid Id,
    Guid StudyItemId,
    int Score,
    int Total,
    IReadOnlyList<int> Answers,
    IReadOnlyList<QuizAnswerResultDto> Results,
    DateTimeOffset CreatedAt
);

/// <summary>Chuyển <see cref="StudyItem"/> sang DTO; nội dung lưu dạng JSON theo schema phiên bản 1.</summary>
public static class StudyItemMapper
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Json);

    public static QuizDto? ReadQuiz(StudyItem item) =>
        item.Kind == StudyItemKind.Quiz
            ? JsonSerializer.Deserialize<QuizDto>(item.Payload, Json)
            : null;

    public static StudyItemSummaryDto ToSummary(StudyItem item, Guid userId) =>
        new(
            item.Id,
            item.Kind,
            item.Title,
            item.BookingId,
            item.SharedWithBooking,
            item.OwnerId == userId,
            Count(item),
            item.PromptVersion,
            item.Model,
            item.CreatedAt
        );

    public static StudyItemDto ToDto(StudyItem item, Guid userId, QuizAttemptDto? lastAttempt)
    {
        var mine = item.OwnerId == userId;
        // Quiz của người khác (gia sư chia sẻ): ẩn đáp án cho tới khi người xem đã nộp bài.
        var reveal = mine || lastAttempt is not null;
        QuizViewDto? quiz = null;
        FlashcardDeckDto? cards = null;
        SummaryDto? summary = null;
        StudyPlanDto? plan = null;
        switch (item.Kind)
        {
            case StudyItemKind.Quiz:
                var q = JsonSerializer.Deserialize<QuizDto>(item.Payload, Json);
                quiz = new QuizViewDto([
                    .. (q?.Questions ?? []).Select(x => new QuizQuestionViewDto(
                        x.Question,
                        x.Options,
                        reveal ? x.CorrectIndex : null,
                        reveal ? x.Explanation : null,
                        x.Citation
                    )),
                ]);
                break;
            case StudyItemKind.Flashcards:
                cards = JsonSerializer.Deserialize<FlashcardDeckDto>(item.Payload, Json);
                break;
            case StudyItemKind.Summary:
                summary = JsonSerializer.Deserialize<SummaryDto>(item.Payload, Json);
                break;
            case StudyItemKind.StudyPlan:
                plan = JsonSerializer.Deserialize<StudyPlanDto>(item.Payload, Json);
                break;
        }

        return new StudyItemDto(
            item.Id,
            item.Kind,
            item.Title,
            item.BookingId,
            item.SharedWithBooking,
            mine,
            item.SourceDocumentIds,
            item.PromptVersion,
            item.Model,
            item.CreatedAt,
            quiz,
            cards,
            summary,
            plan,
            lastAttempt
        );
    }

    /// <summary>Số câu hỏi / thẻ / ý chính / tuần — để hiện trong danh sách.</summary>
    public static int Count(StudyItem item)
    {
        try
        {
            using var document = JsonDocument.Parse(item.Payload);
            var name = item.Kind switch
            {
                StudyItemKind.Quiz => "questions",
                StudyItemKind.Flashcards => "cards",
                StudyItemKind.Summary => "keyPoints",
                _ => "weeks",
            };
            return
                document.RootElement.TryGetProperty(name, out var list)
                && list.ValueKind == JsonValueKind.Array
                ? list.GetArrayLength()
                : 0;
        }
        catch (JsonException)
        {
            return 0;
        }
    }

    /// <summary>Chấm một lần làm: <paramref name="answers"/> có đúng một phần tử mỗi câu (-1 = bỏ trống).</summary>
    public static QuizAttemptDto Grade(
        Guid attemptId,
        Guid studyItemId,
        QuizDto quiz,
        IReadOnlyList<int> answers,
        DateTimeOffset createdAt
    )
    {
        var results = quiz
            .Questions.Select(
                (question, i) =>
                    new QuizAnswerResultDto(
                        answers[i],
                        question.CorrectIndex,
                        answers[i] == question.CorrectIndex,
                        question.Explanation
                    )
            )
            .ToList();
        return new QuizAttemptDto(
            attemptId,
            studyItemId,
            results.Count(r => r.Correct),
            results.Count,
            answers,
            results,
            createdAt
        );
    }
}
