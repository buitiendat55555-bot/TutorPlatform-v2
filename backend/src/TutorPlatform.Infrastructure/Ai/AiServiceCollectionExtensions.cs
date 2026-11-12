using System.Net.Http.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OllamaSharp;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Infrastructure.Ai.Fake;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>Đăng ký trợ giảng AI cục bộ (ADR 0012): chỉ phụ thuộc <see cref="IChatClient"/> và <c>IEmbeddingGenerator</c>.</summary>
public static class AiServiceCollectionExtensions
{
    /// <summary>Tên HttpClient tới Ollama (có chốt chặn chỉ tới <c>AI:Endpoint</c>).</summary>
    public const string HttpClientName = "ollama";

    /// <summary>Tag health check của AI.</summary>
    public const string HealthTag = "ai";

    public static IServiceCollection AddLocalAi(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<AiOptions>()
            .BindConfiguration(AiOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<AiOptions>, AiOptionsValidator>()
        );
        services.TryAddSingleton(sp =>
            sp.GetRequiredService<IOptions<AiOptions>>().Value.ToSettings()
        );
        services.TryAddSingleton(TimeProvider.System);

        // Chọn cách nối theo provider lúc đăng ký; giá trị lạ vẫn dừng app khi khởi động qua AiOptionsValidator.
        var kind = Enum.TryParse<AiProviderKind>(
            configuration[$"{AiOptions.SectionName}:Provider"] ?? nameof(AiProviderKind.Ollama),
            out var parsed
        )
            ? parsed
            : AiProviderKind.Disabled;

        switch (kind)
        {
            case AiProviderKind.Ollama:
                AddOllama(services);
                break;
            case AiProviderKind.Fake:
                // AI:Fake:TokenDelayMs đặt độ trễ mặc định giữa các từ (E2E/demo thấy luồng chảy); Reset() trả về giá trị này.
                services.TryAddSingleton(sp => new FakeAiBehavior(
                    TimeSpan.FromMilliseconds(
                        sp.GetRequiredService<IOptions<AiOptions>>().Value.Fake.TokenDelayMs
                    )
                ));
                services.TryAddSingleton<FakeChatClient>();
                services.AddChatClient(sp => sp.GetRequiredService<FakeChatClient>());
                services.AddEmbeddingGenerator(sp => new FakeEmbeddingGenerator(
                    sp.GetRequiredService<FakeAiBehavior>()
                ));
                services.TryAddSingleton<IAiProbe, FakeAiProbe>();
                services.TryAddSingleton<Application.Ai.Speech.ISpeechToText, FakeSpeechToText>();
                break;
            default:
                services.TryAddSingleton<
                    Application.Ai.Speech.ISpeechToText,
                    Speech.WhisperSpeechToText
                >();
                services.AddChatClient(_ => new DisabledChatClient());
                services.AddEmbeddingGenerator(_ => new DisabledEmbeddingGenerator());
                services.TryAddSingleton<IAiProbe, DisabledAiProbe>();
                break;
        }

        services.TryAddSingleton<IAiAvailability, AiAvailability>();
        services.TryAddSingleton<IAiConcurrencyGate, AiConcurrencyGate>();
        services.TryAddSingleton<IPromptLibrary, FileSystemPromptLibrary>();
        services.TryAddSingleton<
            TutorPlatform.Application.Ai.Safety.IModerationData,
            FileModerationData
        >();
        services.TryAddScoped<TutorPlatform.Application.Ai.Usage.IAiUsageStore, AiUsageStore>();
        services.TryAddSingleton<
            TutorPlatform.Application.Ai.Documents.IDocumentTextExtractor,
            Documents.DocumentTextExtractor
        >();
        services.TryAddScoped<
            TutorPlatform.Application.Ai.Documents.IDocumentChunkStore,
            Documents.PgVectorDocumentChunkStore
        >();
        services.TryAddScoped<
            TutorPlatform.Application.Ai.Documents.IDocumentClaimer,
            Documents.PgDocumentClaimer
        >();
        services.TryAddScoped<
            TutorPlatform.Application.Ai.Rag.IRagRetriever,
            Documents.PgVectorRetriever
        >();
        services.TryAddScoped<
            TutorPlatform.Application.Ai.Matching.ITutorEmbeddingStore,
            Matching.PgTutorEmbeddingStore
        >();
        services.TryAddScoped<
            TutorPlatform.Application.Ai.Matching.ITutorVectorSearch,
            Matching.PgVectorTutorSearch
        >();
        services.AddHostedService<Documents.DocumentIngestionWorker>();
        services.AddHostedService<Matching.TutorEmbeddingSyncWorker>();
        services.AddHostedService<AiStartupCheck>();
        if (kind == AiProviderKind.Ollama)
        {
            services.AddHostedService<AiWarmupService>();
        }

        services
            .AddHealthChecks()
            .AddCheck<AiHealthCheck>("ai", failureStatus: HealthStatus.Degraded, tags: [HealthTag]);
        return services;
    }

