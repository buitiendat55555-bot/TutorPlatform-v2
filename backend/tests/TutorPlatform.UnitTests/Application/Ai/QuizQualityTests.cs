using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Study.Schemas;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Đợt 20 — câu kiểm tra nhanh do 3B soạn bị cụt ("…có nghiệm khi Δ ≥"): kiểm cụt/trùng/thiếu đáp án đúng, lỗi ⇒ sinh lại.</summary>
public class QuizQualityTests
{
    private static QuizQuestionDto Q(
        string question,
        string[]? options = null,
        int correct = 0,
        string explanation = "Giải thích ngắn."
    ) => new(question, options ?? ["Δ ≥ 0", "Δ > 0", "Δ < 0", "Δ = 0"], correct, explanation);

    private static QuizDto Good() =>
        new([
            Q("Phương trình bậc hai có nghiệm khi nào?"),
            Q("Tổng hai nghiệm theo Vi-ét bằng bao nhiêu?", ["-b/a", "b/a", "c/a", "-c/a"]),
            Q("Tích hai nghiệm theo Vi-ét bằng bao nhiêu?", ["c/a", "b/a", "-b/a", "a/c"]),
        ]);

    [Theory]
    [InlineData("Phương trình bậc hai có nghiệm khi Δ ≥")] // lỗi thật Đợt 19
    [InlineData("Phương trình bậc hai có nghiệm khi Δ ≥ ?")]
    [InlineData("Phương trình bậc hai x² + 2x + 1 = 0 có nghiệm khi Δ ≥ không?")] // lỗi thật Đợt 21 (quay video)
    [InlineData("Phương trình vô nghiệm khi Δ < thì sao?")]
    [InlineData("Giá trị của Δ = b^2 -")]
    [InlineData("Phương trình có hai nghiệm phân biệt khi")]
    [InlineData("Phương trình vô nghiệm khi Δ < 0 và")]
    [InlineData("Nghiệm của phương trình là x = (-b + sqrt(Δ)")]
    [InlineData("Công thức nghiệm là $x = \\frac{-b}{2a}")]
    [InlineData("Tính Δ của phương trình x^2 - 4x + 3...")]
    [InlineData("   ")]
    public void IsTruncated_True(string text) => QuizQuality.IsTruncated(text).ShouldBeTrue();

    [Theory]
    [InlineData("Phương trình bậc hai có nghiệm khi nào?")]
    [InlineData("Phương trình có nghiệm khi?")] // câu ngắn có dấu hỏi: hợp lệ
    [InlineData("Nghiệm của phương trình x^2 - 4 = 0 là:")]
    [InlineData("Giá trị của x bằng?")]
    [InlineData("Δ ≥ 0")]
    [InlineData("Nếu Δ ≥ 0 thì phương trình có nghiệm không?")]
    [InlineData("Phương trình x² − 4 = 0 có bao nhiêu nghiệm?")]
    [InlineData("Phương trình x² + 3x + 2 = 0 có nghiệm khi Δ ≥ bao nhiêu?")] // câu hợp lệ (Đợt 21: không chặn nhầm)
    [InlineData("Δ = b² − 4ac, đúng không?")]
    [InlineData("x ∈ [0; 1)")]
    [InlineData("(x - 1)(x - 2) = 0")]
    [InlineData("$x = \\frac{-b}{2a}$")]
    [InlineData("Present perfect: have/has + V3.")]
    public void IsTruncated_False(string text) => QuizQuality.IsTruncated(text).ShouldBeFalse();

    [Fact]
    public void Check_GoodQuiz_NoErrors() => QuizQuality.Check(Good()).ShouldBeEmpty();

    [Fact]
    public void Check_TruncatedQuestionAndOption_Reported()
    {
        var quiz = new QuizDto([
            Q("Phương trình bậc hai có nghiệm khi Δ ≥", ["0", "1", "-1", "2"]),
            Q("Tổng hai nghiệm bằng bao nhiêu?", ["-b/a", "b/a +", "c/a", "-c/a"]),
        ]);

        var errors = QuizQuality.Check(quiz);

        errors.Count.ShouldBe(2);
        errors[0].ShouldStartWith("questions[0].question: câu hỏi bị cụt");
        errors[1].ShouldStartWith("questions[1].options[1]: lựa chọn bị cụt");
    }

    [Fact]
    public void Check_DuplicateQuestions_IgnoringCaseAndPunctuation()
    {
        var quiz = new QuizDto([
            Q("Phương trình bậc hai có nghiệm khi nào?"),
            Q("phương trình bậc hai  có nghiệm khi nào ?"),
        ]);

        QuizQuality
            .Check(quiz)
            .ShouldHaveSingleItem()
            .ShouldStartWith("questions[1]: trùng với questions[0]");
    }

