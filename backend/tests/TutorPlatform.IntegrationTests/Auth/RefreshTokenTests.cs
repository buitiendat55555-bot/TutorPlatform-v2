using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Auth.Abstractions;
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
    public async Task Refresh_ReusingRotatedToken_AfterGracePeriod_Returns401_AndRevokesWholeFamily()
    {
        var login = await Api.SignUpAndLoginAsync("r2@example.com");
        using var first = await Api.RefreshAsync(login.RefreshToken);
        var rotated = (await first.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;

        // Ngoài ân hạn (Jwt:RefreshReuseGraceSeconds = 30): coi là token bị đánh cắp.
        Factory.Time.Advance(TimeSpan.FromSeconds(31));
        using var reuse = await Api.RefreshAsync(login.RefreshToken);
        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthApi.ReadProblemCodeAsync(reuse)).ShouldBe("auth.invalid_refresh_token");

        // Token mới cùng chuỗi cũng đã bị thu hồi.
        using var afterReuse = await Api.RefreshAsync(rotated.RefreshToken);
        afterReuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_ReusingRotatedToken_WithinGracePeriod_Returns401_ButKeepsNewToken()
    {
        var login = await Api.SignUpAndLoginAsync("ankhan@example.com");
        using var first = await Api.RefreshAsync(login.RefreshToken);
        var rotated = (await first.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;

        // Hai tab/thiết bị gửi refresh gần như cùng lúc: request chậm dùng token vừa xoay.
        Factory.Time.Advance(TimeSpan.FromSeconds(29));
        using var reuse = await Api.RefreshAsync(login.RefreshToken);
        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthApi.ReadProblemCodeAsync(reuse)).ShouldBe("auth.invalid_refresh_token");

        // Phiên hợp lệ (token mới) không bị huỷ.
        using var next = await Api.RefreshAsync(rotated.RefreshToken);
        next.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_LoggedOutToken_AlwaysReturns401()
    {
        var login = await Api.SignUpAndLoginAsync("dangxuat@example.com");
        (await Api.LogoutAsync(login.AccessToken, login.RefreshToken)).Dispose();

        using var withinGrace = await Api.RefreshAsync(login.RefreshToken);
        withinGrace.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        Factory.Time.Advance(TimeSpan.FromSeconds(31));
        using var afterGrace = await Api.RefreshAsync(login.RefreshToken);
        afterGrace.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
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

            // Request thắng giữ được phiên: token mới vẫn refresh được (các request thua trong ân hạn không huỷ
            // cả chuỗi).
            var winner = (
                await responses
                    .Single(r => r.StatusCode == HttpStatusCode.OK)
                    .Content.ReadFromJsonAsync<AuthResponse>(Ct)
            )!;
            using var next = await Api.RefreshAsync(winner.RefreshToken);
            next.StatusCode.ShouldBe(HttpStatusCode.OK);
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
    public async Task Logout_WithOldRotatedToken_RevokesWholeFamily()
    {
        var login = await Api.SignUpAndLoginAsync("cu@example.com");
        using var first = await Api.RefreshAsync(login.RefreshToken);
        var rotated = (await first.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;

        // Client chỉ còn giữ token cũ (vd. mất phản hồi refresh) mà vẫn muốn đăng xuất.
        using var logout = await Api.LogoutAsync(rotated.AccessToken, login.RefreshToken);
        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var refresh = await Api.RefreshAsync(rotated.RefreshToken);
        refresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_WithOtherUsersOldRotatedToken_DoesNotRevokeTheirFamily()
    {
        var victim = await Api.SignUpAndLoginAsync("nannhan3@example.com");
        using var first = await Api.RefreshAsync(victim.RefreshToken);
        var victimRotated = (await first.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
        var attacker = await Api.SignUpAndLoginAsync("tancong3@example.com");

        (await Api.LogoutAsync(attacker.AccessToken, victim.RefreshToken)).Dispose();

        using var refresh = await Api.RefreshAsync(victimRotated.RefreshToken);
        refresh.StatusCode.ShouldBe(HttpStatusCode.OK);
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

    [Fact]
    public async Task Rotate_InsideOuterTransaction_JoinsIt_AndRollsBackWithIt()
    {
        var login = await Api.SignUpAndLoginAsync("giaodich@example.com");

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tokens = scope.ServiceProvider.GetRequiredService<ITokenService>();
            await using var transaction = await db.Database.BeginTransactionAsync(Ct);

            var rotated = await tokens.RotateRefreshTokenAsync(login.RefreshToken, Ct);

            rotated.IsSuccess.ShouldBeTrue();
            await transaction.RollbackAsync(Ct);
        }

        // Giao dịch ngoài bị huỷ → việc xoay vòng cũng bị huỷ: token cũ vẫn dùng được.
        using var refresh = await Api.RefreshAsync(login.RefreshToken);
        refresh.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
