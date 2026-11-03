using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

public class RefreshTokenTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    [Fact]
    public async Task Refresh_ReturnsNewPair_DifferentFromOld()
    {
        var login = await Api.SignUpAndLoginAsync("r1@example.com");
        Factory.Time.Advance(TimeSpan.FromSeconds(5));

        using var response = await Api.RefreshAsync(login.RefreshToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var refreshed = (await response.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
        refreshed.RefreshToken.ShouldNotBe(login.RefreshToken);
        refreshed.AccessToken.ShouldNotBe(login.AccessToken);
        refreshed.User.Email.ShouldBe("r1@example.com");
        (await Api.GetMeAsync(refreshed.AccessToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_ReusingRotatedToken_Returns401_AndRevokesWholeFamily()
    {
        var login = await Api.SignUpAndLoginAsync("r2@example.com");
        using var first = await Api.RefreshAsync(login.RefreshToken);
        var rotated = (await first.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;

        using var reuse = await Api.RefreshAsync(login.RefreshToken);
        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthApi.ReadProblemCodeAsync(reuse)).ShouldBe("auth.invalid_refresh_token");

        // Token mới cùng chuỗi cũng đã bị thu hồi.
        using var afterReuse = await Api.RefreshAsync(rotated.RefreshToken);
        afterReuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_ReuseInOneFamily_DoesNotAffectOtherSessions()
    {
        var sessionA = await Api.SignUpAndLoginAsync("r3@example.com");
        using var loginB = await Api.LoginAsync("r3@example.com");
        var sessionB = (await loginB.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;

        (await Api.RefreshAsync(sessionA.RefreshToken)).Dispose();
        (await Api.RefreshAsync(sessionA.RefreshToken)).Dispose(); // dùng lại → huỷ chuỗi A

        using var b = await Api.RefreshAsync(sessionB.RefreshToken);
        b.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_ConcurrentRequestsWithSameToken_OnlyOneSucceeds()
    {
        var login = await Api.SignUpAndLoginAsync("r4@example.com");

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 5)
                .Select(_ =>
                    new AuthApi(Factory, Factory.CreateClient()).RefreshAsync(login.RefreshToken)
                )
        );

        try
        {
            responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
            responses.Count(r => r.StatusCode == HttpStatusCode.Unauthorized).ShouldBe(4);
        }
        finally
        {
            foreach (var r in responses)
            {
                r.Dispose();
            }
        }
    }

    [Fact]
    public async Task Refresh_UnknownToken_Returns401()
    {
        using var response = await Api.RefreshAsync("token-khong-ton-tai");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_refresh_token");
    }

    [Fact]
    public async Task Refresh_AfterEightDays_Returns401()
    {
        var login = await Api.SignUpAndLoginAsync("r5@example.com");

        Factory.Time.Advance(TimeSpan.FromDays(8));
        using var response = await Api.RefreshAsync(login.RefreshToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_RevokesRefreshToken()
    {
        var login = await Api.SignUpAndLoginAsync("r6@example.com");

        using var logout = await Api.LogoutAsync(login.AccessToken, login.RefreshToken);
        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var refresh = await Api.RefreshAsync(login.RefreshToken);
        refresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_WithoutAccessToken_Returns401()
    {
        using var response = await Api.Client.PostAsJsonAsync(
            "/api/auth/logout",
            new { refreshToken = "bat-ky" },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_WithOtherUsersRefreshToken_Returns204_ButDoesNotRevokeIt()
    {
        var victim = await Api.SignUpAndLoginAsync("nannhan@example.com");
        var attacker = await Api.SignUpAndLoginAsync("tancong@example.com");

        using var logout = await Api.LogoutAsync(attacker.AccessToken, victim.RefreshToken);
        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var refresh = await Api.RefreshAsync(victim.RefreshToken);
        refresh.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Database_StoresOnlyHashOfRefreshToken()
    {
        var login = await Api.SignUpAndLoginAsync("hash@example.com");

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hashes = await db.RefreshTokens.Select(t => t.TokenHash).ToListAsync(Ct);

        hashes
            .ShouldHaveSingleItem()
            .ShouldBe(JwtTokenService.HashRefreshToken(login.RefreshToken));
        hashes.ShouldNotContain(login.RefreshToken);
        (
            await db.RefreshTokens.CountAsync(t => t.TokenHash.Contains(login.RefreshToken), Ct)
        ).ShouldBe(0);
    }
}
