using System.Net;
using System.Net.Http.Json;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Api;

[Collection(DatabaseTestGroup.Name)]
public class SecurityHeadersTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static void ShouldHaveBaseHeaders(HttpResponseMessage response)
    {
        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        response.Headers.GetValues("X-Frame-Options").ShouldBe(["DENY"]);
        response.Headers.GetValues("Referrer-Policy").ShouldBe(["no-referrer"]);
    }

    private static bool IsNoStore(HttpResponseMessage response) =>
        response.Headers.CacheControl?.NoStore == true;

    [Fact]
    public async Task AnyResponse_HasBaseHeaders_ButNoNoStore()
    {
        using var client = factory.CreateClient();

        // (Không dùng /health: middleware health check tự đặt no-store.)
        using var response = await client.GetAsync($"{TestEndpoints.Prefix}/result/not-found", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        ShouldHaveBaseHeaders(response);
        IsNoStore(response).ShouldBeFalse();
    }

    [Fact]
    public async Task AuthEndpoint_ErrorResponse_HasBaseHeaders_AndNoStore()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "", password = "" },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        ShouldHaveBaseHeaders(response);
        IsNoStore(response).ShouldBeTrue();
    }

    [Fact]
    public async Task UsersMe_HasNoStore()
    {
        using var client = factory.CreateAuthenticatedClient();

        using var response = await client.GetAsync("/api/users/me", Ct);

        ShouldHaveBaseHeaders(response);
        IsNoStore(response).ShouldBeTrue();
    }

    [Fact]
    public async Task Bookings_HasNoStore()
    {
        using var client = factory.CreateAuthenticatedClient();

        using var response = await client.GetAsync("/api/bookings", Ct);

        ShouldHaveBaseHeaders(response);
        IsNoStore(response).ShouldBeTrue();
    }

    [Theory]
    [InlineData("/api/ai/conversations")]
    [InlineData("/api/admin/ai/overview")]
    [InlineData("/api/admin/users")]
    [InlineData("/api/admin/coupons")]
    [InlineData("/api/admin/blog/posts")]
    [InlineData("/api/admin/email/test")]
    [InlineData("/api/admin/quiz-battle/questions")]
    [InlineData("/api/assignments")]
    [InlineData("/api/gamification/me")]
    [InlineData("/api/coupons/validate")]
    [InlineData("/api/quiz-battle/matches")]
    [InlineData("/api/devices")]
    public async Task AiAndAdminUserPaths_HaveNoStore(string path)
    {
        // Không cần đăng nhập: 401 từ StatusCodePages cũng phải mang no-store (header đặt theo đường dẫn).
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path, Ct);

        ShouldHaveBaseHeaders(response);
        IsNoStore(response).ShouldBeTrue();
    }

    [Theory]
    [InlineData("/api/blog")]
    [InlineData("/api/config")]
    [InlineData("/api/tutors")]
    [InlineData("/api/catalog/subjects")]
    public async Task PublicPaths_DoNotGetNoStore(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path, Ct);

        ShouldHaveBaseHeaders(response);
        IsNoStore(response).ShouldBeFalse();
    }

    [Fact]
    public async Task UnhandledException_500_StillHasBaseHeaders()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{TestEndpoints.Prefix}/throw", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        ShouldHaveBaseHeaders(response);
    }

    [Fact]
    public async Task Unauthorized401_FromStatusCodePages_HasBaseHeaders()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/users/me", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        ShouldHaveBaseHeaders(response);
        IsNoStore(response).ShouldBeTrue();
    }

    [Fact]
    public async Task ScalarPage_StillServed_WithHeaders()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/scalar/", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/html");
        ShouldHaveBaseHeaders(response);
    }
}
