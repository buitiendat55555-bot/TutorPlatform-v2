using System.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Infrastructure.Ai;

namespace TutorPlatform.AiEvalTests;

/// <summary>
/// Khói với Ollama thật: stream tiếng Việt, đo TTFT và tốc độ token, kiểm tra Ollama báo đủ model và embedding đúng 768 chiều.
/// Chạy: <c>RUN_AI_TESTS=1 dotnet test backend/tests/TutorPlatform.AiEvalTests --filter "Category=AI"</c>.
/// </summary>
[Trait("Category", "AI")]
public class OllamaSmokeTests(ITestOutputHelper output)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ServiceProvider Build()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?> { ["AI:WarmupOnStartup"] = "false" }
            )
            .AddEnvironmentVariables()
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLocalAi(configuration);
        return services.BuildServiceProvider();
    }

    [AiFact]
    public async Task Ollama_ReportsReachableWithBothModels()
    {
        await using var provider = Build();

        var snapshot = await provider.GetRequiredService<IAiAvailability>().GetAsync(Ct);

        output.WriteLine(
            $"provider={snapshot.Provider} chat={snapshot.ChatModel} reachable={snapshot.Reachable} chatReady={snapshot.ChatModelReady} embedReady={snapshot.EmbeddingModelReady}"
        );
        snapshot.Reachable.ShouldBeTrue("Ollama chưa chạy ở AI:Endpoint.");
        snapshot.ChatModelReady.ShouldBeTrue($"Chưa tải model {snapshot.ChatModel}.");
        snapshot.EmbeddingModelReady.ShouldBeTrue($"Chưa tải model {snapshot.EmbeddingModel}.");
    }

    [AiFact]
    public async Task Chat_StreamsVietnamese_MeasuresTtft()
    {
        await using var provider = Build();
        var chat = provider.GetRequiredService<IChatClient>();
        var settings = provider.GetRequiredService<AiSettings>();
        var prompts = provider.GetRequiredService<IPromptLibrary>();
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, prompts.Get(PromptIds.SystemTutor).Content),
            new(ChatRole.User, "Đạo hàm của hàm số y = x^2 là gì? Trả lời ngắn gọn."),
        };

        var clock = Stopwatch.StartNew();
        TimeSpan? firstToken = null;
        var text = new System.Text.StringBuilder();
        var chunks = 0;
        await foreach (
            var update in chat.GetStreamingResponseAsync(
                messages,
                new ChatOptions
                {
                    Temperature = (float)settings.Temperature,
                    MaxOutputTokens = 200,
                },
                Ct
            )
        )
        {
            if (!string.IsNullOrEmpty(update.Text))
            {
                firstToken ??= clock.Elapsed;
                text.Append(update.Text);
                chunks++;
            }
        }

        clock.Stop();
        output.WriteLine($"model={settings.ChatModel} TTFT={firstToken?.TotalMilliseconds:F0} ms");
        output.WriteLine(
            $"tổng={clock.Elapsed.TotalSeconds:F1} s, {chunks} đoạn, {text.Length} ký tự"
        );
        output.WriteLine($"trả lời: {text}");
        Console.WriteLine(
            $"[AI-SMOKE] model={settings.ChatModel} ttftMs={firstToken?.TotalMilliseconds:F0} totalMs={clock.Elapsed.TotalMilliseconds:F0} chunks={chunks}"
        );

        firstToken.ShouldNotBeNull("Không nhận được token nào.");
        firstToken.Value.ShouldBeLessThan(settings.FirstTokenTimeout);
        text.ToString().ShouldNotBeNullOrWhiteSpace();
        chunks.ShouldBeGreaterThan(1, "Không stream: chỉ nhận một đoạn duy nhất.");
        text.ToString().ShouldContain("2x", Case.Insensitive);
    }

    [AiFact]
    public async Task Embedding_Returns768Dimensions()
    {
        await using var provider = Build();
        var embeddings = provider.GetRequiredService<
            IEmbeddingGenerator<string, Embedding<float>>
        >();

        var result = await embeddings.GenerateAsync(
            ["search_query: đạo hàm của hàm số là gì"],
            cancellationToken: Ct
        );

        result.Count.ShouldBe(1);
        result[0].Vector.Length.ShouldBe(768);
    }
}
