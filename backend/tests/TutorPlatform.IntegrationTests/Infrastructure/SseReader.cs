using System.Text.Json;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>Một sự kiện SSE đã tách: <c>id</c>, <c>event</c>, <c>data</c> (JSON).</summary>
public sealed record SseEvent(string? Id, string Name, JsonElement Data);

/// <summary>Đọc luồng <c>text/event-stream</c> của trợ giảng trong test (bỏ qua comment <c>: ping</c>).</summary>
public static class SseReader
{
    /// <summary>Đọc tới khi luồng kết thúc.</summary>
    public static async Task<List<SseEvent>> ReadAllAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken
    )
    {
        var events = new List<SseEvent>();
        await foreach (var e in ReadAsync(response, cancellationToken))
        {
            events.Add(e);
        }

        return events;
    }

    public static async IAsyncEnumerable<SseEvent> ReadAsync(
        HttpResponseMessage response,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);
        string? id = null;
        string? name = null;
        string? data = null;
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length == 0)
            {
                if (name is not null && data is not null)
                {
                    yield return new SseEvent(
                        id,
                        name,
                        JsonDocument.Parse(data).RootElement.Clone()
                    );
                }

                id = name = data = null;
            }
            else if (line[0] == ':')
            {
                continue;
            }
            else if (line.StartsWith("id: ", StringComparison.Ordinal))
            {
                id = line[4..];
            }
            else if (line.StartsWith("event: ", StringComparison.Ordinal))
            {
                name = line[7..];
            }
            else if (line.StartsWith("data: ", StringComparison.Ordinal))
            {
                data = line[6..];
            }
        }
    }
}
