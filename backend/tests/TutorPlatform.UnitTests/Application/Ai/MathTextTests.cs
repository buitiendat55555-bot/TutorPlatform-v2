using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Ai.Text;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Đợt 8 — chuẩn hoá thuật ngữ toán sau Whisper và luật "có nghiệm ⇔ Δ ≥ 0".</summary>
public class MathTextTests
{
    [Theory]
    [InlineData("Ta tính đen ta bằng b bình phương trừ bốn a c", "Ta tính Δ bằng b² trừ bốn a c")]
    [InlineData("Nếu Đen ta lớn hơn không", "Nếu Δ lớn hơn không")]
    [InlineData("den ta phay bang b phay binh phuong tru a c", "Δ' bang b' binh phuong tru a c")]
    [InlineData("x bình phương trừ năm x cộng sáu", "x² trừ năm x cộng sáu")]
    [InlineData("(a + b) bình phương và 3 lập phương", "(a + b)² và 3³")]
    [InlineData("x mũ ba cộng x mũ 4 cộng x mũ n", "x³ cộng x^4 cộng x^n")]
    [InlineData("x bằng trừ b cộng căn đen ta chia hai a", "x bằng trừ b cộng √Δ chia hai a")]
    [InlineData("căn bậc hai của 16 bằng 4, căn x", "√16 bằng 4, √x")]
    [InlineData("Δ lớn hơn hoặc bằng 0, x nhỏ hơn hoặc bằng 2", "Δ ≥ 0, x ≤ 2")]
    [InlineData("định lý vi ét và định lý pi ta go", "định lý Vi-ét và định lý Py-ta-go")]
    [InlineData("đạo hàm y phẩy bằng ba x bình phương", "đạo hàm y' bằng ba x²")]
    [InlineData("lực một niu tơn", "lực một Niu-tơn")]
    [InlineData("delta bằng 25 trừ 24", "Δ bằng 25 trừ 24")]
    [InlineData(
        "phương trình có nghiệm khi đen ta lớn hơn hoặc bằng không.",
        "phương trình có nghiệm khi Δ ≥ 0."
    )] // Đợt 21
    [InlineData(
        "Vậy phương trình có nghiệm khi Δ ≥ không?",
        "Vậy phương trình có nghiệm khi Δ ≥ 0?"
    )] // lời giảng thật Đợt 21
    [InlineData("đen ta nhỏ hơn hoặc bằng khong", "Δ ≤ 0")]
    public void Normalize_RewritesSpokenMath(string spoken, string expected) =>
        Assert.Equal(expected, MathTerms.Normalize(spoken));

    [Theory]
    [InlineData("Nhà em có ba căn nhà và một căn hộ")]
    [InlineData("Ba phẩy năm mét, bình phương của tổng")]
    [InlineData("I can do it, can you? Mekong delta region")]
    [InlineData("Trình độ B1, nước là H2O")]
    [InlineData("Nếu Δ bằng không thì có nghiệm kép, em hiểu không?")]
    [InlineData("")]
    public void Normalize_LeavesOrdinaryText(string text) =>
        Assert.Equal(text, MathTerms.Normalize(text));

    [Fact]
    public void Normalize_IsIdempotent()
    {
        const string spoken =
            "đen ta bằng b bình phương trừ bốn a c, x bằng trừ b cộng căn đen ta, vi ét, y phẩy";
        var once = MathTerms.Normalize(spoken);
        Assert.Equal(once, MathTerms.Normalize(once));
    }

    [Theory]
    [InlineData("Để phương trình có nghiệm thì điều kiện là? Δ > 0")]
    [InlineData("Phương trình có nghiệm khi đen ta lớn hơn 0 tức Đen ta > 0")]
    [InlineData("Phương trình có hai nghiệm phân biệt khi nào? Δ ≥ 0")]
    public void Check_FlagsWrongRootCondition(string unit) =>
        Assert.Equal(MathFacts.RootsMessage, MathFacts.Check(unit));

