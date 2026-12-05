using TutorPlatform.Application.Ai.Study;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Đợt 7 — bản tóm tắt đưa vào nguồn bài ôn: ý chính + thuật ngữ, bỏ bài tập về nhà, có trần, JSON hỏng ⇒ rỗng.</summary>
public class SessionReviewTests
{
    [Fact]
    public void RenderSummary_KeyPointsAndTerms_WithoutHomework()
    {
        var text = GenerateSessionReviewCommandHandler.RenderSummary(
            """{"keyPoints":[" Δ = b² − 4ac ","Vi-ét"],"terms":[{"term":"Nghiệm kép","meaning":"Δ = 0"}],"homework":["Bài 5"],"citations":[1]}"""
        );

        text.ShouldBe("- Δ = b² − 4ac\n- Vi-ét\n- Nghiệm kép: Δ = 0".ReplaceLineEndings());
        text.ShouldNotContain("Bài 5");
    }

    [Theory]
    [InlineData("không phải json")]
    [InlineData("null")]
    [InlineData("{}")]
    public void RenderSummary_BadOrEmpty_IsEmpty(string payload) =>
        GenerateSessionReviewCommandHandler.RenderSummary(payload).ShouldBeEmpty();

    [Fact]
    public void RenderSummary_IsCapped()
    {
        var points = string.Join(',', Enumerable.Repeat("\"" + new string('a', 300) + "\"", 20));
        GenerateSessionReviewCommandHandler
            .RenderSummary(
                $$"""{"keyPoints":[{{points}}],"terms":[],"homework":[],"citations":[]}"""
            )
            .Length.ShouldBe(GenerateSessionReviewCommandHandler.MaxSummaryChars);
    }
}
