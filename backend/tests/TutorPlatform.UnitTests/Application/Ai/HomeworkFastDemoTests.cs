using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Fake;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Đợt 5: chế độ "demo nhanh" cho gợi ý bài tập — cấu hình AI:Homework chọn model 3B, mặc định vẫn 7B.</summary>
public class HomeworkFastDemoTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Default_UsesChatModel()
    {
        new AiOptions().ToSettings().HomeworkHintsModel.ShouldBeNull();
    }

    [Fact]
    public void FastDemo_Ollama_UsesFastModel()
    {
        var options = new AiOptions { Homework = { FastDemo = true } };

        options.ToSettings().HomeworkHintsModel.ShouldBe("qwen2.5:3b-instruct");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void FastDemo_BlankFastModel_FailsAtStartup(string model)
    {
        var options = new AiOptions { Homework = { FastDemo = true, FastModel = model } };

        var result = new AiOptionsValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("AI:Homework:FastModel");
    }

    [Fact]
    public void FastDemo_Off_BlankFastModel_Ignored() =>
        new AiOptionsValidator()
            .Validate(null, new AiOptions { Homework = { FastModel = "" } })
            .Succeeded.ShouldBeTrue();

    [Theory]
    [InlineData("Fake")]
    [InlineData("Disabled")]
    public void FastDemo_OtherProvider_Ignored(string provider)
    {
        var options = new AiOptions { Provider = provider, Homework = { FastDemo = true } };

        options.ToSettings().HomeworkHintsModel.ShouldBeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("qwen2.5:3b-instruct")]
    public async Task StructuredGenerator_PassesModelId(string? modelId)
    {
        var behavior = new FakeAiBehavior();
        var settings = new AiSettings { Provider = AiProviderKind.Fake };
        var time = new FakeTimeProvider();
        var availability = new AiAvailability(
            settings,
            new FakeAiProbe(behavior),
            time,
            NullLogger<AiAvailability>.Instance
        );
        var generator = new StructuredGenerator(
            new FakeChatClient(behavior),
            availability,
            settings,
            TimeProvider.System,
            NullLogger<StructuredGenerator>.Instance
        );
        behavior.Reply =
            "{\"questions\":["
            + string.Join(
                ',',
                Enumerable.Repeat(
                    "{\"question\":\"Đạo hàm của x^2?\",\"options\":[\"2x\",\"x\",\"0\",\"1\"],\"correctIndex\":0,\"explanation\":\"Luỹ thừa.\"}",
                    3
                )
            )
            + "]}";
        var spec = new StructuredSpec<QuizDto>(
            StudySchemas.QuizName,
            "quiz",
            StudySchemas.Quiz,
            StructuredValidation.FromValidator(new QuizDtoValidator(0, 3, 5))
        );

        var result = await generator.GenerateAsync(
            [new ChatMessage(ChatRole.User, "tạo quiz")],
            spec,
            Ct,
            modelId
        );

        result.IsSuccess.ShouldBeTrue();
        behavior.LastOptions.ShouldNotBeNull().ModelId.ShouldBe(modelId);
    }
}
