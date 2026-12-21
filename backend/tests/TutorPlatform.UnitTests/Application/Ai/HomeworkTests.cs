using System.Net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Homework;
using TutorPlatform.Infrastructure.Ai;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Chụp bài tập (Đợt 4): nhận dạng ảnh theo byte, làm sạch đề đọc được, kiểm đầu ra gợi ý, bộ đọc ảnh qua IChatClient.</summary>
public class HomeworkTests
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE1 }, "image/jpeg")]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, "image/png")]
    [InlineData(
        new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50 },
        "image/webp"
    )]
    [InlineData(new byte[] { 0x3C, 0x73, 0x76, 0x67, 0x20, 0x6F, 0x6E, 0x6C }, null)]
    [InlineData(new byte[] { 0x89, 0x50 }, null)]
    [InlineData(new byte[0], null)]
    public void MediaType_SniffsMagicBytes(byte[] data, string? expected) =>
        HomeworkImage.MediaType(data).ShouldBe(expected);

    [Theory]
    [InlineData("  Bài 1. Tính $2+3$.  ", "Bài 1. Tính $2+3$.")]
    [InlineData("```latex\nBài 2:\n\n\n$x^2=4$\n```", "Bài 2:\n$x^2=4$")]
    [InlineData("KHONG_CO_DE", "")]
    [InlineData("Không có đề. khong_co_de", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void CleanProblem_StripsFencesBlankLinesAndNoProblemMarker(
        string? raw,
        string expected
    ) => HomeworkImage.CleanProblem(raw).ShouldBe(expected);

    [Fact]
    public void CleanProblem_TruncatesToMax() =>
        HomeworkImage
            .CleanProblem(new string('a', 2500))
            .Length.ShouldBe(HomeworkLimits.ProblemMax);

    [Fact]
    public void HintsValidator_RequiresTwoToSixStepsAndAnswer()
    {
        var validate = HomeworkSchemas.HintsSpec.Validate;
        HomeworkStepDto Step(int i) => new($"Bước {i}", "Bạn thử xem?");
        string[] Req = ["Giải phương trình"];

        validate(new HomeworkHintsOutput(Req, [Step(1), Step(2)], "$x = 1$")).ShouldBeEmpty();
        validate(new HomeworkHintsOutput(Req, [Step(1)], "$x = 1$")).ShouldNotBeEmpty();
        validate(new HomeworkHintsOutput(Req, [.. Enumerable.Range(1, 7).Select(Step)], "$x = 1$"))
            .ShouldNotBeEmpty();
        validate(new HomeworkHintsOutput(Req, [Step(1), Step(2)], " ")).ShouldNotBeEmpty();
        validate(new HomeworkHintsOutput(Req, [Step(1), new HomeworkStepDto("", "x")], "a"))
            .ShouldNotBeEmpty();
        validate(new HomeworkHintsOutput(Req, null!, "a")).ShouldNotBeEmpty();
        validate(new HomeworkHintsOutput([], [Step(1), Step(2)], "a")).ShouldNotBeEmpty();
        validate(new HomeworkHintsOutput(["  "], [Step(1), Step(2)], "a")).ShouldNotBeEmpty();
    }

    [Fact]
    public void NormalizeLatex_TriangleBecomesDelta_AndSpecCapsTokens()
    {
        HomeworkSchemas
            .NormalizeLatex(@"$\triangle = b^2 - 4ac$")
            .ShouldBe(@"$\Delta = b^2 - 4ac$");
        HomeworkSchemas.HintsSpec.MaxOutputTokens.ShouldBe(HomeworkLimits.HintsMaxOutputTokens);
    }

    [Fact]
    public void HintsMessage_WrapsProblemInDataTag() =>
        HomeworkSchemas
            .HintsMessage("Giải $x+1=2$")
            .ShouldContain("<de_bai>\nGiải $x+1=2$\n</de_bai>");

    private sealed class CapturingClient(Func<Exception?> fail, string reply) : IChatClient
    {
        public ChatOptions? Options { get; private set; }
        public List<ChatMessage> Messages { get; } = [];

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            Options = options;
            Messages.AddRange(messages);
            if (fail() is { } error)
            {
                throw error;
            }

            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, reply)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }

    private static (ChatImageTextReader Reader, IAiAvailability Availability) Reader(
        IChatClient client,
        AiProviderKind provider = AiProviderKind.Ollama
    )
    {
        var availability = Substitute.For<IAiAvailability>();
        var prompts = Substitute.For<IPromptLibrary>();
        prompts.Get(PromptIds.HomeworkRead).Returns(new AiPrompt("homework-read", 1, "chép đề"));
        var settings = new AiSettings
        {
            Provider = provider,
            Vision = new AiVisionSettings { Model = "qwen2.5vl:3b", MaxOutputTokens = 321 },
        };
        return (
            new ChatImageTextReader(
                client,
                availability,
                prompts,
                settings,
                NullLogger<ChatImageTextReader>.Instance
            ),
            availability
        );
    }

    [Fact]
    public async Task Reader_Ollama_SwitchesToVisionModel_AndSendsImageAsDataContent()
    {
        var client = new CapturingClient(() => null, "Bài 3. $2x^2 - 7x + 3 = 0$");
        var (reader, availability) = Reader(client);

        var result = await reader.ReadAsync(new byte[] { 0xFF, 0xD8, 0xFF }, "image/jpeg", Ct);

        result.Value.ShouldBe("Bài 3. $2x^2 - 7x + 3 = 0$");
        client.Options!.ModelId.ShouldBe("qwen2.5vl:3b");
        client.Options.MaxOutputTokens.ShouldBe(321);
        client.Options.Temperature.ShouldBe(0f);
        // Đợt 10: dỡ model thị giác ngay sau khi đọc để model soạn gợi ý có trọn GPU.
        client.Options.AdditionalProperties![OllamaDefaultsChatClient.KeepAliveKey].ShouldBe("0");
        client.Messages[0].Text.ShouldBe("chép đề");
        var image = client.Messages[1].Contents.OfType<DataContent>().Single();
        image.MediaType.ShouldBe("image/jpeg");
        image.Data.Length.ShouldBe(3);
        availability.Received(1).ReportSuccess();
    }

    [Fact]
    public async Task Reader_NonOllama_KeepsProviderModel()
    {
        var client = new CapturingClient(() => null, "đề");
        var (reader, _) = Reader(client, AiProviderKind.Gemini);

        await reader.ReadAsync(new byte[] { 0xFF, 0xD8, 0xFF }, "image/jpeg", Ct);

        client.Options!.ModelId.ShouldBeNull();
        client.Options.AdditionalProperties.ShouldBeNull();
    }

    [Fact]
    public async Task Reader_ModelMissing_IsVisionUnavailable_NotAConnectionFailure()
    {
        var client = new CapturingClient(
            () =>
                new HttpRequestException(
                    "model \"qwen2.5vl:3b\" not found, try pulling it first",
                    null,
                    HttpStatusCode.NotFound
                ),
            ""
        );
        var (reader, availability) = Reader(client);

        var result = await reader.ReadAsync(new byte[] { 1 }, "image/png", Ct);

        result.Error!.Code.ShouldBe("ai.vision_unavailable");
        availability.DidNotReceive().ReportConnectionFailure();
    }

    [Fact]
    public async Task Reader_ConnectionLost_IsUnavailable_AndReportsBreaker()
    {
        var client = new CapturingClient(() => new HttpRequestException("refused"), "");
        var (reader, availability) = Reader(client);

        var result = await reader.ReadAsync(new byte[] { 1 }, "image/png", Ct);

        result.Error!.Code.ShouldBe("ai.unavailable");
        availability.Received(1).ReportConnectionFailure();
    }

    [Fact]
    public void IsModelMissing_RecognisesOllamaMessageInInnerException() =>
        ChatImageTextReader
            .IsModelMissing(
                new InvalidOperationException(
                    "x",
                    new InvalidOperationException("model 'qwen2.5vl:3b' not found")
                )
            )
            .ShouldBeTrue();
}
