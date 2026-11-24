using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;

#pragma warning disable OPENAI001 // ReasoningEffortLevel còn "evaluation" nhưng là cách duy nhất đặt mức suy luận

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>Dựng client Gemini (điểm cuối tương thích OpenAI) cho chat và embedding. Khoá API chỉ nằm trong header, không ghi log.</summary>
public static class GeminiClientFactory
{
    public const string HttpClientName = "gemini";

    public static OpenAIClient Create(AiOptions options, HttpClient http, int? retries = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(http);
        var clientOptions = new OpenAIClientOptions
        {
            Endpoint = new Uri(BaseUrl(options)),
            Transport = new HttpClientPipelineTransport(http),
            // Gemini hay trả 429/503 tạm thời (gói miễn phí): để SDK thử lại có backoff.
            RetryPolicy = new ClientRetryPolicy(retries ?? options.Gemini.MaxRetries),
        };
        return new OpenAIClient(new ApiKeyCredential(options.Gemini.ApiKey), clientOptions);
    }

    public static string BaseUrl(AiOptions options) =>
        options.Gemini.BaseUrl.EndsWith('/')
            ? options.Gemini.BaseUrl
            : options.Gemini.BaseUrl + "/";

    public static IChatClient CreateChat(AiOptions options, HttpClient http)
    {
        // Chat: lỗi tạm thời đi sang model dự phòng ngay (ít thử lại tại chỗ) để không treo hàng chục giây.
        var client = Create(options, http, retries: 1);
        var models = new[] { options.ChatModel }
            .Concat(options.Gemini.FallbackChatModels)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.Ordinal)
            .Select(m =>
                (IChatClient)new GeminiDefaultsChatClient(client.GetChatClient(m).AsIChatClient())
            )
            .ToList();
        return models.Count == 1 ? models[0] : new GeminiFallbackChatClient(models);
    }

    public static IEmbeddingGenerator<string, Embedding<float>> CreateEmbedding(
        AiOptions options,
        HttpClient http
    ) =>
        Create(options, http)
            .GetEmbeddingClient(options.EmbeddingModel)
            .AsIEmbeddingGenerator(options.EmbeddingDimensions);
}

/// <summary>
/// Chuỗi model dự phòng: model Gemini hay trả 503 (quá tải) hoặc 429/404 (hết hạn mức, ngừng cấp). Khi lỗi tạm thời xảy ra
/// TRƯỚC khi có token đầu tiên, thử model kế tiếp; lỗi khác (và lỗi sau khi đã có token) ném ra như thường.
/// </summary>
public sealed class GeminiFallbackChatClient(IReadOnlyList<IChatClient> clients) : IChatClient
{
    /// <summary>Số vòng duyệt cả chuỗi model (có nghỉ ngắn giữa các vòng) trước khi bỏ cuộc.</summary>
    private const int Rounds = 2;

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        var list =
            messages as IReadOnlyList<Microsoft.Extensions.AI.ChatMessage> ?? messages.ToList();
        for (var i = 0; ; i++)
        {
            try
            {
                return await clients[i % clients.Count]
                    .GetResponseAsync(list, options, cancellationToken);
            }
            catch (Exception ex)
                when (i < clients.Count * Rounds - 1
                    && IsTransient(ex)
                    && !cancellationToken.IsCancellationRequested
                )
            {
                await PauseAtRoundEndAsync(i, cancellationToken);
            }
        }
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages,
        ChatOptions? options = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation]
            CancellationToken cancellationToken = default
    )
    {
        var list =
            messages as IReadOnlyList<Microsoft.Extensions.AI.ChatMessage> ?? messages.ToList();
        for (var i = 0; ; i++)
        {
            var enumerator = clients[i % clients.Count]
                .GetStreamingResponseAsync(list, options, cancellationToken)
                .GetAsyncEnumerator(cancellationToken);
            try
            {
                bool has;
                try
                {
                    has = await enumerator.MoveNextAsync();
                }
                catch (Exception ex)
                    when (i < clients.Count * Rounds - 1
                        && IsTransient(ex)
                        && !cancellationToken.IsCancellationRequested
                    )
                {
                    await PauseAtRoundEndAsync(i, cancellationToken);
                    continue;
                }

                while (has)
                {
                    yield return enumerator.Current;
                    has = await enumerator.MoveNextAsync();
                }

                yield break;
            }
            finally
            {
                await enumerator.DisposeAsync();
            }
        }
    }

    private Task PauseAtRoundEndAsync(int attempt, CancellationToken cancellationToken) =>
        (attempt + 1) % clients.Count == 0
            ? Task.Delay(TimeSpan.FromSeconds(1.5), cancellationToken)
            : Task.CompletedTask;

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this)
            ? this
            : clients[0].GetService(serviceType, serviceKey);

    public void Dispose()
    {
        foreach (var c in clients)
        {
            c.Dispose();
        }
    }

    private static bool IsTransient(Exception ex) =>
        ex
            is ClientResultException { Status: 429 or 404 or 500 or 502 or 503 or 504 }
                or HttpRequestException;
}

