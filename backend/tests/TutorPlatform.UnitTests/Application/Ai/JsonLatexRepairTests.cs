using System.Text.Json;
using TutorPlatform.Application.Ai.Structured;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Sửa LaTeX quên nhân đôi dấu gạch chéo ngược trong JSON model sinh (lỗi đo thật ở Đợt 4).</summary>
public class JsonLatexRepairTests
{
    private static string Value(string json) =>
        JsonDocument.Parse(JsonLatexRepair.Repair(json)).RootElement.GetProperty("a").GetString()!;

    [Theory]
    [InlineData(@"{""a"":""$\frac{7}{2}$""}", @"$\frac{7}{2}$")]
    [InlineData(@"{""a"":""$\Delta = b^2 - 4ac$""}", @"$\Delta = b^2 - 4ac$")]
    [InlineData(@"{""a"":""$\beta + \theta \times \right)$""}", @"$\beta + \theta \times \right)$")]
    [InlineData(@"{""a"":""$x \neq 0$, $\nabla f$""}", @"$x \neq 0$, $\nabla f$")]
    [InlineData(
        @"{""a"":""$\sqrt{\Delta}$ và $\cdot$ $\pm$""}",
        @"$\sqrt{\Delta}$ và $\cdot$ $\pm$"
    )]
    [InlineData(@"{""a"":""$\underline{x}$""}", @"$\underline{x}$")]
    public void UnescapedLatex_IsPreserved(string json, string expected) =>
        Value(json).ShouldBe(expected);

    [Theory]
    [InlineData(@"{""a"":""dòng 1\nBước 2""}", "dòng 1\nBước 2")]
    [InlineData(@"{""a"":""cột\t1""}", "cột\t1")]
    [InlineData(@"{""a"":""đã đúng: $\\frac{1}{2}$""}", @"đã đúng: $\frac{1}{2}$")]
    [InlineData(@"{""a"":""trích \""dẫn\"" \/ é""}", "trích \"dẫn\" / é")]
    [InlineData(@"{""a"":""\nnếu đúng""}", "\nnếu đúng")]
    public void ValidEscapes_AreUnchanged(string json, string expected) =>
        Value(json).ShouldBe(expected);

    [Fact]
    public void BackslashesOutsideStrings_AndPlainJson_AreUntouched()
    {
        const string plain = """{"a":"không có gạch chéo","n":[1,2]}""";
        JsonLatexRepair.Repair(plain).ShouldBeSameAs(plain);
    }

    [Fact]
    public void ExtractJson_AppliesRepair() =>
        StructuredGenerator
            .ExtractJson("Kết quả: {\"a\":\"$\\frac{1}{2}$\"} xong")
            .ShouldBe("{\"a\":\"$\\\\frac{1}{2}$\"}");
}
