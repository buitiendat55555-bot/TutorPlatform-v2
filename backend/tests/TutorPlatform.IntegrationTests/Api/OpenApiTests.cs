using System.Net;
using System.Text.Json;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Api;

[Collection(DatabaseTestGroup.Name)]
public class OpenApiTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OpenApiDocument_Returns200_WithBearerSecurityScheme()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/openapi/v1.json", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        var bearer = json
            .RootElement.GetProperty("components")
            .GetProperty("securitySchemes")
            .GetProperty("Bearer");
        bearer.GetProperty("type").GetString().ShouldBe("http");
        bearer.GetProperty("scheme").GetString().ShouldBe("bearer");
    }

    [Fact]
    public async Task OpenApiDocument_DoesNotExposeTestEndpoints()
    {
        using var client = factory.CreateClient();

        var body = await client.GetStringAsync("/openapi/v1.json", Ct);

        body.ShouldNotContain(TestEndpoints.Prefix);
    }

    [Fact]
    public async Task Scalar_Returns200Html()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/scalar", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/html");
    }
}
