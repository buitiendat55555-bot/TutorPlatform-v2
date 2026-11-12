using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ai;

/// <summary>Người dùng thật trong CSDL kèm HttpClient đã gắn Bearer.</summary>
public sealed record AiUser(Guid Id, HttpClient Client) : IDisposable
{
    public void Dispose() => Client.Dispose();
}

/// <summary>
/// Nền cho test trợ giảng AI: dùng provider <c>Fake</c> (reset hành vi mỗi test) và tạo người dùng thật (hội thoại AI có khoá
/// ngoại tới <c>users</c>). Hết test tua đồng hồ giả để bộ đệm thăm dò 15 giây không rò sang test khác (vd. <c>/health</c>).
/// </summary>
public abstract class AiTestBase(ApiFactory factory) : DatabaseTest(factory)
{
    private int _counter;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Factory.FakeAi.Reset();
    }

    public override ValueTask DisposeAsync()
    {
        Factory.FakeAi.Reset();
        // Lỗi kết nối giả lập không được rò sang test khác qua bộ đếm ngắt mạch (singleton dùng chung).
        Factory
            .Services.GetRequiredService<TutorPlatform.Application.Ai.Abstractions.IAiAvailability>()
            .ReportSuccess();
        Factory.Time.Advance(TimeSpan.FromMinutes(2));
        GC.SuppressFinalize(this);
        return base.DisposeAsync();
    }

    protected async Task<AiUser> NewUserAsync(string role = "Student")
    {
        var id = await Factory.CreateUserAsync(
            $"ai{++_counter}-{Guid.NewGuid():N}@example.com",
            role
        );
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            Factory.TokenFor(id, role)
        );
        return new AiUser(id, client);
    }

    protected HttpClient ClientWithoutUser(string role)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            Factory.TokenFor(Guid.NewGuid(), role)
        );
        return client;
    }

    protected static async Task<Guid> CreateConversationAsync(
        HttpClient client,
        object? body = null
    )
    {
        using var response = await client.PostAsJsonAsync(
            "/api/ai/conversations",
            body ?? new { },
            Ct
        );
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return json.RootElement.GetProperty("id").GetGuid();
    }

    protected static HttpRequestMessage Send(
        Guid conversation,
        string content,
        string? mode = null
    ) =>
        new(HttpMethod.Post, $"/api/ai/conversations/{conversation}/messages")
        {
            Content = JsonContent.Create(new { content, mode }),
        };

    /// <summary>Gửi và đọc hết luồng SSE.</summary>
    protected static async Task<List<SseEvent>> AskAsync(
        HttpClient client,
        Guid conversation,
        string content,
        string? mode = null
    )
    {
        using var response = await client.SendAsync(
            Send(conversation, content, mode),
            HttpCompletionOption.ResponseHeadersRead,
            Ct
        );
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
        return await SseReader.ReadAllAsync(response, Ct);
    }

    /// <summary>Chờ lượt sinh bị huỷ lưu xong tin trợ giảng (tránh tranh chấp với lần reset CSDL của test kế tiếp).</summary>
    protected async Task WaitForMessagesAsync(Guid conversation, int count) =>
        await WaitUntilAsync(async () =>
        {
            await using var scope = Factory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            return await db.AiMessages.CountAsync(m => m.ConversationId == conversation, Ct)
                >= count;
        });

    protected static async Task WaitUntilAsync(Func<bool> condition) =>
        await WaitUntilAsync(() => Task.FromResult(condition()));

    protected static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!await condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("Điều kiện không đạt trong 10 giây.");
            }

            await Task.Delay(50, Ct);
        }
    }
}
