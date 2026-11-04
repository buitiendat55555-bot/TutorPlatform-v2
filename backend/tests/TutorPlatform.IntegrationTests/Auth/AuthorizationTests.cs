using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

public class AuthorizationTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    [Fact]
    public async Task Me_WithoutToken_Returns401ProblemDetails()
    {
        using var response = await Api.GetMeAsync(null);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Me_WithTokenSignedByOtherKey_Returns401()
    {
        var userId = await Api.RegisterConfirmedAsync("ky@example.com");
        var forged = CreateToken(
            userId,
            "khoa-gia-mao-khac-hoan-toan-voi-khoa-that-0123456789",
            Factory.Time.GetUtcNow().AddMinutes(15)
        );

        using var response = await Api.GetMeAsync(forged);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithValidToken_ReturnsCurrentUser()
    {
        var login = await Api.SignUpAndLoginAsync("toi@example.com", "Tutor");

        using var response = await Api.GetMeAsync(login.AccessToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var me = await AuthApi.ReadMeAsync(response);
        me.Id.ShouldBe(login.User.Id);
        me.Email.ShouldBe("toi@example.com");
        me.FullName.ShouldBe("Nguyễn Văn A");
        me.Roles.ShouldBe(["Tutor"]);
        me.EmailConfirmed.ShouldBeTrue();
        me.CreatedAt.ShouldBe(Factory.Time.GetUtcNow(), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Me_AfterAccessTokenExpired_Returns401()
    {
        var login = await Api.SignUpAndLoginAsync("hethan@example.com");
        (await Api.GetMeAsync(login.AccessToken)).StatusCode.ShouldBe(HttpStatusCode.OK);

        Factory.Time.Advance(TimeSpan.FromMinutes(16));

        using var response = await Api.GetMeAsync(login.AccessToken);
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("Student", "/student", HttpStatusCode.OK)]
    [InlineData("Student", "/tutor", HttpStatusCode.Forbidden)]
    [InlineData("Student", "/admin", HttpStatusCode.Forbidden)]
    [InlineData("Tutor", "/tutor", HttpStatusCode.OK)]
    [InlineData("Tutor", "/admin", HttpStatusCode.Forbidden)]
    [InlineData("Student", "/any", HttpStatusCode.OK)]
    public async Task RolePolicies_AreEnforced(string role, string path, HttpStatusCode expected)
    {
        var login = await Api.SignUpAndLoginAsync($"{role.ToLowerInvariant()}@example.com", role);

        using var response = await SendAsync(TestEndpoints.SecuredPrefix + path, login.AccessToken);

        response.StatusCode.ShouldBe(expected);
        if (expected == HttpStatusCode.Forbidden)
        {
            response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        }
    }

    [Fact]
    public async Task FallbackPolicy_EndpointWithoutAllowAnonymous_RequiresLogin()
    {
        using var response = await SendAsync(TestEndpoints.SecuredPrefix + "/any", null);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar")]
    public async Task PublicEndpoints_AreAnonymous(string path)
    {
        using var response = await SendAsync(path, null);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OpenApi_MarksBearerOnlyOnProtectedOperations()
    {
        using var json = await AuthApi.ReadJsonAsync(await SendAsync("/openapi/v1.json", null));
        var paths = json.RootElement.GetProperty("paths");

        paths
            .GetProperty("/api/users/me")
            .GetProperty("get")
            .TryGetProperty("security", out _)
            .ShouldBeTrue();
        paths
            .GetProperty("/api/auth/logout")
            .GetProperty("post")
            .TryGetProperty("security", out _)
            .ShouldBeTrue();
        paths
            .GetProperty("/api/auth/login")
            .GetProperty("post")
            .TryGetProperty("security", out _)
            .ShouldBeFalse();
    }

    private async Task<HttpResponseMessage> SendAsync(string path, string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await Api.Client.SendAsync(request, Ct);
    }

    private static string CreateToken(Guid userId, string key, DateTimeOffset expires) =>
        new JsonWebTokenHandler().CreateToken(
            new SecurityTokenDescriptor
            {
                Issuer = "tutorplatform",
                Audience = "tutorplatform",
                Claims = new Dictionary<string, object>
                {
                    ["sub"] = userId.ToString(),
                    ["role"] = "Admin",
                },
                Expires = expires.UtcDateTime,
                IssuedAt = expires.AddMinutes(-15).UtcDateTime,
                NotBefore = expires.AddMinutes(-15).UtcDateTime,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                    SecurityAlgorithms.HmacSha256
                ),
            }
        );
}
