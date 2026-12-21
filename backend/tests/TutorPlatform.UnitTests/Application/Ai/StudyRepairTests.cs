using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Study.Schemas;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Đợt 8 — sửa nhẹ đầu ra lặp của model nhỏ trước khi kiểm (thẻ trùng, lựa chọn trùng).</summary>
public class StudyRepairTests
{
    [Fact]
    public void Flashcards_DropsDuplicateFronts_KeepsFirst_DeckThenPasses()
    {
        var deck = new FlashcardDeckDto([
            new("Công thức Δ?", "Δ = b² − 4ac"),
            new("công thức Δ? ", "lặp"),
            new("Vi-ét: tổng?", "−b/a"),
            new("Vi-ét: tích?", "c/a"),
            new("Δ < 0?", "Vô nghiệm"),
        ]);

        var repaired = StudyRepair.Flashcards(deck);

        repaired.Cards.Select(c => c.Back).ShouldBe(["Δ = b² − 4ac", "−b/a", "c/a", "Vô nghiệm"]);
        // Trước: bị loại vì trùng mặt trước; sau sửa: đủ 4 thẻ (tối thiểu 3 khi yêu cầu 4).
        StudyJobs.FlashcardsSpec(0, 4).Validate(deck).ShouldNotBeEmpty();
        StudyJobs.FlashcardsSpec(0, 4).Validate(repaired).ShouldBeEmpty();
    }

    [Fact]
    public void Quiz_DropsQuestionsWithDuplicateOptions_AndRepeatedQuestions()
    {
        QuizQuestionDto Q(string text, params string[] options) =>
            new(text, options, 0, "Giải thích.");
        var quiz = new QuizDto([
            Q("Δ của 2x² − 7x + 3?", "25", "24", "49", "1"),
            Q("Có nghiệm khi?", "Δ ≥ 0", "Δ ≥ 0", "Δ < 0", "a = 0"),
            Q("Tổng hai nghiệm?", "−b/a", "b/a", "c/a", "−c/a"),
            Q("tổng hai nghiệm?", "−b/a", "b/a", "c/a", "a"),
            Q("Tích hai nghiệm?", "c/a", "b/a", "−b/a", "a/c"),
        ]);

        var repaired = StudyRepair.Quiz(quiz);

        repaired
            .Questions.Select(q => q.Question)
            .ShouldBe(["Δ của 2x² − 7x + 3?", "Tổng hai nghiệm?", "Tích hai nghiệm?"]);
        StudyJobs.QuizSpec(0, 4).Validate(repaired).ShouldBeEmpty();
    }

    [Fact]
    public void Quiz_UnpacksFourOptionsPackedIntoOneString_As3BDoes()
    {
        // Đầu ra thật của qwen2.5:3b (eval rv-ham-so, Đợt 8): cùng một chuỗi lặp 4 lần.
        const string packed = "{A} (0, 0), {B} (2, 4), {C} (-2, 4), {D} (2, -4)";
        QuizQuestionDto Q(string text, params string[] options) =>
            new(text, options, 3, "Giải thích.");
        var quiz = new QuizDto([
            Q("Điểm nào không nằm trên đồ thị y = x²?", packed, packed, packed, packed),
            Q(
                "Giá trị nhỏ nhất của y = x²?",
                "A. 0, B. 1, C. -1, D. không có",
                "A. 0, B. 1, C. -1, D. không có",
                "A. 0, B. 1, C. -1, D. không có",
                "A. 0, B. 1, C. -1, D. không có"
            ),
            Q("Đỉnh parabol y = x²?", "O(0; 0)", "(1; 1)", "(0; 1)", "(1; 0)"),
        ]);

        var repaired = StudyRepair.Quiz(quiz);

        repaired.Questions[0].Options.ShouldBe(["(0, 0)", "(2, 4)", "(-2, 4)", "(2, -4)"]);
        repaired.Questions[1].Options.ShouldBe(["0", "1", "-1", "không có"]);
        repaired.Questions[2].Options.ShouldBe(["O(0; 0)", "(1; 1)", "(0; 1)", "(1; 0)"]);
        StudyJobs.QuizSpec(0, 3).Validate(repaired).ShouldBeEmpty();
    }

    [Fact]
    public void Quiz_SameOptionRepeatedWithoutLetters_IsDropped_NotGuessed()
    {
        var quiz = new QuizDto([
            new QuizQuestionDto("Δ?", ["b² − 4ac", "b² − 4ac", "b² − 4ac", "b² − 4ac"], 0, "x"),
        ]);
        StudyRepair.Quiz(quiz).Questions.ShouldBeEmpty();
    }

    [Fact]
    public void NullFields_AreLeftForTheValidator()
    {
        var quiz = new QuizDto([new QuizQuestionDto(null!, null!, 0, null!)]);
        StudyRepair.Quiz(quiz).Questions.Count.ShouldBe(1);
        StudyRepair.Flashcards(new FlashcardDeckDto(null!)).Cards.ShouldBeNull();
    }

    [Fact]
    public void Quiz_DanglingComparisonQuestion_BecomesKhiNao_As3BWritesInVideo()
    {
        // Đầu ra thật của qwen2.5:3b khi quay video (Đợt 21): "…có nghiệm khi Δ ≥ không?" với 4 lựa chọn là điều kiện Δ.
        QuizQuestionDto Q(string text, params string[] options) =>
            new(text, options, 0, "Phương trình có nghiệm khi Δ ≥ 0.");
        var quiz = new QuizDto([
            Q(
                "Phương trình bậc hai x² + 2x + 1 = 0 có nghiệm khi Δ ≥ không?",
                "Δ ≥ 0",
                "Δ > 0",
                "Δ = 0",
                "Δ < 0"
            ),
            Q(
                "Phương trình x² − 4 = 0 có nghiệm khi Δ ≥ không?",
                "Có",
                "Không",
                "Chưa biết",
                "Tuỳ a"
            ),
            Q("Phương trình có nghiệm kép khi nào?", "Δ ≥ 0", "Δ > 0", "Δ = 0", "Δ < 0"),
        ]);

        var repaired = StudyRepair.Quiz(quiz);

        repaired
            .Questions[0]
            .Question.ShouldBe("Phương trình bậc hai x² + 2x + 1 = 0 có nghiệm khi nào?");
        // Lựa chọn không phải điều kiện so sánh: không đoán, giữ nguyên để bước kiểm chặn.
        repaired
            .Questions[1]
            .Question.ShouldBe("Phương trình x² − 4 = 0 có nghiệm khi Δ ≥ không?");
        QuizQuality.IsTruncated(repaired.Questions[0].Question).ShouldBeFalse();
        QuizQuality.IsTruncated(repaired.Questions[1].Question).ShouldBeTrue();
    }
}
