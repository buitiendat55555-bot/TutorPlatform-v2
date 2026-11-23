using System.Net;
using Microsoft.Extensions.DependencyInjection;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary><see cref="HttpMessageHandler"/> giả: ghi lại request (kèm thân đã đọc) và trả phản hồi do test quyết định.</summary>
internal sealed class StubHttpHandler(Func<HttpRequestMessage, string, HttpResponseMessage> respond)
    : HttpMessageHandler
{
    public List<(HttpRequestMessage Request, string Body)> Calls { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        var body = request.Content is null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken);
        Calls.Add((request, body));
        return respond(request, body);
    }

    public static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
        };
}

/// <summary><see cref="IHttpClientFactory"/> trả client dùng handler giả.</summary>
internal sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
}

/// <summary><see cref="IServiceScopeFactory"/> không dùng tới (đường chạy không đụng CSDL).</summary>
internal static class StubScopes
{
    public static IServiceScopeFactory None { get; } =
        new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
}