/// <summary>
/// Đặt mức suy luận thấp cho Gemini: các model "thinking" tính token suy luận vào trần đầu ra, làm câu trả lời bị cắt hoặc rỗng
/// với trần token nhỏ của chat/quiz. Mức thấp giữ độ trễ ngắn và trần token dùng được cho câu trả lời.
/// </summary>
public sealed class GeminiDefaultsChatClient(IChatClient inner) : DelegatingChatClient(inner)
{
    public override Task<ChatResponse> GetResponseAsync(
        IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    ) => base.GetResponseAsync(messages, WithDefaults(options), cancellationToken);

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    ) => base.GetStreamingResponseAsync(messages, WithDefaults(options), cancellationToken);

    private static ChatOptions WithDefaults(ChatOptions? options)
    {
        var o = options?.Clone() ?? new ChatOptions();
        var previous = o.RawRepresentationFactory;
        o.RawRepresentationFactory = client =>
        {
            var raw =
                previous?.Invoke(client) as ChatCompletionOptions ?? new ChatCompletionOptions();
            raw.ReasoningEffortLevel ??= ChatReasoningEffortLevel.Low;
            return raw;
        };
        return o;
    }
}

/// <summary>Thăm dò Gemini bằng <c>GET models</c> (timeout 3 giây): khoá còn dùng được không, và có model chat/embedding cấu hình không.</summary>
public sealed class GeminiProbe(IHttpClientFactory httpClients, IOptions<AiOptions> options)
    : IAiProbe
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    public async Task<AiProbeResult> ProbeAsync(CancellationToken cancellationToken)
    {
        var o = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            using var http = httpClients.CreateClient(GeminiClientFactory.HttpClientName);
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                new Uri(new Uri(GeminiClientFactory.BaseUrl(o)), "models")
            );
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                o.Gemini.ApiKey
            );
            using var response = await http.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return new AiProbeResult(false, false, false);
            }

            await using var body = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var json = await JsonDocument.ParseAsync(body, cancellationToken: timeout.Token);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (json.RootElement.TryGetProperty("data", out var data))
            {
                foreach (var model in data.EnumerateArray())
                {
                    if (model.TryGetProperty("id", out var id) && id.GetString() is { } value)
                    {
                        names.Add(
                            value.StartsWith("models/", StringComparison.Ordinal)
                                ? value[7..]
                                : value
                        );
                    }
                }
            }

            return new AiProbeResult(
                true,
                names.Contains(o.ChatModel),
                names.Contains(o.EmbeddingModel)
            );
        }
        catch (Exception ex)
            when (ex
                    is HttpRequestException
                        or JsonException
                        or OperationCanceledException
                        or InvalidOperationException
            )
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            return new AiProbeResult(false, false, false);
        }
    }
}
