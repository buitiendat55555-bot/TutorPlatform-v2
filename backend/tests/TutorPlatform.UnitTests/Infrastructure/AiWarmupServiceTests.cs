using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TutorPlatform.Infrastructure.Ai;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>Khởi động nóng (ADR 0020): đúng num_ctx, mồi prompt hệ thống, nạp luôn model embedding, tôn trọng cờ tắt.</summary>
public class AiWarmupServiceTests
{
    private static readonly FileSystemPromptLibrary Library = new(Options.Create(new AiOptions()));

    private static async Task<StubHttpHandler> RunAsync(AiOptions options)
    {
        var handler = new StubHttpHandler((_, _) => StubHttpHandler.Json(HttpStatusCode.OK, "{}"));
        var service = new AiWarmupService(
            new BaseAddressFactory(handler),
            Options.Create(options),
            Library,
            NullLogger<AiWarmupService>.Instance
        );
        await service.StartAsync(TestContext.Current.CancellationToken);
        await service.ExecuteTask!;
        return handler;
    }

    [Fact]
    public async Task Warmup_PrimesSystemPrompt_WithSameContextAndKeepAlive_ThenLoadsEmbeddingModel()
    {
        var handler = await RunAsync(new AiOptions { ContextTokens = 3072, KeepAlive = "20m" });

        handler.Calls.Count.ShouldBe(2);
        handler.Calls[0].Request.RequestUri!.AbsolutePath.ShouldEndWith("api/chat");
        using var chat = JsonDocument.Parse(handler.Calls[0].Body);
        var root = chat.RootElement;
        root.GetProperty("keep_alive").GetString().ShouldBe("20m");
        root.GetProperty("options").GetProperty("num_ctx").GetInt32().ShouldBe(3072);
        root.GetProperty("options").GetProperty("num_predict").GetInt32().ShouldBe(1);
        var system = root.GetProperty("messages")[0];
        system.GetProperty("role").GetString().ShouldBe("system");
        system.GetProperty("content").GetString().ShouldBe(Library.Get("system-tutor").Content);

        handler.Calls[1].Request.RequestUri!.AbsolutePath.ShouldEndWith("api/embed");
        using var embed = JsonDocument.Parse(handler.Calls[1].Body);
        embed.RootElement.GetProperty("model").GetString().ShouldBe("nomic-embed-text");
        embed.RootElement.GetProperty("keep_alive").GetString().ShouldBe("20m");
    }

    [Fact]
    public async Task Warmup_Disabled_SendsNothing()
    {
        var handler = await RunAsync(new AiOptions { WarmupOnStartup = false });

        handler.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Warmup_ChatFailure_DoesNotStopEmbeddingWarmup()
    {
        var handler = new StubHttpHandler(
            (request, _) =>
                request.RequestUri!.AbsolutePath.EndsWith("api/chat", StringComparison.Ordinal)
                    ? throw new HttpRequestException("down")
                    : StubHttpHandler.Json(HttpStatusCode.OK, "{}")
        );
        var service = new AiWarmupService(
            new BaseAddressFactory(handler),
            Options.Create(new AiOptions()),
            Library,
            NullLogger<AiWarmupService>.Instance
        );

        await service.StartAsync(TestContext.Current.CancellationToken);
        await service.ExecuteTask!;

        handler.Calls.Count.ShouldBe(2);
    }
}

/// <summary>Client có <c>BaseAddress</c> như HttpClient "ollama" thật (đường tương đối <c>api/chat</c>).</summary>
internal sealed class BaseAddressFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri("http://localhost:11434/") };
}
