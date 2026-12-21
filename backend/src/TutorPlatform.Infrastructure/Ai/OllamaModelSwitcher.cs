using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Chỉ giữ MỘT model chat trong bộ nhớ Ollama (Đợt 10, <c>AI:SingleChatModel</c>). Mỗi model được giữ <c>keep_alive</c> 30 phút, nên
/// dùng trợ giảng (7B) xong rồi chụp bài/bài ôn ở chế độ nhanh (3B) thì hai model cùng nằm trên GPU 4 GB. Đo thật: model 3B khi đó
/// chỉ 6 tok/s (một mình 50–65 tok/s), màn Chụp bài tập chờ 108 s. Trước khi gọi model khác model vừa dùng, lớp này gửi
/// <c>keep_alive: 0</c> để Ollama dỡ model cũ; chưa biết model nào đang nằm (vừa khởi động, warmup, model trước tự dỡ) thì hỏi
/// <c>api/ps</c>. Model embedding được giữ. Lỗi khi dỡ chỉ ghi log — yêu cầu của người dùng vẫn chạy (chỉ chậm hơn).
/// </summary>
public sealed partial class OllamaModelSwitcher(
    HttpClient http,
    string embeddingModel,
    ILogger<OllamaModelSwitcher> logger
) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _resident;

    /// <summary>Model chat được coi là đang nằm trong bộ nhớ; <c>null</c> = chưa biết.</summary>
    public string? Resident => Volatile.Read(ref _resident);

    /// <summary>Gọi trước mỗi yêu cầu tới <paramref name="model"/>.</summary>
    public async Task BeforeAsync(string model, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (Volatile.Read(ref _resident) is { } previous)
            {
                if (!Same(previous, model))
                {
                    await UnloadAsync(previous, cancellationToken);
                }
            }
            else
            {
                foreach (var loaded in await LoadedAsync(cancellationToken))
                {
                    if (!Same(loaded, model) && !Same(loaded, embeddingModel))
                    {
                        await UnloadAsync(loaded, cancellationToken);
                    }
                }
            }

            Volatile.Write(ref _resident, model);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Gọi sau yêu cầu: <c>keep_alive</c> "0" ⇒ Ollama đã tự dỡ model, lần sau phải hỏi lại.</summary>
    public void After(string model, object? keepAlive)
    {
        if (keepAlive is "0" or 0)
        {
            Interlocked.CompareExchange(ref _resident, null, model);
        }
    }

    public void Dispose() => _gate.Dispose();

    /// <summary>So tên model, coi "x" và "x:latest" là một.</summary>
    public static bool Same(string a, string b) =>
        string.Equals(WithTag(a), WithTag(b), StringComparison.OrdinalIgnoreCase);

    private static string WithTag(string name) =>
        name.Contains(':', StringComparison.Ordinal) ? name : name + ":latest";

    private async Task<IReadOnlyList<string>> LoadedAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync("api/ps", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return [];
            }

            await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var json = await JsonDocument.ParseAsync(
                body,
                cancellationToken: cancellationToken
            );
            if (
                !json.RootElement.TryGetProperty("models", out var models)
                || models.ValueKind != JsonValueKind.Array
            )
            {
                return [];
            }

            return
            [
                .. models
                    .EnumerateArray()
                    .Select(m => m.TryGetProperty("name", out var n) ? n.GetString() : null)
                    .OfType<string>(),
            ];
        }
        catch (Exception ex)
            when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            LogPsFailed(logger, ex.GetType().Name);
            return [];
        }
    }

    private async Task UnloadAsync(string model, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(
                "api/generate",
                new { model, keep_alive = 0 },
                cancellationToken
            );
            LogUnloaded(logger, model, (int)response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            LogUnloadFailed(logger, model, ex.GetType().Name);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Dỡ model {Model} khỏi bộ nhớ Ollama trước khi đổi model (HTTP {Status})."
    )]
    private static partial void LogUnloaded(ILogger logger, string model, int status);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không dỡ được model {Model} ({Exception}); tiếp tục."
    )]
    private static partial void LogUnloadFailed(ILogger logger, string model, string exception);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không đọc được danh sách model đang nạp ({Exception}); bỏ qua."
    )]
    private static partial void LogPsFailed(ILogger logger, string exception);
}
