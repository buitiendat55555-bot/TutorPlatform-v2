using System.Net;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Api;

[Collection(DatabaseTestGroup.Name)]
public class HealthEndpointTests(ApiFactory factory)
{
    [Fact]
    public async Task Get_Health_Returns200Healthy()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            "/health",
            TestContext.Current.CancellationToken
        );
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", body);
    }

    // Render/Docker healthcheck đọc body dạng văn bản thuần; đổi sang JSON phải là quyết định có chủ đích.
    [Fact]
    public async Task Get_Health_ReturnsPlainTextContentType()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            "/health",
            TestContext.Current.CancellationToken
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
    }

    // Health check không được cache, nếu không proxy/CDN có thể trả "Healthy" cũ khi API đã chết.
    [Fact]
    public async Task Get_Health_IsNotCacheable()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            "/health",
            TestContext.Current.CancellationToken
        );

        Assert.True(
            response.Headers.CacheControl?.NoCache ?? false,
            "Thiếu Cache-Control: no-cache"
        );
        Assert.True(
            response.Headers.CacheControl?.NoStore ?? false,
            "Thiếu Cache-Control: no-store"
        );
    }
}
