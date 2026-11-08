using System.Net;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Api;

[Collection(DatabaseTestGroup.Name)]
public class CorsTests(ApiFactory factory)
{
    private const string AllowOrigin = "Access-Control-Allow-Origin";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Preflight_FromAllowedOrigin_IsAllowed()
    {
        using var client = factory.CreateClient();
        using var request = Preflight("http://localhost:5173");

        using var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.Headers.GetValues(AllowOrigin).ShouldBe(["http://localhost:5173"]);
        string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers"))
            .ToUpperInvariant()
            .ShouldContain("AUTHORIZATION");
    }

    [Fact]
    public async Task Response_FromAllowedOrigin_ExposesRetryAfter()
    {
        // Web đọc Retry-After của 429 (không phải header CORS-safelisted) để tạm ngừng refresh.
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", "http://localhost:5173");

        using var response = await client.SendAsync(request, Ct);

        string.Join(",", response.Headers.GetValues("Access-Control-Expose-Headers"))
            .ShouldContain("Retry-After", Case.Insensitive);
    }

    [Fact]
    public async Task Preflight_FromUnknownOrigin_HasNoAllowOriginHeader()
    {
        using var client = factory.CreateClient();
        using var request = Preflight("https://evil.example.com");

        using var response = await client.SendAsync(request, Ct);

        response.Headers.Contains(AllowOrigin).ShouldBeFalse();
    }

    [Fact]
    public async Task SimpleRequest_FromUnknownOrigin_HasNoAllowOriginHeader()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", "https://evil.example.com");

        using var response = await client.SendAsync(request, Ct);

        response.Headers.Contains(AllowOrigin).ShouldBeFalse();
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/health");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return request;
    }
}
