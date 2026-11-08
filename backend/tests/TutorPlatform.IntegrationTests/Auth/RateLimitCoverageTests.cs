using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

/// <summary>Rate limit nhóm <c>/api/auth</c>: từng endpoint ẩn danh, ngân sách chung, cửa sổ hồi lại.</summary>
public class RateLimitCoverageTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string> AnonymousAuthEndpoints =>
        [
            "/api/auth/register",
            "/api/auth/confirm-email",
            "/api/auth/resend-confirmation",
            "/api/auth/login",
            "/api/auth/google",
            "/api/auth/forgot-password",
            "/api/auth/reset-password",
        ];

    private WebApplicationFactory<Program> Limited(int permitLimit, int windowSeconds = 60) =>
        Factory.WithWebHostBuilder(b =>
            b.UseSetting(
                    "RateLimiting:Auth:PermitLimit",
                    permitLimit.ToString(CultureInfo.InvariantCulture)
                )
                .UseSetting(
                    "RateLimiting:Auth:WindowSeconds",
                    windowSeconds.ToString(CultureInfo.InvariantCulture)
                )
        );

    private static Task<HttpResponseMessage> PostEmptyAsync(HttpClient client, string path) =>
        client.PostAsJsonAsync(path, new { }, Ct);

    private static async Task ShouldBeRateLimitedAsync(HttpResponseMessage response, int window)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("rate_limited");
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("status").GetInt32().ShouldBe(429);
        json.RootElement.TryGetProperty("traceId", out _).ShouldBeTrue();

        var retryAfter = int.Parse(
            response.Headers.GetValues("Retry-After").Single(),
            CultureInfo.InvariantCulture
        );
        retryAfter.ShouldBeInRange(1, window);

        // Header bảo mật áp cả cho response bị từ chối; response xác thực không được cache.
        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        response.Headers.GetValues("X-Frame-Options").ShouldBe(["DENY"]);
        response.Headers.GetValues("Referrer-Policy").ShouldBe(["no-referrer"]);
        response.Headers.CacheControl?.NoStore.ShouldBe(true);
    }

    [Theory]
    [MemberData(nameof(AnonymousAuthEndpoints))]
    public async Task EachAnonymousAuthEndpoint_OverLimit_Returns429WithRetryAfter(string path)
    {
        await using var limited = Limited(permitLimit: 1);
        using var client = limited.CreateClient();

        using (var first = await PostEmptyAsync(client, path))
        {
            first.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
        }

        using var second = await PostEmptyAsync(client, path);
        await ShouldBeRateLimitedAsync(second, window: 60);
    }

    [Fact]
    public async Task Refresh_HasOwnBudget_NotSharedWithLogin()
    {
        // Refresh có policy riêng (RateLimiting:Refresh): hết ngân sách đăng nhập vẫn làm mới được, và ngược lại.
        await using var limited = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:Auth:PermitLimit", "1")
                .UseSetting("RateLimiting:Refresh:PermitLimit", "2")
        );
        using var client = limited.CreateClient();

        (await PostEmptyAsync(client, "/api/auth/login")).Dispose();
        using (var blockedLogin = await PostEmptyAsync(client, "/api/auth/login"))
        {
            blockedLogin.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        }

        for (var i = 0; i < 2; i++)
        {
            using var refresh = await PostEmptyAsync(client, "/api/auth/refresh");
            refresh.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
        }

        using var third = await PostEmptyAsync(client, "/api/auth/refresh");
        await ShouldBeRateLimitedAsync(third, window: 60);
    }

    [Fact]
    public void Refresh_DefaultBudget_IsWiderThanLogin()
    {
        new RefreshRateLimitOptions().PermitLimit.ShouldBeGreaterThan(
            new AuthRateLimitOptions().PermitLimit
        );
    }

    [Fact]
    public async Task Limit_IsSharedAcrossAuthEndpoints_ForSameClient()
    {
        // Một policy "auth" theo IP: kẻ dò mật khẩu không nhân ngân sách lên bằng cách xen kẽ endpoint.
        await using var limited = Limited(permitLimit: 2);
        using var client = limited.CreateClient();

        (await PostEmptyAsync(client, "/api/auth/login")).Dispose();
        (await PostEmptyAsync(client, "/api/auth/register")).Dispose();

        using var third = await PostEmptyAsync(client, "/api/auth/forgot-password");
        await ShouldBeRateLimitedAsync(third, window: 60);
    }

    [Fact]
    public async Task RejectedRequest_DoesNotReachHandler()
    {
        await using var limited = Limited(permitLimit: 1);
        using var client = limited.CreateClient();
        var api = new AuthApi(Factory, client);

        (await PostEmptyAsync(client, "/api/auth/login")).Dispose();

        using var register = await api.RegisterAsync("bichan@example.com");
        register.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        Factory.Emails.SentTo("bichan@example.com").ShouldBeEmpty();
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.CountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task AfterWindowElapses_RequestsAreAllowedAgain()
    {
        await using var limited = Limited(permitLimit: 1, windowSeconds: 1);
        using var client = limited.CreateClient();

        (await PostEmptyAsync(client, "/api/auth/login")).Dispose();
        using (var blocked = await PostEmptyAsync(client, "/api/auth/login"))
        {
            blocked.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        }

        // Fixed window dùng đồng hồ thật của limiter (không theo FakeTimeProvider).
        await Task.Delay(TimeSpan.FromSeconds(2.5), Ct);

        using var again = await PostEmptyAsync(client, "/api/auth/login");
        again.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task NonAuthEndpoints_AreNotCountedAgainstAuthBudget()
    {
        await using var limited = Limited(permitLimit: 1);
        using var client = limited.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            using var health = await client.GetAsync("/health", Ct);
            health.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var login = await PostEmptyAsync(client, "/api/auth/login");
        login.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
