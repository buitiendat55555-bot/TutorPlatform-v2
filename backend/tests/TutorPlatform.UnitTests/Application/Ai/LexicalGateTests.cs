using TutorPlatform.Application.Ai.Rag;

namespace TutorPlatform.UnitTests.Application.Ai;

public sealed class LexicalGateTests
{
    [Fact]
    public void Overlaps_SharedMeaningfulPair_IgnoringCaseAndAccents()
    {
        LexicalGate
            .Overlaps("Quy tắc dây chuyền phát biểu thế nào?", "QUY TẮC DÂY CHUYỀN cho hàm hợp.")
            .ShouldBeTrue();
    }

    [Fact]
    public void Overlaps_UnrelatedTopic_IsFalse()
    {
        LexicalGate
            .Overlaps(
                "Quang hợp diễn ra ở bào quan nào của tế bào thực vật?",
                "Đạo hàm của hàm số y = x^2 là y' = 2x."
            )
            .ShouldBeFalse();
    }

    [Fact]
    public void Overlaps_OnlyStopWordsInCommon_IsFalse()
    {
        LexicalGate
            .Overlaps("Ai là tác giả của truyện Kiều?", "Đạo hàm là gì? Nó là tốc độ biến thiên.")
            .ShouldBeFalse();
    }

    [Fact]
    public void Overlaps_QuestionWithoutPairs_DoesNotDiscard()
    {
        LexicalGate.Overlaps("Cái này là gì?", "Nội dung bất kỳ").ShouldBeTrue();
    }

    [Fact]
    public void Overlaps_OnlyMinorityOfPairsShared_IsFalse()
    {
        LexicalGate
            .Overlaps(
                "Cách giải phương trình bậc hai ax^2 + bx + c = 0 là gì?",
                "Viết phương trình tiếp tuyến của đồ thị tại điểm có hoành độ x0."
            )
            .ShouldBeFalse();
    }
}
