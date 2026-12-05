using TutorPlatform.Application.Ai.Study.Schemas;

namespace TutorPlatform.Application.Ai.Study;

/// <summary>
/// Sửa nhẹ đầu ra của model TRƯỚC khi kiểm (Đợt 8): model 3B (chế độ demo nhanh) hay lặp — thẻ trùng mặt trước, câu hỏi có
/// lựa chọn trùng — khiến cả bộ bị loại sau mọi lần thử. Bỏ phần lặp/hỏng; còn đủ số tối thiểu thì bộ được nhận, thiếu thì
/// validator vẫn báo lỗi và model được yêu cầu soạn lại như cũ. Không bịa thêm nội dung. Chịu được trường null (validator báo).
/// </summary>
public static class StudyRepair
{
    private static string Key(string? text) => (text ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Bỏ thẻ trùng mặt trước (giữ thẻ đầu).</summary>
    public static FlashcardDeckDto Flashcards(FlashcardDeckDto deck)
    {
        if (deck.Cards is null)
        {
            return deck;
        }

        var seen = new HashSet<string>();
        return deck with
        {
            Cards = [.. deck.Cards.Where(c => c?.Front is null || seen.Add(Key(c.Front)))],
        };
    }

    /// <summary>Bỏ câu hỏi trùng nội dung và câu có lựa chọn trùng nhau (không đoán được lựa chọn nào đúng ý model).</summary>
    public static QuizDto Quiz(QuizDto quiz)
    {
        if (quiz.Questions is null)
        {
            return quiz;
        }

        var seen = new HashSet<string>();
        return quiz with
        {
            Questions =
            [
                .. quiz.Questions.Where(q =>
                    q?.Question is null
                    || q.Options is null
                    || (
                        q.Options.Select(Key).Distinct().Count() == q.Options.Count
                        && seen.Add(Key(q.Question))
                    )
                ),
            ],
        };
    }
}
