using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

/// <summary>
/// Kịch bản xuyên nhiều endpoint: tài khoản bị xoá, khoá rồi mở khoá, hạn trượt của refresh token, link xác nhận/đặt
/// lại dùng sai mục đích hoặc sau khi stamp đổi, đặt lại mật khẩu song song.
/// </summary>
public class AccountLifecycleTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    private async Task DeleteUserAsync(Guid userId)
    {
        await using var scope = Factory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = (await users.FindByIdAsync(userId.ToString())).ShouldNotBeNull();
        (await users.DeleteAsync(user)).Succeeded.ShouldBeTrue();
    }

    private async Task<HttpResponseMessage> AdminPostAsync(string url, string adminToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        return await Api.Client.SendAsync(request, Ct);
    }

    private static async Task<AuthResponse> ReadAuthAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;

    // ---- Tài khoản bị xoá ----

    [Fact]
    public async Task Me_WithStillValidTokenOfDeletedUser_Returns401ProblemDetails()
    {
        var login = await Api.SignUpAndLoginAsync("daxoa@example.com");
        await DeleteUserAsync(login.User.Id);

        using var me = await Api.GetMeAsync(login.AccessToken);

        me.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        // Token của người dùng đã xoá bị từ chối ngay ở tầng xác thực (claim security stamp, ADR 0017): vẫn 401
        // ProblemDetails nhưng chưa tới handler nên không có code nghiệp vụ.
        me.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Refresh_ForDeletedUser_Returns401()
    {
        var login = await Api.SignUpAndLoginAsync("daxoa2@example.com");
        await DeleteUserAsync(login.User.Id);

        using var refresh = await Api.RefreshAsync(login.RefreshToken);

        refresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---- Khoá / mở khoá ----

    [Fact]
    public async Task LockThenUnlock_OldRefreshTokenStaysRevoked_NewLoginWorks()
    {
        var adminToken = await Factory.CreateAdminAndLoginAsync(Api);
        var session = await Api.SignUpAndLoginAsync("mokhoa@example.com");

        (await AdminPostAsync($"/api/admin/users/{session.User.Id}/lock", adminToken)).Dispose();
        (await AdminPostAsync($"/api/admin/users/{session.User.Id}/unlock", adminToken)).Dispose();

        // Mở khoá không hồi sinh phiên đã bị thu hồi lúc khoá.
        using (var refresh = await Api.RefreshAsync(session.RefreshToken))
        {
            refresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        using var login = await Api.LoginAsync("mokhoa@example.com");
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        var fresh = await ReadAuthAsync(login);
        using var refreshFresh = await Api.RefreshAsync(fresh.RefreshToken);
        refreshFresh.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Lock_Twice_And_UnlockNeverLockedUser_AreIdempotent()
    {
        var adminToken = await Factory.CreateAdminAndLoginAsync(Api);
        var userId = await Api.RegisterConfirmedAsync("hailan@example.com");
        var other = await Api.RegisterConfirmedAsync("chuakhoa@example.com");

        using (var first = await AdminPostAsync($"/api/admin/users/{userId}/lock", adminToken))
        {
            first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var second = await AdminPostAsync($"/api/admin/users/{userId}/lock", adminToken))
        {
            second.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var unlock = await AdminPostAsync($"/api/admin/users/{other}/unlock", adminToken))
        {
            unlock.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        (await Api.LoginAsync("hailan@example.com")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Api.LoginAsync("chuakhoa@example.com")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("lock")]
    [InlineData("unlock")]
    public async Task LockOrUnlock_NonGuidId_Returns404ProblemDetails(string action)
    {
        var adminToken = await Factory.CreateAdminAndLoginAsync(Api);

        using var response = await AdminPostAsync(
            $"/api/admin/users/khong-phai-guid/{action}",
            adminToken
        );

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    // ---- Refresh token: hạn trượt 7 ngày ----

    [Fact]
    public async Task Refresh_ExpiryIsSliding_EachRotationGrantsSevenMoreDays()
    {
        var login = await Api.SignUpAndLoginAsync("truot@example.com");

        Factory.Time.Advance(TimeSpan.FromDays(6));
        using var first = await Api.RefreshAsync(login.RefreshToken);
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        var rotated = await ReadAuthAsync(first);
        rotated.RefreshTokenExpiresAt.ShouldBe(
            Factory.Time.GetUtcNow().AddDays(7),
            TimeSpan.FromSeconds(1)
        );

        // Tổng 12 ngày từ lúc đăng nhập: quá hạn token đầu nhưng còn trong hạn token đã xoay.
        Factory.Time.Advance(TimeSpan.FromDays(6));
        using var second = await Api.RefreshAsync(rotated.RefreshToken);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_JustBeforeSevenDays_Succeeds()
    {
        var login = await Api.SignUpAndLoginAsync("bien1@example.com");

        Factory.Time.Advance(TimeSpan.FromDays(7) - TimeSpan.FromSeconds(5));

        using var refresh = await Api.RefreshAsync(login.RefreshToken);
        refresh.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_ExactlyAtSevenDays_Returns401()
    {
        var login = await Api.SignUpAndLoginAsync("bien2@example.com");

        Factory.Time.Advance(TimeSpan.FromDays(7));

        using var refresh = await Api.RefreshAsync(login.RefreshToken);
        refresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---- Xác nhận email ----

    [Fact]
    public async Task Confirm_AlreadyConfirmedAccount_WithSameLink_IsIdempotent204()
    {
        await Api.RegisterConfirmedAsync("xacnhan2lan@example.com");
        var (userId, token) = FakeEmailSender.ParseConfirmationLink(
            Factory.Emails.SentTo("xacnhan2lan@example.com")[^1]
        );

        using var again = await Api.ConfirmAsync(userId, token);

        again.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await Api.LoginAsync("xacnhan2lan@example.com")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Confirm_AlreadyConfirmedAccount_WithWrongPassword_Returns400InvalidToken()
    {
        await Api.RegisterConfirmedAsync("xacnhansai@example.com");
        var (userId, token) = FakeEmailSender.ParseConfirmationLink(
            Factory.Emails.SentTo("xacnhansai@example.com")[^1]
        );

        using var again = await Api.ConfirmAsync(userId, token, "matkhausai999");

        again.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(again)).ShouldBe("auth.invalid_token");
    }

    [Fact]
    public async Task ConfirmationLink_IssuedBeforePasswordReset_NoLongerWorks()
    {
        using (var register = await Api.RegisterAsync("cuhieuluc@example.com"))
        {
            register.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        var (userId, confirmToken) = FakeEmailSender.ParseConfirmationLink(
            Factory.Emails.SentTo("cuhieuluc@example.com")[^1]
        );

        (await Api.ForgotPasswordAsync("cuhieuluc@example.com")).Dispose();
        var (_, resetToken) = FakeEmailSender.ParsePasswordResetLink(
            Factory.Emails.SentTo("cuhieuluc@example.com")[^1]
        );
        (await Api.ResetPasswordAsync(userId, resetToken, "matkhaumoi456")).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );

        // Đặt lại đổi security stamp → link xác nhận cũ hết hiệu lực, kể cả khi đi kèm mật khẩu mới đúng.
        using var confirm = await Api.ConfirmAsync(userId, confirmToken, "matkhaumoi456");
        confirm.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(confirm)).ShouldBe("auth.invalid_token");
    }

    // ---- Đặt lại mật khẩu ----

    [Fact]
    public async Task Reset_WithEmailConfirmationToken_Returns400_PasswordUnchanged()
    {
        // Token xác nhận email khác mục đích (purpose) với token đặt lại → không được dùng thay.
        using (var register = await Api.RegisterAsync("sainmucdich@example.com"))
        {
            register.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        var (userId, confirmToken) = FakeEmailSender.ParseConfirmationLink(
            Factory.Emails.SentTo("sainmucdich@example.com")[^1]
        );

        using var reset = await Api.ResetPasswordAsync(userId, confirmToken, "matkhaumoi456");

        reset.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(reset)).ShouldBe("auth.invalid_token");
        (await Api.ConfirmAsync(userId, confirmToken)).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );
        (await Api.LoginAsync("sainmucdich@example.com", "matkhaumoi456")).StatusCode.ShouldBe(
            HttpStatusCode.Unauthorized
        );
    }

    [Fact]
    public async Task Reset_ConcurrentRequestsWithSameToken_OnlyOneSucceeds()
    {
        var userId = await Api.RegisterConfirmedAsync("songsong@example.com");
        (await Api.ForgotPasswordAsync("songsong@example.com")).Dispose();
        var (_, token) = FakeEmailSender.ParsePasswordResetLink(
            Factory.Emails.SentTo("songsong@example.com")[^1]
        );
        string[] passwords = ["matkhauA1111", "matkhauB2222", "matkhauC3333", "matkhauD4444"];

        var responses = await Task.WhenAll(
            passwords.Select(p =>
                new AuthApi(Factory, Factory.CreateClient()).ResetPasswordAsync(userId, token, p)
            )
        );

        try
        {
            responses.Count(r => r.StatusCode == HttpStatusCode.NoContent).ShouldBe(1);
            responses.ShouldAllBe(r =>
                r.StatusCode == HttpStatusCode.NoContent
                || r.StatusCode == HttpStatusCode.BadRequest
            );

            var working = new List<string>();
            foreach (var password in passwords)
            {
                using var login = await Api.LoginAsync("songsong@example.com", password);
                if (login.StatusCode == HttpStatusCode.OK)
                {
                    working.Add(password);
                }
            }

            working.ShouldHaveSingleItem();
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
    public async Task PasswordResetTokenProvider_IsWired_WithOneHourLifespan()
    {
        await using var scope = Factory.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IOptions<IdentityOptions>>().Value;
        var reset = scope
            .ServiceProvider.GetRequiredService<IOptions<PasswordResetTokenProviderOptions>>()
            .Value;

        identity.Tokens.PasswordResetTokenProvider.ShouldBe(
            PasswordResetTokenProvider.ProviderName
        );
        reset.TokenLifespan.ShouldBe(TimeSpan.FromHours(1));
        // Token xác nhận email dùng provider mặc định với hạn 24 giờ — dài hơn token đặt lại.
        scope
            .ServiceProvider.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>()
            .Value.TokenLifespan.ShouldBeGreaterThan(reset.TokenLifespan);
    }

    [Fact]
    public async Task Reset_LinkOlderThanLifespan_Returns400InvalidToken_PasswordUnchanged()
    {
        // DataProtectorTokenProvider kiểm hạn theo đồng hồ hệ thống (không theo FakeTimeProvider) → rút hạn xuống
        // 1 giây và chờ thật để chứng minh hạn được áp dụng cho link đặt lại mật khẩu.
        await using var shortLived = Factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(services =>
                services.Configure<PasswordResetTokenProviderOptions>(o =>
                    o.TokenLifespan = TimeSpan.FromSeconds(1)
                )
            )
        );
        var api = new AuthApi(Factory, shortLived.CreateClient());
        var userId = await api.RegisterConfirmedAsync("hethanreset@example.com");
        (await api.ForgotPasswordAsync("hethanreset@example.com")).Dispose();
        var (_, token) = FakeEmailSender.ParsePasswordResetLink(
            Factory.Emails.SentTo("hethanreset@example.com")[^1]
        );

        await Task.Delay(TimeSpan.FromSeconds(2.5), Ct);

        using var reset = await api.ResetPasswordAsync(userId, token, "matkhaumoi456");
        reset.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(reset)).ShouldBe("auth.invalid_token");
        (await api.LoginAsync("hethanreset@example.com")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
