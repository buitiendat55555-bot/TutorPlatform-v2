using System.Net;
using System.Net.Http.Json;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

public class PasswordResetTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string NewPassword = "matkhaumoi456";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    /// <summary>Gửi forgot-password rồi lấy userId + token từ mail đặt lại mật khẩu.</summary>
    private async Task<(Guid UserId, string Token)> RequestResetAsync(string email)
    {
        Factory.Emails.Clear();
        using var forgot = await Api.ForgotPasswordAsync(email);
        forgot.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var mail = Factory.Emails.SentTo(email).ShouldHaveSingleItem();
        mail.Subject.ShouldContain("mật khẩu");
        mail.HtmlBody.ShouldContain("/reset-password?userId=");
        return FakeEmailSender.ParsePasswordResetLink(mail);
    }

    [Fact]
    public async Task Reset_WithTokenFromEmail_Returns204_NewPasswordWorks_OldPasswordFails()
    {
        var userId = await Api.RegisterConfirmedAsync("quen@example.com");
        var (mailUserId, token) = await RequestResetAsync("quen@example.com");
        mailUserId.ShouldBe(userId);

        using var reset = await Api.ResetPasswordAsync(userId, token, NewPassword);
        reset.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var withNew = await Api.LoginAsync("quen@example.com", NewPassword);
        withNew.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var withOld = await Api.LoginAsync("quen@example.com", AuthApi.DefaultPassword);
        withOld.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthApi.ReadProblemCodeAsync(withOld)).ShouldBe("auth.invalid_credentials");
    }

    [Fact]
    public async Task Reset_RevokesAllExistingRefreshTokens()
    {
        var sessionA = await Api.SignUpAndLoginAsync("phien@example.com");
        using var loginB = await Api.LoginAsync("phien@example.com");
        var sessionB = (await loginB.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
        var (userId, token) = await RequestResetAsync("phien@example.com");

        (await Api.ResetPasswordAsync(userId, token, NewPassword)).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );

        using var refreshA = await Api.RefreshAsync(sessionA.RefreshToken);
        refreshA.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var refreshB = await Api.RefreshAsync(sessionB.RefreshToken);
        refreshB.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reset_SameTokenTwice_SecondReturns400()
    {
        await Api.RegisterConfirmedAsync("hailan@example.com");
        var (userId, token) = await RequestResetAsync("hailan@example.com");

        (await Api.ResetPasswordAsync(userId, token, NewPassword)).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );
        using var second = await Api.ResetPasswordAsync(userId, token, "matkhaukhac789");

        second.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(second)).ShouldBe("auth.invalid_token");
        (await Api.LoginAsync("hailan@example.com", NewPassword)).StatusCode.ShouldBe(
            HttpStatusCode.OK
        );
    }

    [Fact]
    public async Task Reset_ClearsLockout()
    {
        await Api.RegisterConfirmedAsync("khoa@example.com");
        for (var i = 0; i < 5; i++)
        {
            (await Api.LoginAsync("khoa@example.com", "saimatkhau9")).Dispose();
        }

        using (var locked = await Api.LoginAsync("khoa@example.com"))
        {
            (await AuthApi.ReadProblemCodeAsync(locked)).ShouldBe("auth.locked_out");
        }

        var (userId, token) = await RequestResetAsync("khoa@example.com");
        (await Api.ResetPasswordAsync(userId, token, NewPassword)).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );

        (await Api.LoginAsync("khoa@example.com", NewPassword)).StatusCode.ShouldBe(
            HttpStatusCode.OK
        );
    }

    [Theory]
    [InlineData("khong-phai-base64url!!")]
    [InlineData("dG9rZW4tc2Fp")]
    public async Task Reset_WithWrongToken_Returns400InvalidToken(string token)
    {
        var userId = await Api.RegisterConfirmedAsync("saitoken@example.com");

        using var response = await Api.ResetPasswordAsync(userId, token, NewPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_token");
        (await Api.LoginAsync("saitoken@example.com")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Reset_ForUnknownUser_Returns400InvalidToken()
    {
        await Api.RegisterConfirmedAsync("that@example.com");
        var (_, token) = await RequestResetAsync("that@example.com");

        using var response = await Api.ResetPasswordAsync(
            Guid.CreateVersion7(),
            token,
            NewPassword
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_token");
    }

    [Fact]
    public async Task Reset_TokenOfOtherUser_Returns400InvalidToken()
    {
        var victimId = await Api.RegisterConfirmedAsync("nannhan2@example.com");
        await Api.RegisterConfirmedAsync("tancong2@example.com");
        var (_, attackerToken) = await RequestResetAsync("tancong2@example.com");

        using var response = await Api.ResetPasswordAsync(victimId, attackerToken, NewPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_token");
    }

    [Theory]
    [InlineData("abc1234")]
    [InlineData("abcdefgh")]
    [InlineData("12345678")]
    public async Task Reset_WithWeakPassword_Returns400WithErrors(string weak)
    {
        await Api.RegisterConfirmedAsync("yeu@example.com");
        var (userId, token) = await RequestResetAsync("yeu@example.com");

        using var response = await Api.ResetPasswordAsync(userId, token, weak);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("errors").TryGetProperty("newPassword", out _).ShouldBeTrue();
        // Mật khẩu chưa đổi.
        (await Api.LoginAsync("yeu@example.com")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Forgot_ForUnknownEmail_Returns202_WithoutMail()
    {
        using var response = await Api.ForgotPasswordAsync("khongco@example.com");

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        Factory.Emails.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Forgot_ForUnconfirmedEmail_SendsResetMail_ResetConfirmsEmail()
    {
        (await Api.RegisterAsync("chuaxn@example.com")).Dispose();

        var (userId, token) = await RequestResetAsync("chuaxn@example.com");
        (await Api.ResetPasswordAsync(userId, token, NewPassword)).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );

        // Đã xác nhận nhờ đặt lại mật khẩu: đăng nhập được ngay (không còn 403 email_not_confirmed).
        using var login = await Api.LoginAsync("chuaxn@example.com", NewPassword);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var me = await Api.GetMeAsync(
            (await login.Content.ReadFromJsonAsync<AuthResponse>(Ct))!.AccessToken
        );
        (await AuthApi.ReadMeAsync(me)).EmailConfirmed.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("khong-phai-email")]
    public async Task Forgot_WithInvalidEmail_Returns400(string email)
    {
        using var response = await Api.ForgotPasswordAsync(email);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("errors").TryGetProperty("email", out _).ShouldBeTrue();
    }
}
