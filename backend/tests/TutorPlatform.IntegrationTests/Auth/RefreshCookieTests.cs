using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

/// <summary>M1: refresh token qua cookie HttpOnly cho web, opt-in (ADR 0017).</summary>
public class RefreshCookieTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string AllowedOrigin = "http://localhost:5173";
    private const string Email = "web@example.com";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private WebApplicationFactory<Program> Host(
        bool enabled = true,
        string sameSite = "Lax",
        bool secure = true
    ) =>
        Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Auth:RefreshCookie:Enabled", enabled.ToString());
            b.UseSetting("Auth:RefreshCookie:SameSite", sameSite);
            b.UseSetting("Auth:RefreshCookie:Secure", secure.ToString());
        });

    private static HttpRequestMessage Post(
        string url,
        object? body = null,
        bool web = true,
        string? origin = AllowedOrigin,
        string? cookie = null,
        string? bearer = null
    )
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (web)
        {
            request.Headers.Add("X-Client", "web");
        }

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        if (cookie is not null)
        {
            request.Headers.Add("Cookie", $"tp_rt={cookie}");
        }

        if (bearer is not null)
        {
            request.Headers.Authorization = new("Bearer", bearer);
        }

        return request;
    }

    private static string? SetCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.FirstOrDefault(v => v.StartsWith("tp_rt=", StringComparison.Ordinal))
            : null;

    private static string CookieValue(string setCookie) =>
        setCookie[(setCookie.IndexOf('=') + 1)..setCookie.IndexOf(';')];

    private async Task<(HttpClient Client, AuthApi Api)> ConfirmedUserAsync(
        WebApplicationFactory<Program> host
    )
    {
        var client = host.CreateClient();
        var api = new AuthApi(Factory, client);
        await api.RegisterConfirmedAsync(Email);
        return (client, api);
    }

    private static async Task<AuthResponse> ReadAuthAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;

    private static async Task<(string Cookie, AuthResponse Auth)> WebLoginAsync(HttpClient client)
    {
        using var request = Post(
            "/api/auth/login",
            new { email = Email, password = AuthApi.DefaultPassword }
        );
        using var response = await client.SendAsync(request, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cookie = SetCookie(response).ShouldNotBeNull();
        return (CookieValue(cookie), await ReadAuthAsync(response));
    }

    [Fact]
    public async Task Disabled_WebHeaderChangesNothing_RefreshTokenStaysInBody()
    {
        using var host = Host(enabled: false);
        var (client, _) = await ConfirmedUserAsync(host);

        using var request = Post(
            "/api/auth/login",
            new { email = Email, password = AuthApi.DefaultPassword }
        );
        using var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        SetCookie(response).ShouldBeNull();
        (await ReadAuthAsync(response)).RefreshToken.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Disabled_RefreshStillRequiresBody()
    {
        using var host = Host(enabled: false);
        var (client, _) = await ConfirmedUserAsync(host);

        using var request = Post("/api/auth/refresh", cookie: "bat-ky");
        using var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Enabled_Mobile_WithoutXClient_StillGetsBodyTokenAndNoCookie()
    {
        using var host = Host();
        var (client, _) = await ConfirmedUserAsync(host);

        using var login = await client.SendAsync(
            Post(
                "/api/auth/login",
                new { email = Email, password = AuthApi.DefaultPassword },
                web: false,
                origin: null
            ),
            Ct
        );
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        SetCookie(login).ShouldBeNull();
        var auth = await ReadAuthAsync(login);
        auth.RefreshToken.ShouldNotBeNullOrWhiteSpace();

        using var refresh = await client.SendAsync(
            Post(
                "/api/auth/refresh",
                new { refreshToken = auth.RefreshToken },
                web: false,
                origin: null
            ),
            Ct
        );
        refresh.StatusCode.ShouldBe(HttpStatusCode.OK);
        SetCookie(refresh).ShouldBeNull();
        (await ReadAuthAsync(refresh)).RefreshToken.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("Lax", "samesite=lax")]
    [InlineData("Strict", "samesite=strict")]
    [InlineData("None", "samesite=none")]
    public async Task Enabled_Web_Login_SetsHttpOnlyCookie_AndNoTokenInBody(
        string sameSite,
        string expected
    )
    {
        using var host = Host(sameSite: sameSite);
        var (client, _) = await ConfirmedUserAsync(host);

        using var request = Post(
            "/api/auth/login",
            new { email = Email, password = AuthApi.DefaultPassword }
        );
        using var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cookie = SetCookie(response).ShouldNotBeNull().ToLowerInvariant();
        cookie.ShouldContain("httponly");
        cookie.ShouldContain("secure");
        cookie.ShouldContain(expected);
        cookie.ShouldContain("path=/api/auth");
        cookie.ShouldContain("expires=");
        var auth = await ReadAuthAsync(response);
        auth.RefreshToken.ShouldBeEmpty();
        auth.AccessToken.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Enabled_Web_Refresh_UsesCookie_RotatesIt_AndOldOneIsDead()
    {
        using var host = Host();
        var (client, _) = await ConfirmedUserAsync(host);
        var (cookie1, _) = await WebLoginAsync(client);

        using var refresh = await client.SendAsync(Post("/api/auth/refresh", cookie: cookie1), Ct);

        refresh.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cookie2 = CookieValue(SetCookie(refresh).ShouldNotBeNull());
        cookie2.ShouldNotBe(cookie1);
        var auth = await ReadAuthAsync(refresh);
        auth.RefreshToken.ShouldBeEmpty();
        auth.AccessToken.ShouldNotBeNullOrWhiteSpace();

        // Token cũ đã xoay: 401 và cookie bị xoá.
        using var reuse = await client.SendAsync(Post("/api/auth/refresh", cookie: cookie1), Ct);
        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        SetCookie(reuse).ShouldNotBeNull().ToLowerInvariant().ShouldContain("expires=");

        // Cookie mới dùng được.
        using var again = await client.SendAsync(Post("/api/auth/refresh", cookie: cookie2), Ct);
        again.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData(null)] // thiếu Origin
    [InlineData("https://evil.example.com")] // Origin lạ
    [InlineData("null")]
    public async Task Enabled_Web_Refresh_WithCookie_RejectsMissingOrForeignOrigin(string? origin)
    {
        using var host = Host();
        var (client, _) = await ConfirmedUserAsync(host);
        var (cookie, _) = await WebLoginAsync(client);

        using var response = await client.SendAsync(
            Post("/api/auth/refresh", cookie: cookie, origin: origin),
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.cookie_request_rejected");
        SetCookie(response).ShouldBeNull();

        // Phiên không bị ảnh hưởng: cookie vẫn dùng được từ origin đúng.
        using var ok = await client.SendAsync(Post("/api/auth/refresh", cookie: cookie), Ct);
        ok.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Enabled_Refresh_WithCookieButWithoutXClient_DoesNotUseCookie()
    {
        using var host = Host();
        var (client, _) = await ConfirmedUserAsync(host);
        var (cookie, _) = await WebLoginAsync(client);

        using var response = await client.SendAsync(
            Post("/api/auth/refresh", web: false, cookie: cookie),
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest); // body trống, cookie bị bỏ qua
    }

    [Fact]
    public async Task Enabled_Web_Login_FromForeignOrigin_IsRejected_NoCookie()
    {
        using var host = Host();
        var (client, _) = await ConfirmedUserAsync(host);

        using var response = await client.SendAsync(
            Post(
                "/api/auth/login",
                new { email = Email, password = AuthApi.DefaultPassword },
                origin: "https://evil.example.com"
            ),
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        SetCookie(response).ShouldBeNull();
    }

    [Fact]
    public async Task Enabled_Web_Logout_UsesCookie_ClearsIt_AndRevokesSession()
    {
        using var host = Host();
        var (client, _) = await ConfirmedUserAsync(host);
        var (cookie, auth) = await WebLoginAsync(client);

        using var logout = await client.SendAsync(
            Post("/api/auth/logout", cookie: cookie, bearer: auth.AccessToken),
            Ct
        );

        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var cleared = SetCookie(logout).ShouldNotBeNull().ToLowerInvariant();
        cleared.ShouldContain("expires=");
        CookieValue(cleared).ShouldBeEmpty();

        using var refresh = await client.SendAsync(Post("/api/auth/refresh", cookie: cookie), Ct);
        refresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Enabled_Web_Logout_RejectsForeignOrigin_AndKeepsSession()
    {
        using var host = Host();
        var (client, _) = await ConfirmedUserAsync(host);
        var (cookie, auth) = await WebLoginAsync(client);

        using var logout = await client.SendAsync(
            Post(
                "/api/auth/logout",
                cookie: cookie,
                bearer: auth.AccessToken,
                origin: "https://evil.example.com"
            ),
            Ct
        );

        logout.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var refresh = await client.SendAsync(Post("/api/auth/refresh", cookie: cookie), Ct);
        refresh.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Enabled_Mobile_Logout_WithBody_Works()
    {
        using var host = Host();
        var (client, _) = await ConfirmedUserAsync(host);
        using var loginResponse = await client.SendAsync(
            Post(
                "/api/auth/login",
                new { email = Email, password = AuthApi.DefaultPassword },
                web: false,
                origin: null
            ),
            Ct
        );
        var auth = await ReadAuthAsync(loginResponse);

        using var logout = await client.SendAsync(
            Post(
                "/api/auth/logout",
                new { refreshToken = auth.RefreshToken },
                web: false,
                origin: null,
                bearer: auth.AccessToken
            ),
            Ct
        );

        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        SetCookie(logout).ShouldBeNull();
    }

    [Fact]
    public async Task Cors_AllowsCredentialsOnlyWhenEnabled_AndOnlyForListedOrigins()
    {
        static HttpRequestMessage Preflight(string origin)
        {
            var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/refresh");
            request.Headers.Add("Origin", origin);
            request.Headers.Add("Access-Control-Request-Method", "POST");
            request.Headers.Add("Access-Control-Request-Headers", "x-client,content-type");
            return request;
        }

        using var enabled = Host();
        using var enabledClient = enabled.CreateClient();
        using var ok = await enabledClient.SendAsync(Preflight(AllowedOrigin), Ct);
        ok.Headers.GetValues("Access-Control-Allow-Origin").ShouldBe([AllowedOrigin]);
        ok.Headers.GetValues("Access-Control-Allow-Credentials").ShouldBe(["true"]);
        string.Join(",", ok.Headers.GetValues("Access-Control-Allow-Headers"))
            .ShouldContain("x-client", Case.Insensitive);

        using var foreign = await enabledClient.SendAsync(
            Preflight("https://evil.example.com"),
            Ct
        );
        foreign.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
        foreign.Headers.Contains("Access-Control-Allow-Credentials").ShouldBeFalse();

        using var disabled = Host(enabled: false);
        using var disabledClient = disabled.CreateClient();
        using var off = await disabledClient.SendAsync(Preflight(AllowedOrigin), Ct);
        off.Headers.Contains("Access-Control-Allow-Credentials").ShouldBeFalse();
    }

    [Fact]
    public void Startup_SameSiteNone_WithoutSecure_Fails()
    {
        using var host = Host(sameSite: "None", secure: false);

        Should.Throw<OptionsValidationException>(() => host.CreateClient());
    }

    [Fact]
    public void Startup_WildcardOrigin_WithCookieEnabled_Fails()
    {
        using var host = Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Auth:RefreshCookie:Enabled", "true");
            b.UseSetting("Auth:RefreshCookie:Secure", "true");
            b.UseSetting("Cors:AllowedOrigins:0", "*");
        });

        Should.Throw<OptionsValidationException>(() => host.CreateClient());
    }
}
