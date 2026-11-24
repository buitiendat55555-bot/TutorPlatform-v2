using System.Net;
using System.Net.Http.Json;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

public class EmailConfirmationTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    [Fact]
    public async Task AutoConfirmEmail_Enabled_RegisterThenLoginWorksWithoutMail()
    {
        await using var host = Factory.WithWebHostBuilder(b =>
            b.UseSetting("Auth:AutoConfirmEmail", "true")
        );
        var api = new AuthApi(Factory, host.CreateClient());
        var emailsBefore = Factory.Emails.Messages.Count;

        (await api.RegisterAsync("tudong@example.com")).Dispose();
        using var login = await api.LoginAsync("tudong@example.com");

        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        Factory.Emails.Messages.Count.ShouldBe(emailsBefore);
    }

    [Fact]
    public async Task Login_BeforeConfirmation_WithCorrectPassword_Returns403EmailNotConfirmed()
    {
        (await Api.RegisterAsync("chua@example.com")).Dispose();

        using var response = await Api.LoginAsync("chua@example.com");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.email_not_confirmed");
    }

    [Fact]
    public async Task Login_BeforeConfirmation_WithWrongPassword_Returns401_NotRevealingState()
    {
        (await Api.RegisterAsync("chua2@example.com")).Dispose();

        using var response = await Api.LoginAsync("chua2@example.com", "saimatkhau9");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_credentials");
    }

    [Theory]
    [InlineData("khong-phai-base64url!!")]
    [InlineData("dG9rZW4tc2Fp")]
    public async Task Confirm_WithWrongToken_Returns400InvalidToken(string token)
    {
        (await Api.RegisterAsync("sai@example.com")).Dispose();
        var (userId, _) = FakeEmailSender.ParseConfirmationLink(Factory.Emails.Messages[0]);

        using var response = await Api.ConfirmAsync(userId, token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_token");
    }

    [Fact]
    public async Task Confirm_ForUnknownUser_Returns400InvalidToken()
    {
        (await Api.RegisterAsync("x@example.com")).Dispose();
        var (_, token) = FakeEmailSender.ParseConfirmationLink(Factory.Emails.Messages[0]);

        using var response = await Api.ConfirmAsync(Guid.CreateVersion7(), token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_token");
    }

    [Fact]
    public async Task Confirm_WithTokenFromEmail_Returns204_ThenLoginSucceeds()
    {
        (await Api.RegisterAsync("dung@example.com")).Dispose();
        var (userId, token) = FakeEmailSender.ParseConfirmationLink(Factory.Emails.Messages[0]);

        using var confirm = await Api.ConfirmAsync(userId, token);
        confirm.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var login = await Api.LoginAsync("dung@example.com");
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var me = await Api.GetMeAsync(
            (
                await login.Content.ReadFromJsonAsync<Application.Auth.Common.AuthResponse>(Ct)
            )!.AccessToken
        );
        (await AuthApi.ReadMeAsync(me)).EmailConfirmed.ShouldBeTrue();
    }

    [Fact]
    public async Task Resend_ForUnconfirmedUser_Returns202_AndSendsNewWorkingEmail()
    {
        (await Api.RegisterAsync("guilai@example.com")).Dispose();

        using var response = await Api.Client.PostAsJsonAsync(
            "/api/auth/resend-confirmation",
            new { email = "guilai@example.com" },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var mails = Factory.Emails.SentTo("guilai@example.com");
        mails.Count.ShouldBe(2);
        var (userId, token) = FakeEmailSender.ParseConfirmationLink(mails[1]);
        (await Api.ConfirmAsync(userId, token)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Resend_ForUnknownEmail_Returns202_WithoutSendingMail()
    {
        using var response = await Api.Client.PostAsJsonAsync(
            "/api/auth/resend-confirmation",
            new { email = "khongton@example.com" },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        Factory.Emails.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Resend_ForConfirmedUser_Returns202_WithoutSendingMail()
    {
        await Api.RegisterConfirmedAsync("roi@example.com");
        Factory.Emails.Clear();

        using var response = await Api.Client.PostAsJsonAsync(
            "/api/auth/resend-confirmation",
            new { email = "roi@example.com" },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        Factory.Emails.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Confirm_WithValidToken_ButWrongPassword_Returns400InvalidToken_StaysUnconfirmed()
    {
        (await Api.RegisterAsync("saimk@example.com")).Dispose();
        var (userId, token) = FakeEmailSender.ParseConfirmationLink(Factory.Emails.Messages[0]);

        using var response = await Api.ConfirmAsync(userId, token, "khongphaimatkhau1");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_token");
        using var login = await Api.LoginAsync("saimk@example.com");
        (await AuthApi.ReadProblemCodeAsync(login)).ShouldBe("auth.email_not_confirmed");
    }

    [Fact]
    public async Task Confirm_WrongPasswordFiveTimes_LocksAccount()
    {
        (await Api.RegisterAsync("khoaxn@example.com")).Dispose();
        var (userId, token) = FakeEmailSender.ParseConfirmationLink(Factory.Emails.Messages[0]);
        for (var i = 0; i < 5; i++)
        {
            (await Api.ConfirmAsync(userId, token, "saimatkhau9")).Dispose();
        }

        // Đúng cả token lẫn mật khẩu nhưng đang khoá → từ chối, vẫn chưa xác nhận.
        using var confirm = await Api.ConfirmAsync(userId, token);
        confirm.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await AuthApi.ReadProblemCodeAsync(confirm)).ShouldBe("auth.locked_out");
        using var login = await Api.LoginAsync("khoaxn@example.com");
        (await AuthApi.ReadProblemCodeAsync(login)).ShouldBe("auth.locked_out");
    }

    [Fact]
    public async Task Confirm_WithoutPassword_Returns400WithPasswordError()
    {
        (await Api.RegisterAsync("thieumk@example.com")).Dispose();
        var (userId, token) = FakeEmailSender.ParseConfirmationLink(Factory.Emails.Messages[0]);

        using var response = await Api.Client.PostAsJsonAsync(
            "/api/auth/confirm-email",
            new { userId, token },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("errors").TryGetProperty("password", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task ConfirmationMail_UsesGenericGreeting_NotUserSuppliedName_AndWarnsToIgnore()
    {
        (
            await Api.RegisterAsync("chao@example.com", fullName: "Nhận Thưởng Ngay Tại Đây")
        ).Dispose();

        var mail = Factory.Emails.SentTo("chao@example.com").ShouldHaveSingleItem();

        mail.ToName.ShouldBeNull();
        foreach (var body in new[] { mail.TextBody, mail.HtmlBody })
        {
            body.ShouldNotContain("Nhận Thưởng");
            body.ShouldContain("Chào bạn");
            body.ShouldContain("Nếu bạn không tạo tài khoản này");
            body.ShouldContain("mật khẩu bạn đã đặt lúc đăng ký");
        }
    }
}