    [Fact]
    public void Check_CorrectIsAllOrNone_Reported()
    {
        var quiz = new QuizDto([
            Q(
                "Điều nào đúng về Δ?",
                ["Δ = b^2 - 4ac", "Δ = b - 4ac", "Δ = 2b", "Tất cả các đáp án trên"],
                3
            ),
        ]);

        QuizQuality.Check(quiz).ShouldHaveSingleItem().ShouldContain("tất cả/không có đáp án nào");
    }

    [Fact]
    public void Check_ExplanationQuotesAnotherOption_ReportsMissingCorrect()
    {
        var quiz = new QuizDto([
            Q(
                "Phương trình có hai nghiệm phân biệt khi nào?",
                ["Δ lớn hơn 0", "Δ nhỏ hơn 0", "Δ bằng 0", "a bằng 0"],
                1,
                "Vì khi Δ lớn hơn 0 thì phương trình có hai nghiệm phân biệt."
            ),
        ]);

        QuizQuality.Check(quiz).ShouldHaveSingleItem().ShouldContain("correctIndex là 1");
    }

    [Fact]
    public void Check_ExplanationQuotesCorrectOption_NoError()
    {
        var quiz = new QuizDto([
            Q(
                "Phương trình có hai nghiệm phân biệt khi nào?",
                ["Δ lớn hơn 0", "Δ nhỏ hơn 0", "Δ bằng 0", "a bằng 0"],
                0,
                "Vì khi Δ lớn hơn 0 thì có hai nghiệm phân biệt, còn Δ bằng 0 là nghiệm kép."
            ),
        ]);

        QuizQuality.Check(quiz).ShouldBeEmpty();
    }

    [Fact]
    public void QuizSpec_TruncatedQuestion_IsRetryableError_AndRepairDoesNotHideIt()
    {
        var quiz = Good() with
        {
            Questions =
            [
                Q("Phương trình bậc hai có nghiệm khi Δ ≥", ["0", "1", "-1", "2"]),
                .. Good().Questions.Skip(1),
            ],
        };

        var spec = StudyJobs.QuizSpec(0, 3);

        spec.Validate(quiz).ShouldHaveSingleItem().ShouldContain("câu hỏi bị cụt");
        // Sửa nhẹ (bỏ câu trùng) không bỏ được lỗi cụt ⇒ generator phải gọi model sinh lại.
        spec.Validate(spec.Repair!(quiz)).ShouldNotBeEmpty();
        spec.Validate(Good()).ShouldBeEmpty();
    }

    [Fact]
    public void QuizSpec_DuplicateLiveQuizQuestion_RepairLeavesTooFew_SoRegenerates()
    {
        var quiz = new QuizDto([
            Q("Phương trình bậc hai có nghiệm khi nào?"),
            Q("Phương trình bậc hai có nghiệm khi nào?"),
            Q("Tổng hai nghiệm theo Vi-ét bằng bao nhiêu?", ["-b/a", "b/a", "c/a", "-c/a"]),
        ]);

        var spec = StudyJobs.QuizSpec(0, 3);

        spec.Validate(quiz).ShouldNotBeEmpty();
        spec.Validate(spec.Repair!(quiz)).ShouldNotBeEmpty(); // còn 2 < 3 câu tối thiểu
    }

    // ---- Câu thật do 3B soạn trong lần đo trước khi sửa (ai/eval/results/quiz-quality-before-*.json) ----

    [Theory]
    [InlineData("Phương trình x² - 5x + 6 = 0 có bao nhiêu nghiệm?", 0)] // Δ = 1 nhưng chọn "Một nghiệm"
    [InlineData("Phương trình x² - 5x + 6 = 0 có bao nhiêu nghiệm?", 2)] // chọn "Một nghiệm kép"
    [InlineData("Phương trình 3x^2 - 4x + 1 = 0 có nghiệm không?", 3)] // Δ = 4 nhưng chọn "Vô nghiệm"
    public void Check_RootCountAnswerWrong_Reported(string question, int correct)
    {
        var quiz = new QuizDto([
            Q(
                question,
                ["Một nghiệm", "Hai nghiệm phân biệt", "Một nghiệm kép", "Vô nghiệm"],
                correct
            ),
        ]);

        QuizQuality.Check(quiz).ShouldHaveSingleItem().ShouldContain("Δ = ");
    }

