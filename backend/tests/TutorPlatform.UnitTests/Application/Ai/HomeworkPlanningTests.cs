using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Homework;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Fake;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>
/// Đợt 6: lượt "lập mô hình" (model đặt ẩn + phương trình, máy giải) và bộ điều phối hai lượt của gợi ý bài tập — số học do
/// code làm, đáp án sai số thì thay bằng số máy tính.
/// </summary>
public class HomeworkPlanningTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static HomeworkPlanOutput Rectangle(params string[] equations) =>
        new(
            HomeworkPlanning.KindEquations,
            [new HomeworkPlanUnknown("x", "chiều rộng (cm)", "positive")],
            equations.Length == 0 ? ["2*(x + x + 3) = 30"] : equations,
            [new HomeworkPlanResult("Diện tích hình chữ nhật", "x*(x + 3)", "cm²")]
        );

    [Fact]
    public void Build_RectangleFromDot5_ComputesAreaAndCheck()
    {
        var check = HomeworkPlanning.Build(Rectangle()).Value!;

        check.Results.Single().Values.ShouldBe([54.0]);
        check.AnswerMentionsAll("Diện tích là 54 cm².").ShouldBeTrue();
        check.AnswerMentionsAll("Diện tích là 40 cm².").ShouldBeFalse();
        var described = check.Describe();
        described.ShouldContain("x là chiều rộng (cm)");
        described.ShouldContain("x = 6");
        described.ShouldContain("Diện tích hình chữ nhật = 54 cm²");
        described.ShouldContain("2*(6 + 6 + 3) = 30 ✓");
        var answer = check.Answer();
        answer.ShouldContain("Diện tích hình chữ nhật: $54$ cm².");
        answer.ShouldContain(@"$2 \cdot (6 + 6 + 3) = 30$ ✓");
    }

    [Fact]
    public void Build_UndeclaredVariable_BecomesAuxiliaryUnknown()
    {
        // 7B Đợt 6 viết thêm "x*(x + 3) = S" dù S không khai báo.
        var check = HomeworkPlanning
            .Build(Rectangle("2*(x + (x + 3)) = 30", "x*(x + 3) = S"))
            .Value!;

        check.Solutions.Single()["S"].ShouldBe(54);
        check.Unknowns.ShouldContain(u => u.Name == "S" && u.Meaning == "đại lượng phụ");
    }

    [Fact]
    public void Build_MultipleRoots_ListedWithOr()
    {
        var plan = new HomeworkPlanOutput(
            HomeworkPlanning.KindEquations,
            [new HomeworkPlanUnknown("x", "nghiệm", "any")],
            ["2*x^2 - 7*x + 3 = 0"],
            [new HomeworkPlanResult("Nghiệm", "x", "")]
        );

        var check = HomeworkPlanning.Build(plan).Value!;

        check.Results.Single().Values.ShouldBe([0.5, 3.0]);
        check.Describe().ShouldContain("x = 1/2 hoặc x = 3");
        check.Answer().ShouldStartWith(@"Nghiệm: $\frac{1}{2}$ hoặc $3$.");
        check.AnswerMentionsAll(@"$x_1 = 3$, $x_2 = \frac{1}{2}$").ShouldBeTrue();
        check.AnswerMentionsAll("$x = 3$").ShouldBeFalse();
    }

    [Fact]
    public void Build_Other_HasNothingToCheck()
    {
        var result = HomeworkPlanning.Build(new HomeworkPlanOutput("other", [], [], []));

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
        HomeworkPlanning
            .Validate(new HomeworkPlanOutput("other", null, null, null))
            .ShouldBeEmpty();
    }

    [Theory]
    [InlineData("proof", "kind")]
    [InlineData("equations", "cần ít nhất 1 ẩn")]
    public void Validate_BadKindOrEmpty(string kind, string fragment) =>
        HomeworkPlanning
            .Validate(new HomeworkPlanOutput(kind, [], [], []))
            .Single()
            .ShouldContain(fragment);

    [Theory]
    [InlineData("chiều rộng", "x", "x", "tên ẩn")]
    [InlineData("x", "2*(x + x + 3) == 30", "x", "equations[0]")]
    [InlineData("x", "2*(x + x + 3) = 30", "x*y", "dùng y chưa có")]
    [InlineData("x", "x + 10 = 4", "x", "không có nghiệm")]
    [InlineData("x", "2*(x + x + 3) = 30", "x / (x - 6)", "không tính được")]
    public void Validate_ReportsFixableErrors(
        string name,
        string equation,
        string expression,
        string fragment
    )
    {
        var plan = new HomeworkPlanOutput(
            HomeworkPlanning.KindEquations,
            [new HomeworkPlanUnknown(name, "chiều rộng (cm)", "positive")],
            [equation],
            [new HomeworkPlanResult("Kết quả", expression, "")]
        );

        HomeworkPlanning.Validate(plan).Single().ShouldContain(fragment);
    }

    [Fact]
    public void Validate_DuplicateUnknownAndMissingMeaning()
    {
        var duplicate = new HomeworkPlanOutput(
            HomeworkPlanning.KindEquations,
            [new HomeworkPlanUnknown("x", "a", "any"), new HomeworkPlanUnknown("x", "b", "any")],
            ["x = 1", "x = 1"],
            [new HomeworkPlanResult("x", "x", "")]
        );
        var noMeaning = duplicate with { Unknowns = [new HomeworkPlanUnknown("x", " ", "any")] };

        HomeworkPlanning.Validate(duplicate).Single().ShouldContain("hai lần");
        HomeworkPlanning.Validate(noMeaning).Single().ShouldContain("meaning");
    }

    [Fact]
    public void Spec_RetriesOnceAndCapsTokens()
    {
        HomeworkPlanning.PlanSpec.MaxRetries.ShouldBe(1);
        HomeworkPlanning.PlanSpec.MaxOutputTokens.ShouldBe(HomeworkPlanning.PlanMaxOutputTokens);
        HomeworkPlanning.PlanMessage("Đề A").ShouldContain("<de_bai>\nĐề A\n</de_bai>");
    }

    [Fact]
    public void HintsMessage_WithoutCheck_IsTheOldMessage() =>
        HomeworkPlanning.HintsMessage("Đề A", null).ShouldBe(HomeworkSchemas.HintsMessage("Đề A"));

    [Fact]
    public void HintsMessage_WithCheck_AddsVerifiedBlock()
    {
        var check = HomeworkPlanning.Build(Rectangle()).Value!;

        var message = HomeworkPlanning.HintsMessage("Đề A", check);

        message.ShouldContain("<de_bai>\nĐề A\n</de_bai>");
        message.ShouldContain("<ket_qua_may_tinh>");
        message.ShouldContain("Diện tích hình chữ nhật = 54 cm²");
    }

    // ===== Bộ điều phối hai lượt =====

    private const string PlanJson =
        """{"kind":"equations","unknowns":[{"name":"x","meaning":"chiều rộng (cm)","condition":"positive"}],"equations":["2*(x + x + 3) = 30"],"results":[{"label":"Diện tích hình chữ nhật","expression":"x*(x + 3)","unit":"cm²"}]}""";

    private static string HintsJson(string answer) =>
        $$"""{"requirements":["Tính diện tích"],"steps":[{"title":"Đặt ẩn","hint":"Gọi chiều rộng là $x$."},{"title":"Lập phương trình","hint":"Chu vi bằng bao nhiêu?"}],"answer":"{{answer}}"}""";

    private static (HomeworkHintsGenerator Generator, FakeAiBehavior Behavior) Create(
        string? modelId = null
    )
    {
        var behavior = new FakeAiBehavior();
        var settings = new AiSettings
        {
            Provider = AiProviderKind.Fake,
            HomeworkHintsModel = modelId,
        };
        var availability = new AiAvailability(
            settings,
            new FakeAiProbe(behavior),
            new FakeTimeProvider(),
            NullLogger<AiAvailability>.Instance
        );
        var structured = new StructuredGenerator(
            new FakeChatClient(behavior),
            availability,
            settings,
            TimeProvider.System,
            NullLogger<StructuredGenerator>.Instance
        );
        var prompts = Substitute.For<IPromptLibrary>();
        prompts
            .Get(PromptIds.HomeworkPlan)
            .Returns(new AiPrompt("homework-plan", 1, "LẬP MÔ HÌNH"));
        prompts.Get(PromptIds.HomeworkHints).Returns(new AiPrompt("homework-hints", 4, "GỢI Ý"));
        return (new HomeworkHintsGenerator(structured, prompts, settings), behavior);
    }

    [Fact]
    public async Task Generator_ModelAnswerRight_KeptAndChecked()
    {
        var (generator, behavior) = Create("qwen2.5:3b-instruct");
        behavior.EnqueueReplies(PlanJson, HintsJson("Diện tích là 54 cm²."));

        var result = await generator.GenerateAsync("Hình chữ nhật chu vi 30...", Ct);

        result.Value.AnswerChecked.ShouldBeTrue();
        result.Value.AnswerReplaced.ShouldBeFalse();
        result.Value.Output.Answer.ShouldBe("Diện tích là 54 cm².");
        behavior.CallCount.ShouldBe(2);
        // Lượt 2 nhận lời giải máy đã kiểm; cả hai lượt cùng model gợi ý.
        behavior.LastMessages![0].Text.ShouldBe("GỢI Ý");
        behavior.LastMessages[1].Text!.ShouldContain("<ket_qua_may_tinh>");
        behavior.LastMessages[1].Text!.ShouldContain("= 54 cm²");
        behavior.LastOptions!.ModelId.ShouldBe("qwen2.5:3b-instruct");
    }

    [Fact]
    public async Task Generator_ModelAnswerWrong_ReplacedByComputedAnswer()
    {
        var (generator, behavior) = Create();
        behavior.EnqueueReplies(PlanJson, HintsJson("Diện tích là 40 cm²."));

        var result = await generator.GenerateAsync("Hình chữ nhật chu vi 30...", Ct);

        result.Value.AnswerChecked.ShouldBeTrue();
        result.Value.AnswerReplaced.ShouldBeTrue();
        result.Value.Output.Answer.ShouldStartWith("Diện tích hình chữ nhật: $54$ cm².");
        result.Value.Output.Steps.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Generator_PlanUnsolvable_RetriesOnce_ThenHintsUnchecked()
    {
        var (generator, behavior) = Create();
        var bad = PlanJson.Replace("2*(x + x + 3) = 30", "x + 10 = 4", StringComparison.Ordinal);
        behavior.EnqueueReplies(bad, bad, HintsJson("Diện tích là 40 cm²."));

        var result = await generator.GenerateAsync("Hình chữ nhật chu vi 30...", Ct);

        behavior.CallCount.ShouldBe(3);
        result.Value.AnswerChecked.ShouldBeFalse();
        result.Value.Output.Answer.ShouldBe("Diện tích là 40 cm².");
        behavior.LastMessages![1].Text!.ShouldNotContain("<ket_qua_may_tinh>");
    }

    [Fact]
    public async Task Generator_PlanFixedOnRetry_IsChecked()
    {
        var (generator, behavior) = Create();
        var bad = PlanJson.Replace("2*(x + x + 3) = 30", "x + 10 = 4", StringComparison.Ordinal);
        behavior.EnqueueReplies(bad, PlanJson, HintsJson("Diện tích là 54 cm²."));

        var result = await generator.GenerateAsync("Hình chữ nhật chu vi 30...", Ct);

        behavior.CallCount.ShouldBe(3);
        result.Value.AnswerChecked.ShouldBeTrue();
    }

    [Fact]
    public async Task Generator_OtherKind_SkipsSolving()
    {
        var (generator, behavior) = Create();
        behavior.EnqueueReplies(
            """{"kind":"other","unknowns":[],"equations":[],"results":[]}""",
            HintsJson("Tam giác ABC cân tại A.")
        );

        var result = await generator.GenerateAsync("Chứng minh tam giác ABC cân", Ct);

        result.Value.AnswerChecked.ShouldBeFalse();
        result.Value.AnswerReplaced.ShouldBeFalse();
        behavior.LastMessages![1].Text!.ShouldNotContain("<ket_qua_may_tinh>");
    }

    [Fact]
    public async Task Generator_AiDownDuringPlan_ReturnsError_WithoutSecondCall()
    {
        var (generator, behavior) = Create();
        behavior.ThrowOnStart = new HttpRequestException("refused");

        var result = await generator.GenerateAsync("Hình chữ nhật chu vi 30...", Ct);

        result.Error!.Code.ShouldBe("ai.unavailable");
        behavior.CallCount.ShouldBe(1);
    }

    [Fact]
    public async Task Generator_OutputTokens_SumBothCalls()
    {
        var (generator, behavior) = Create();
        behavior.EnqueueReplies(PlanJson, HintsJson("Diện tích là 54 cm²."));

        var result = await generator.GenerateAsync("Hình chữ nhật chu vi 30...", Ct);

        // Bản giả không báo usage khi gọi không stream ⇒ StructuredGenerator ước lượng theo độ dài từng câu trả lời.
        var expected =
            TutorPlatform.Application.Ai.Chat.AssistantGenerator.EstimateTokens(PlanJson)
            + TutorPlatform.Application.Ai.Chat.AssistantGenerator.EstimateTokens(
                HintsJson("Diện tích là 54 cm².")
            );
        result.Value.OutputTokens.ShouldBe(expected);
    }
}
