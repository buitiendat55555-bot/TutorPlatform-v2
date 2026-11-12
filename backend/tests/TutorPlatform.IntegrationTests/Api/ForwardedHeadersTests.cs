using System.Net;
using System.Net.Http.Json;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Api;

[Collection(DatabaseTestGroup.Name)]
public class ForwardedHeadersTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed record ClientInfo(string? Ip, string Scheme);

    private static async Task<ClientInfo> GetInfoAsync(
        HttpClient client,
        string? forwardedFor,
        string? proto = null
    )
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{TestEndpoints.Prefix}/client-info"
        );
        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }

        if (proto is not null)
        {
            request.Headers.Add("X-Forwarded-Proto", proto);
        }

        using var response = await client.SendAsync(request, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ClientInfo>(Ct))!;
    }

    [Fact]
    public async Task Enabled_UsesForwardedIpAndScheme()
    {
        using var host = factory.WithWebHostBuilder(b =>
            b.UseSetting("ForwardedHeaders:Enabled", "true")
        );
        using var client = host.CreateClient();

        var info = await GetInfoAsync(client, "203.0.113.7", "https");

        info.Ip.ShouldBe("203.0.113.7");
        info.Scheme.ShouldBe("https");
    }

    [Fact]
    public async Task Enabled_TrustsOnlyLastEntry_WhenClientSpoofsHeader()
    {
        using var host = factory.WithWebHostBuilder(b =>
            b.UseSetting("ForwardedHeaders:Enabled", "true")
        );
        using var client = host.CreateClient();

        // Client giả "1.1.1.1"; proxy (Render) nối IP thật 203.0.113.9 vào cuối.
        var info = await GetInfoAsync(client, "1.1.1.1, 203.0.113.9");

        info.Ip.ShouldBe("203.0.113.9");
    }

    [Fact]
    public async Task Disabled_IgnoresForwardedHeaders()
    {
        using var client = factory.CreateClient();

        var info = await GetInfoAsync(client, "203.0.113.7", "https");

        info.Ip.ShouldNotBe("203.0.113.7");
        info.Scheme.ShouldBe("http");
    }
}