    [Theory]
    [InlineData("Để phương trình có nghiệm thì điều kiện là? Δ ≥ 0")]
    [InlineData("Phương trình có hai nghiệm phân biệt khi? Δ > 0")]
    [InlineData("Phương trình có nghiệm kép khi? Δ = 0")]
    [InlineData("Phương trình không có nghiệm khi? Δ < 0")]
    [InlineData("Phương trình có nghiệm khi? Δ > 0 hoặc Δ = 0")]
    [InlineData("Tổng hai nghiệm theo Vi-ét? -b/a")]
    public void Check_AcceptsCorrectConditions(string unit) => Assert.Null(MathFacts.Check(unit));

    [Fact]
    public void QuizSpec_RejectsHasRootsWithPositiveDelta_AsRetryableError()
    {
        var quiz = new QuizDto([
            new QuizQuestionDto(
                "Để phương trình x^2 - 7x + 3 = 0 có nghiệm, điều kiện cần và đủ là?",
                ["Đen ta > 0", "Đen ta < 0", "Đen ta = 0", "a = 0"],
                0,
                "Δ = 49 - 12 = 37 > 0."
            ),
            new QuizQuestionDto(
                "Tổng hai nghiệm bằng?",
                ["-b/a", "b/a", "c/a", "-c/a"],
                0,
                "Vi-ét."
            ),
            new QuizQuestionDto(
                "Tích hai nghiệm bằng?",
                ["c/a", "b/a", "-b/a", "a/c"],
                0,
                "Vi-ét."
            ),
        ]);

        var errors = StudyJobs.QuizSpec(0, 3).Validate(quiz);

        var error = Assert.Single(errors);
        Assert.StartsWith("questions[0]: sai kiến thức", error, StringComparison.Ordinal);
    }

    [Fact]
    public void FlashcardsSpec_RejectsWrongCondition_SummaryToo()
    {
        var deck = new FlashcardDeckDto([
            new FlashcardDto("Phương trình bậc hai có nghiệm khi nào?", "Khi Δ > 0"),
            new FlashcardDto("Công thức Δ", "Δ = b² - 4ac"),
            new FlashcardDto("Vi-ét: tổng", "x₁ + x₂ = -b/a"),
            new FlashcardDto("Vi-ét: tích", "x₁x₂ = c/a"),
        ]);
        Assert.Contains(
            StudyJobs.FlashcardsSpec(0, 4).Validate(deck),
            e => e.StartsWith("cards[0]:", StringComparison.Ordinal)
        );

        var summary = new SummaryDto(
            [
                "Phương trình có nghiệm khi đen ta lớn hơn 0, tức Δ > 0.",
                "Δ = b² - 4ac.",
                "Tổng hai nghiệm theo Vi-ét bằng -b/a.",
            ],
            [],
            [],
            []
        );
        Assert.Contains(
            StudyJobs.SummarySpec(0).Validate(summary),
            e => e.StartsWith("keyPoints[0]:", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void Normalize_Dtos_RewriteEveryTextField()
    {
        var quiz = MathTerms.Normalize(
            new QuizDto([
                new QuizQuestionDto(
                    "đen ta bằng?",
                    ["b bình phương trừ 4ac", "b", "c", "a"],
                    0,
                    "vi ét"
                ),
            ])
        );
        Assert.Equal("Δ bằng?", quiz.Questions[0].Question);
        Assert.Equal("b² trừ 4ac", quiz.Questions[0].Options[0]);
        Assert.Equal("Vi-ét", quiz.Questions[0].Explanation);

        var deck = MathTerms.Normalize(
            new FlashcardDeckDto([new FlashcardDto("đen ta", "căn đen ta")])
        );
        Assert.Equal(("Δ", "√Δ"), (deck.Cards[0].Front, deck.Cards[0].Back));
    }

    [Fact]
    public void SampleLecture_NormalizesOldSegments() =>
        Assert.Equal(
            "Δ bằng b² trừ bốn a c. Δ ≥ 0",
            SessionSourceCollector.SampleLecture([
                "đen ta bằng b bình phương trừ bốn a c.",
                "Δ lớn hơn hoặc bằng 0",
            ])
        );
}
