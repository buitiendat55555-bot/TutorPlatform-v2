using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

public class RateLimitTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AuthEndpoints_OverLimit_Return429ProblemDetails()
    {
        await using var limited = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:Auth:PermitLimit", "2")
        );
        using var client = limited.CreateClient();

        HttpResponseMessage? last = null;
        for (var i = 0; i < 3; i++)
        {
            last?.Dispose();
            last = await client.PostAsJsonAsync(
                "/api/auth/login",
                new { email = "x@example.com", password = "matkhau123" },
                Ct
            );
        }

        using (last)
        {
            last!.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            (await AuthApi.ReadProblemCodeAsync(last)).ShouldBe("rate_limited");
            last.Headers.Contains("Retry-After").ShouldBeTrue();
        }

        // Endpoint ngoài nhóm auth không bị giới hạn.
        using var health = await client.GetAsync("/health", Ct);
        health.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