    private static void AddOllama(IServiceCollection services)
    {
        services.TryAddSingleton<Application.Ai.Speech.ISpeechToText, Speech.WhisperSpeechToText>();
        services
            .AddHttpClient(HttpClientName)
            .ConfigureHttpClient(
                (sp, http) =>
                {
                    var options = sp.GetRequiredService<IOptions<AiOptions>>().Value;
                    http.BaseAddress = EndpointUri(options.Endpoint);
                    ApplyEndpointHeaders(http, options.EndpointHeaders);
                    // Stream dài: thời hạn do CancellationTokenSource của từng lượt sinh quyết định (AssistantGenerator).
                    http.Timeout = Timeout.InfiniteTimeSpan;
                }
            )
            .ConfigurePrimaryHttpMessageHandler(() =>
                new SocketsHttpHandler
                {
                    ConnectTimeout = TimeSpan.FromSeconds(5),
                    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                    AllowAutoRedirect = false,
                }
            )
            .AddHttpMessageHandler(sp => new LocalOnlyGuardHandler(
                EndpointUri(sp.GetRequiredService<IOptions<AiOptions>>().Value.Endpoint)
            ));

        // Không UseFunctionInvocation (không cấp tool cho model ⇒ prompt injection không có gì để "gọi") và không UseLogging
        // (LoggingChatClient ghi nội dung ở mức Trace) — xem ADR 0012.
        services.AddChatClient(sp =>
        {
            var options = sp.GetRequiredService<IOptions<AiOptions>>().Value;
            var http = sp.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName);
            return new OllamaDefaultsChatClient(
                new OllamaApiClient(http, options.ChatModel),
                options.ChatModel,
                options.ContextTokens,
                options.KeepAlive
            );
        });
        services.AddEmbeddingGenerator(sp =>
        {
            var options = sp.GetRequiredService<IOptions<AiOptions>>().Value;
            var http = sp.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName);
            return new OllamaApiClient(http, options.EmbeddingModel);
        });
        services.TryAddSingleton<IAiProbe, OllamaProbe>();
    }

    /// <summary>Gắn header xác thực cấu hình ở <c>AI:EndpointHeaders</c> vào mọi yêu cầu của client (chỉ tới endpoint đã cấu hình nhờ <see cref="LocalOnlyGuardHandler"/>).</summary>
    public static void ApplyEndpointHeaders(
        HttpClient http,
        IReadOnlyDictionary<string, string> headers
    )
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(headers);
        foreach (var (name, value) in headers)
        {
            http.DefaultRequestHeaders.Remove(name);
            http.DefaultRequestHeaders.TryAddWithoutValidation(name, value);
        }
    }

    /// <summary>Endpoint có dấu <c>/</c> cuối để URL tương đối (<c>api/tags</c>) ghép đúng.</summary>
    internal static Uri EndpointUri(string endpoint) =>
        new(endpoint.EndsWith('/') ? endpoint : endpoint + "/", UriKind.Absolute);
}

/// <summary>Thăm dò khi AI tắt: không có gì để gọi.</summary>
public sealed class DisabledAiProbe : IAiProbe
{
    public Task<AiProbeResult> ProbeAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new AiProbeResult(false, false, false));
}

/// <summary>
/// Health check AI: Healthy khi tắt có chủ đích hoặc sẵn sàng; <b>Degraded</b> (không Unhealthy) khi Ollama tắt/thiếu model để
/// <c>/health</c> vẫn trả 200 — AI chỉ là một phần của hệ thống.
/// </summary>
public sealed class AiHealthCheck(IAiAvailability availability) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        var s = await availability.GetAsync(cancellationToken);
        if (!s.Enabled)
        {
            return HealthCheckResult.Healthy("AI tắt theo cấu hình.");
        }

        if (s.CircuitOpen)
        {
            return HealthCheckResult.Degraded("Ngắt mạch AI đang mở.");
        }

        if (!s.Reachable)
        {
            return HealthCheckResult.Degraded("Không gọi được máy chạy mô hình.");
        }

        return s.ChatModelReady && s.EmbeddingModelReady
            ? HealthCheckResult.Healthy("Sẵn sàng.")
            : HealthCheckResult.Degraded("Thiếu model chat hoặc embedding.");
    }
}

/// <summary>Nạp thư viện prompt lúc khởi động: thiếu file ⇒ app dừng (không đợi tới lúc người dùng hỏi).</summary>
public sealed class AiStartupCheck(IServiceProvider services) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _ = services.GetRequiredService<IPromptLibrary>();
        _ = services.GetRequiredService<TutorPlatform.Application.Ai.Safety.IModerationData>();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>
/// Gửi một yêu cầu <c>/api/chat</c> không có tin nhắn để Ollama nạp model vào bộ nhớ (kèm <c>keep_alive</c>) — giảm TTFT
/// của câu hỏi đầu tiên. Chạy nền, lỗi chỉ ghi log, không chặn khởi động.
/// </summary>
public sealed class AiWarmupService(
    IHttpClientFactory httpClients,
    IOptions<AiOptions> options,
    ILogger<AiWarmupService> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = options.Value;
        if (!o.WarmupOnStartup)
        {
            return;
        }

        try
        {
            using var http = httpClients.CreateClient(AiServiceCollectionExtensions.HttpClientName);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(o.FirstTokenTimeoutSeconds));
            using var response = await http.PostAsJsonAsync(
                "api/chat",
                new { model = o.ChatModel, keep_alive = o.KeepAlive },
                timeout.Token
            );
            AiLog.WarmedUp(logger, response.StatusCode);
        }
        catch (Exception ex)
            when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            var exceptionType = ex.GetType().Name;
            AiLog.WarmupFailed(logger, exceptionType);
        }
    }
}
