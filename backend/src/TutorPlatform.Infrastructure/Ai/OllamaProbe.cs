using System.Text.Json;
using Microsoft.Extensions.Options;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Thăm dò Ollama bằng <c>GET /api/tags</c> (timeout 2 giây): gọi được không, và đã tải đủ model chat/embedding chưa.
/// Không ghi tên model hay nội dung nào ngoài số liệu.
/// </summary>
public sealed class OllamaProbe(IHttpClientFactory httpClients, IOptions<AiOptions> options)
    : IAiProbe
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    public async Task<AiProbeResult> ProbeAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            using var http = httpClients.CreateClient(AiServiceCollectionExtensions.HttpClientName);
            using var response = await http.GetAsync("api/tags", timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return new AiProbeResult(false, false, false);
            }

            await using var body = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var json = await JsonDocument.ParseAsync(body, cancellationToken: timeout.Token);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (json.RootElement.TryGetProperty("models", out var models))
            {
                foreach (var model in models.EnumerateArray())
                {
                    if (model.TryGetProperty("name", out var name) && name.GetString() is { } value)
                    {
                        names.Add(value);
                    }
                }
            }

            var o = options.Value;
            return new AiProbeResult(true, Has(names, o.ChatModel), Has(names, o.EmbeddingModel));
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

    /// <summary>Tên không có tag nghĩa là <c>:latest</c>.</summary>
    public static bool Has(HashSet<string> installed, string configured) =>
        installed.Contains(configured)
        || (
            !configured.Contains(':', StringComparison.Ordinal)
            && installed.Contains(configured + ":latest")
        );
}
