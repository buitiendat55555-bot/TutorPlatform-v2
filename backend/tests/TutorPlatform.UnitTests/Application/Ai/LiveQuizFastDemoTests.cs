using TutorPlatform.Infrastructure.Ai;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>
/// Đợt 19: chế độ demo nhanh cho kiểm tra nhanh trong lớp — <c>AI:LiveQuiz</c> chọn model 3B, mặc định vẫn 7B
/// (model chat). Chỉ Ollama; bật mà tên model rỗng thì API không khởi động.
/// </summary>
public class LiveQuizFastDemoTests
{
    [Fact]
    public void Default_UsesChatModel() =>
        new AiOptions().ToSettings().LiveQuizModel.ShouldBeNull();

    [Fact]
    public void FastDemo_Ollama_UsesFastModel()
    {
        var options = new AiOptions { LiveQuiz = { FastDemo = true } };

        var settings = options.ToSettings();

        settings.LiveQuizModel.ShouldBe("qwen2.5:3b-instruct");
        // Cờ riêng: không kéo theo gợi ý bài tập hay bài ôn.
        settings.HomeworkHintsModel.ShouldBeNull();
        settings.SessionReviewModel.ShouldBeNull();
    }

    [Fact]
    public void OtherFastFlags_DoNotChangeLiveQuiz()
    {
        var options = new AiOptions
        {
            Homework = { FastDemo = true },
            Review = { FastDemo = true },
        };

        options.ToSettings().LiveQuizModel.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void FastDemo_BlankFastModel_FailsAtStartup(string model)
    {
        var options = new AiOptions { LiveQuiz = { FastDemo = true, FastModel = model } };

        var result = new AiOptionsValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("AI:LiveQuiz:FastModel");
    }

    [Fact]
    public void FastDemo_Off_BlankFastModel_Ignored() =>
        new AiOptionsValidator()
            .Validate(null, new AiOptions { LiveQuiz = { FastModel = "" } })
            .Succeeded.ShouldBeTrue();

    [Theory]
    [InlineData("Fake")]
    [InlineData("Disabled")]
    public void FastDemo_OtherProvider_Ignored(string provider)
    {
        var options = new AiOptions { Provider = provider, LiveQuiz = { FastDemo = true } };

        options.ToSettings().LiveQuizModel.ShouldBeNull();
    }
}