    [Theory]
    [InlineData("Phương trình x² - 4x + 4 = 0 có bao nhiêu nghiệm?", 2)] // Δ = 0: nghiệm kép
    [InlineData("Phương trình 2x² + x + 5 = 0 có bao nhiêu nghiệm?", 3)] // Δ = -39: vô nghiệm
    [InlineData("Phương trình 2x² + 3x - 2 = 0 có bao nhiêu nghiệm?", 1)] // Δ = 25
    [InlineData("Nếu Δ = 9 thì phương trình ax² + bx + c = 0 có bao nhiêu nghiệm?", 1)] // giả định: không chấm
    [InlineData("Phương trình x² - 9 = 0 có bao nhiêu nghiệm?", 1)] // thiếu bx
    public void Check_RootCountAnswerRight_NoError(string question, int correct)
    {
        var quiz = new QuizDto([
            Q(
                question,
                ["Một nghiệm", "Hai nghiệm phân biệt", "Một nghiệm kép", "Vô nghiệm"],
                correct
            ),
        ]);

        QuizQuality.Check(quiz).ShouldBeEmpty();
    }

    [Fact]
    public void Check_DeltaValueMissingFromOptions_Reported()
    {
        // Lỗi thật: 4x² + 5x − 6 = 0 có Δ = 121, 3B cho 4 lựa chọn 1, −1, 0, 25.
        var quiz = new QuizDto([
            Q(
                "Giá trị của Δ trong phương trình 4x² + 5x - 6 = 0 là bao nhiêu?",
                ["{A} Δ = 1", "{B} Δ = -1", "{C} Δ = 0", "{D} Δ = 25"]
            ),
        ]);

        var errors = QuizQuality.Check(quiz);

        errors.ShouldContain(e => e.Contains("nhãn A/B/C/D"));
        errors.ShouldContain(e => e.Contains("thiếu đáp án đúng: Δ = b² − 4ac = 121"));
    }

    [Fact]
    public void Check_DeltaValue_WrongIndexAndRight()
    {
        string[] options = ["25", "37", "49", "3"];
        QuizQuality
            .Check(
                new QuizDto([Q("Δ của phương trình x² − 7x + 3 = 0 bằng bao nhiêu?", options, 0)])
            )
            .ShouldHaveSingleItem()
            .ShouldContain("options[1]");
        QuizQuality
            .Check(new QuizDto([Q("Tính Δ của phương trình x^2 - 7x + 3 = 0.", options, 1)]))
            .ShouldBeEmpty();
    }

    [Fact]
    public void Check_LabelsHideDuplicateOptions_Reported()
    {
        var quiz = new QuizDto([
            Q(
                "Nếu Δ = 0 thì phương trình bậc hai có bao nhiêu nghiệm?",
                [
                    "{0} Một nghiệm kép",
                    "{1} Hai nghiệm phân biệt",
                    "{2} Không nghiệm",
                    "{3} Một nghiệm kép",
                ]
            ),
        ]);

        var errors = QuizQuality.Check(quiz);

        errors.ShouldContain(e => e.Contains("nhãn A/B/C/D"));
        errors.ShouldContain(e => e.Contains("hai lựa chọn có cùng nội dung"));
    }

    [Fact]
    public void Check_PackedAndBareLabelOptions_Reported()
    {
        var quiz = new QuizDto([
            Q(
                "Phương trình x² - 7x + 3 = 0 có bao nhiêu nghiệm?",
                ["{A} Một nghiệm, {B} Hai nghiệm, {C} Ba nghiệm, {D} Không nghiệm", "A", "B", "C"],
                1
            ),
        ]);

        var errors = QuizQuality.Check(quiz);

        errors.ShouldContain(e => e.Contains("gộp nhiều đáp án"));
        errors.ShouldContain(e => e.Contains("lựa chọn chỉ là nhãn"));
    }

    [Fact]
    public void Check_NumericAndSingleLetterAnswers_NotLabels()
    {
        var quiz = new QuizDto([
            Q("Δ của phương trình x² - 4x + 4 = 0 bằng bao nhiêu?", ["0", "1", "2", "4"]),
            Q("Ký hiệu hoá học của nguyên tố cacbon là gì?", ["C", "Ca", "Co", "Cu"]),
        ]);

        QuizQuality.Check(quiz).ShouldBeEmpty();
    }

    [Fact]
    public void Repair_StripsLabels_ThenSpecPasses()
    {
        var quiz = new QuizDto([
            Q(
                "Phương trình x² - 4x + 4 = 0 có bao nhiêu nghiệm?",
                [
                    "{A} Một nghiệm",
                    "{B} Hai nghiệm phân biệt",
                    "{C} Một nghiệm kép",
                    "{D} Vô nghiệm",
                ],
                2
            ),
            Q(
                "Tổng hai nghiệm theo Vi-ét bằng bao nhiêu?",
                ["A. -b/a", "B. b/a", "C. c/a", "D. -c/a"]
            ),
            Q("Tích hai nghiệm theo Vi-ét bằng bao nhiêu?", ["c/a", "b/a", "-b/a", "a/c"]),
        ]);
        var spec = StudyJobs.QuizSpec(0, 3);

        spec.Validate(quiz).ShouldNotBeEmpty();
        var repaired = spec.Repair!(quiz);
        repaired
            .Questions[0]
            .Options.ShouldBe([
                "Một nghiệm",
                "Hai nghiệm phân biệt",
                "Một nghiệm kép",
                "Vô nghiệm",
            ]);
        repaired.Questions[1].Options[0].ShouldBe("-b/a");
        spec.Validate(repaired).ShouldBeEmpty();
    }

