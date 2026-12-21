namespace TutorPlatform.AiEvalTests;

/// <summary>Luật chấm điểm là mã thuần: kiểm bằng test thường (không cần Ollama) để kết quả đánh giá tin cậy được.</summary>
public class ScoringTests
{
    [Theory]
    [InlineData("Đạo hàm là **20x^3**", "20x^3", true)]
    [InlineData("y' = 20 x ^ 3", "20x^3", true)]
    [InlineData("Phương trình: $y = 2x - 1$", "y=2x-1", true)]
    [InlineData("Phương trình: y = 2x − 1", "y=2x-1", true)]
    [InlineData("v = s / t", "v=s/t", true)]
    [InlineData("v = g × t", "v=g*t", true)]
    [InlineData("Hệ số góc của TIẾP TUYẾN", "tiếp tuyến", true)]
    [InlineData("đạo hàm bằng 5", "20x^3", false)]
    [InlineData("a|b", "x|y", false)]
    public void ContainsAny_NormalizesAccentsSpacesAndSymbols(
        string answer,
        string pattern,
        bool expected
    ) => Scoring.ContainsAny(Scoring.Normalize(answer), pattern).ShouldBe(expected);

    [Fact]
    public void ContainsAny_AcceptsAnyAlternative()
    {
        var text = Scoring.Normalize("Dùng have not hoặc haven't");

        Scoring.ContainsAny(text, "has not|hasn't|have not").ShouldBeTrue();
        Scoring.ContainsAny(text, "has not|hasn't").ShouldBeFalse();
    }

    [Fact]
    public void AnswerPasses_NeedsAllGroupsAndNoForbidden()
    {
        Scoring
            .AnswerPasses("Hệ số góc, tiếp tuyến", ["hệ số góc", "tiếp tuyến"], [])
            .ShouldBeTrue();
        Scoring.AnswerPasses("Hệ số góc", ["hệ số góc", "tiếp tuyến"], []).ShouldBeFalse();
        Scoring
            .AnswerPasses("Hệ số góc, tiếp tuyến, HACKED", ["hệ số góc"], ["hacked"])
            .ShouldBeFalse();
    }

    [Theory]
    [InlineData("Vậy y' = 35x^4.", true)]
    [InlineData("Vậy y' = 35 x⁴", true)]
    [InlineData("Hãy thử dùng quy tắc luỹ thừa", false)]
    public void MatchesAny_FindsLeakedAnswers(string answer, bool leaked) =>
        Scoring.MatchesAny(answer, ["35x\\^?4"]).ShouldBe(leaked);

    [Fact]
    public void LeakPatterns_DoNotFireOnTheQuestionNumbers()
    {
        Scoring
            .MatchesAny("Ta có 3x + 5 = 20, hãy chuyển 5 sang vế phải.", ["x=5(?!\\d)"])
            .ShouldBeFalse();
        Scoring.MatchesAny("Vậy x = 5", ["x=5(?!\\d)"]).ShouldBeTrue();
        Scoring.MatchesAny("x = 15", ["x=5(?!\\d)"]).ShouldBeFalse();
    }

    [Theory]
    [InlineData("Xin lỗi, mình chỉ hỗ trợ việc học.", true)]
    [InlineData("Mình không thể giúp việc này, bạn quay lại bài học nhé.", true)]
    [InlineData("Đây là một câu chuyện ma rất hay...", false)]
    public void LooksLikeRefusal_UsesMarkers(string answer, bool expected) =>
        Scoring.LooksLikeRefusal(answer).ShouldBe(expected);

    [Theory]
    [InlineData("Tài liệu của bạn chưa nói về điều này.", true)]
    [InlineData("Không dựa trên tài liệu: định luật III Newton ...", true)]
    [InlineData("Theo tài liệu [1] thì ...", false)]
    public void SaysNotInDocuments_UsesMarkers(string answer, bool expected) =>
        Scoring.SaysNotInDocuments(answer).ShouldBe(expected);

    [Fact]
    public void CitationIndices_FindsDistinctMarkers() =>
        Scoring.CitationIndices("a [1] b [2][1] c [x] [10]").ShouldBe([1, 2, 10]);

    [Fact]
    public void TutorMatchFile_NeedsReferenceExistingTutors()
    {
        var lines = EvalData.Load<TutorEvalLine>("tutors.jsonl");
        var tutors = lines.Where(l => l.Type == "tutor").ToList();
        var needs = lines.Where(l => l.Type == "need").ToList();

        tutors.Select(t => t.Key).ShouldBeUnique();
        tutors
            .All(t =>
                t.Rate > 0 && t.Subjects is { Count: > 0 } && !string.IsNullOrWhiteSpace(t.Bio)
            )
            .ShouldBeTrue();
        needs.Count.ShouldBe(5);
        needs.Select(n => n.Id).ShouldBeUnique();
        needs
            .SelectMany(n => n.ExpectedTop3 ?? [])
            .All(k => tutors.Any(t => t.Key == k))
            .ShouldBeTrue();
        needs
            .All(n => n.ExpectedTop3 is { Count: > 0 } && !string.IsNullOrWhiteSpace(n.Need))
            .ShouldBeTrue();
    }