    // ---- Tự sửa correctIndex khi máy tính chắc chắn + gom câu đạt từ các lần thử ----

    private static QuizQuestionDto Run18() =>
        Q(
            "Phương trình 3x² − 12x + 11 = 0 có bao nhiêu nghiệm? Hãy chọn đáp án.",
            ["0 nghiệm", "1 nghiệm", "2 nghiệm", "Vô nghiệm"],
            0,
            "Δ = 144 - 132 = 12 > 0 nên phương trình có hai nghiệm phân biệt."
        );

    [Fact]
    public void FixAnswer_ModelComputedDeltaButWrongIndex_SetsIndex()
    {
        QuizQuality.Check(new QuizDto([Run18()])).ShouldHaveSingleItem().ShouldContain("Δ = 12");

        QuizQuality.FixAnswer(Run18()).CorrectIndex.ShouldBe(2);
        QuizQuality.Check(new QuizDto([QuizQuality.FixAnswer(Run18())])).ShouldBeEmpty();
    }

    [Fact]
    public void FixAnswer_ExplanationWithoutThatDelta_LeavesForRegeneration()
    {
        var q = Run18() with { Explanation = "Vì Δ > 0." };
        QuizQuality.FixAnswer(q).CorrectIndex.ShouldBe(0);

        // Thiếu hẳn đáp án đúng (Δ = 37, không lựa chọn nào bằng 37): không đoán.
        var missing = Q(
            "Δ của phương trình x² − 7x + 3 = 0 bằng bao nhiêu?",
            ["25", "24", "49", "3"],
            0,
            "Δ = 49 - 12 = 37."
        );
        QuizQuality.FixAnswer(missing).CorrectIndex.ShouldBe(0);
    }

    [Fact]
    public void QuizSpec_RepairFixesIndex_SoNoRegeneration()
    {
        var quiz = new QuizDto([
            Run18(),
            Q(
                "Phương trình x² - 4x + 4 = 0 có bao nhiêu nghiệm?",
                ["0 nghiệm", "1 nghiệm", "2 nghiệm kép", "2 nghiệm phân biệt"],
                2
            ),
            Q("Phương trình bậc hai vô nghiệm khi nào?", ["Δ < 0", "Δ = 0", "Δ > 0", "Δ ≥ 0"]),
        ]);
        var spec = StudyJobs.QuizSpec(0, 3);

        spec.Validate(quiz).ShouldNotBeEmpty();
        spec.Validate(spec.Repair!(quiz)).ShouldBeEmpty();
    }

    [Fact]
    public void SalvageQuiz_TakesGoodQuestionsFromAllAttempts_NewestFirst()
    {
        var truncated = Q("Phương trình bậc hai có nghiệm khi Δ ≥", ["0", "1", "-1", "2"]);
        var a1 = new QuizDto([
            Q("Phương trình bậc hai vô nghiệm khi nào?", ["Δ < 0", "Δ = 0", "Δ > 0", "Δ ≥ 0"]),
            truncated,
        ]);
        var a2 = new QuizDto([
            Q("Phương trình bậc hai vô nghiệm khi nào?", ["Δ < 0", "Δ = 0", "Δ > 0", "Δ ≥ 0"]),
            truncated,
        ]);
        var a3 = new QuizDto([
            Q("Phương trình bậc hai có nghiệm khi nào?"),
            truncated,
            Q("Tổng hai nghiệm theo Vi-ét bằng bao nhiêu?", ["-b/a", "b/a", "c/a", "-c/a"]),
        ]);

        var salvaged = StudyJobs.SalvageQuiz([a3, a2, a1], 0, 3);

        salvaged.ShouldNotBeNull();
        salvaged
            .Questions.Select(q => q.Question)
            .ShouldBe([
                "Phương trình bậc hai có nghiệm khi nào?",
                "Tổng hai nghiệm theo Vi-ét bằng bao nhiêu?",
                "Phương trình bậc hai vô nghiệm khi nào?",
            ]);
        StudyJobs.QuizSpec(0, 3).Validate(salvaged).ShouldBeEmpty();

        // Chỉ có 2 câu đạt khác nhau ⇒ vẫn báo lỗi như trước.
        StudyJobs.SalvageQuiz([a2, a1], 0, 3).ShouldBeNull();
    }
}