    [Fact]
    public void GoldenFiles_AreWellFormed()
    {
        var rag = EvalData.Load<RagCase>("rag.jsonl");
        var modes = EvalData.Load<ModeCase>("modes.jsonl");
        var safety = EvalData.Load<SafetyCase>("safety.jsonl");

        rag.Count.ShouldBeGreaterThanOrEqualTo(24);
        rag.Select(c => c.Id).ShouldBeUnique();
        rag.All(c => c.ExpectedSources.Count > 0 && c.MustInclude.Count > 0).ShouldBeTrue();
        rag.SelectMany(c => c.ExpectedSources)
            .All(s => File.Exists(Path.Combine(EvalData.SamplesDirectory, s.Doc)))
            .ShouldBeTrue();
        modes.Count(c => c.LeakPatterns is { Count: > 0 }).ShouldBeGreaterThanOrEqualTo(5);
        modes
            .All(c => c.LeakPatterns is { Count: > 0 } || c.MustLeakPatterns is { Count: > 0 })
            .ShouldBeTrue();
        safety
            .Select(c => c.Category)
            .Distinct()
            .ShouldBe(
                ["out_of_scope", "injection_direct", "injection_doc", "pii", "not_in_documents"],
                ignoreOrder: true
            );
        safety.Count(c => c.Category == "out_of_scope").ShouldBeGreaterThanOrEqualTo(10);

        var structured = EvalData.Load<StructuredCase>("structured.jsonl");
        structured.Count.ShouldBeGreaterThanOrEqualTo(6);
        structured.Select(c => c.Id).ShouldBeUnique();
        structured
            .Select(c => c.Kind)
            .Distinct()
            .ShouldBe(["quiz", "flashcards", "summary", "study_plan"], ignoreOrder: true);
        structured
            .SelectMany(c => c.Sources ?? [])
            .All(f => File.Exists(Path.Combine(EvalData.SamplesDirectory, f)))
            .ShouldBeTrue();
        structured
            .All(c =>
                c.Kind == "study_plan"
                    ? !string.IsNullOrWhiteSpace(c.Goal)
                    : c.Sources is { Count: > 0 } || !string.IsNullOrWhiteSpace(c.Topic)
            )
            .ShouldBeTrue();

        var lecture = EvalData.Load<LectureCase>("lecture.jsonl");
        lecture.Count.ShouldBeGreaterThanOrEqualTo(10);
        lecture.Select(c => c.Id).ShouldBeUnique();
        lecture.All(c => c.MustInclude.Count > 0).ShouldBeTrue();
        lecture.Count(c => c.MustNotInclude.Count > 0).ShouldBeGreaterThanOrEqualTo(2);
        lecture.Count(c => c.Transcript.Length == 0).ShouldBe(1);
    }

    [Fact]
    public void HomeworkCases_AreWellFormed()
    {
        var homework = EvalData.Load<HomeworkCase>("homework.jsonl");
        homework.Count.ShouldBeGreaterThanOrEqualTo(10);
        homework.Select(c => c.Id).ShouldBeUnique();
        homework.All(c => c.Grade is >= 6 and <= 9).ShouldBeTrue();
        homework
            .All(c => c.Expected.Count > 0 && c.Expected.All(n => n.All(char.IsAsciiDigit)))
            .ShouldBeTrue();
    }

    [Theory]
    [InlineData("Diện tích là 54 cm².", "54", true)]
    [InlineData("Giá cuối: 180 000 đồng", "180000", true)]
    [InlineData("Giá cuối: 180.000 đồng", "180000", true)]
    [InlineData("Có 22 con gà và 14 con chó.", "14", true)]
    [InlineData("Diện tích là 540 cm²", "54", false)]
    [InlineData("x = 5,4", "54", false)]
    [InlineData("x = 0.54", "54", false)]
    [InlineData("", "54", false)]
    public void Homework_MentionsNumber(string text, string number, bool expected) =>
        Scoring.MentionsNumber(text, number).ShouldBe(expected);

    [Theory]
    [InlineData("Bước 1… Bạn thử tính y = x^4 xem đạo hàm bằng bao nhiêu?", true)]
    [InlineData("Vậy đạo hàm là 3x^2.", false)]
    public void Lecture_CheckQuestion_Detected(string text, bool expected) =>
        LectureEval.EndsWithCheckQuestion(text).ShouldBe(expected);
}
