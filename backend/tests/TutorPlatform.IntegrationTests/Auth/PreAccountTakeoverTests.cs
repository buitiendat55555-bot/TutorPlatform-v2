using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

/// <summary>
/// Kịch bản chiếm tài khoản đăng ký trước: kẻ xấu đăng ký bằng email của nạn nhân với mật khẩu của mình, chờ nạn nhân
/// bấm link xác nhận trong mail để "kích hoạt" mật khẩu của kẻ xấu.
/// </summary>
public class PreAccountTakeoverTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string VictimEmail = "nannhan@example.com";
    private const string AttackerPassword = "matkhaukexau1";
    private const string VictimPassword = "matkhaunannhan2";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    private async Task<bool> IsEmailConfirmedAsync()
    {
        await using var scope = Factory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return (await users.FindByEmailAsync(VictimEmail))!.EmailConfirmed;
    }

    [Fact]
    public async Task VictimClickingConfirmLink_DoesNotActivateAttackersPassword_VictimRecoversViaReset()
    {
        // 1. Kẻ xấu đăng ký trước bằng email nạn nhân.
        using (var register = await Api.RegisterAsync(VictimEmail, AttackerPassword))
        {
            register.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        // 2. Nạn nhân nhận mail, bấm link nhưng không biết mật khẩu kẻ xấu đặt → 400, vẫn chưa xác nhận.
        var (userId, confirmToken) = FakeEmailSender.ParseConfirmationLink(
            Factory.Emails.SentTo(VictimEmail).ShouldHaveSingleItem()
        );
        using (var confirm = await Api.ConfirmAsync(userId, confirmToken, VictimPassword))
        {
            confirm.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await AuthApi.ReadProblemCodeAsync(confirm)).ShouldBe("auth.invalid_token");
        }

        (await IsEmailConfirmedAsync()).ShouldBeFalse();
        using (var attackerLogin = await Api.LoginAsync(VictimEmail, AttackerPassword))
        {
            (await AuthApi.ReadProblemCodeAsync(attackerLogin)).ShouldBe(
                "auth.email_not_confirmed"
            );
        }

        // 3. Nạn nhân thử đăng ký → 409 gợi ý "Quên mật khẩu".
        using (var again = await Api.RegisterAsync(VictimEmail, VictimPassword))
        {
            again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            using var json = await AuthApi.ReadJsonAsync(again);
            json.RootElement.GetProperty("code").GetString().ShouldBe("auth.email_taken");
            json.RootElement.GetProperty("detail")
                .GetString()
                .ShouldNotBeNull()
                .ShouldContain("Quên mật khẩu");
        }

        // 4. Nạn nhân quên mật khẩu → đặt lại → email được xác nhận, mật khẩu là của nạn nhân.
        Factory.Emails.Clear();
        (await Api.ForgotPasswordAsync(VictimEmail)).StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var (resetUserId, resetToken) = FakeEmailSender.ParsePasswordResetLink(
            Factory.Emails.SentTo(VictimEmail).ShouldHaveSingleItem()
        );
        using (var reset = await Api.ResetPasswordAsync(resetUserId, resetToken, VictimPassword))
        {
            reset.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        (await IsEmailConfirmedAsync()).ShouldBeTrue();
        (await Api.LoginAsync(VictimEmail, VictimPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using (var attackerLogin = await Api.LoginAsync(VictimEmail, AttackerPassword))
        {
            attackerLogin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        // Link xác nhận cũ (security stamp đã đổi) không dùng lại được, kể cả với mật khẩu của kẻ xấu.
        (await Api.ConfirmAsync(userId, confirmToken, AttackerPassword)).StatusCode.ShouldBe(
            HttpStatusCode.BadRequest
        );

        // 5. Google login cùng email sau khi nạn nhân đã lấy lại tài khoản → liên kết bình thường, giữ mật khẩu.
        var google = Factory.Google.Issue(
            new GoogleUserInfo("sub-nannhan", VictimEmail, true, "Nạn Nhân")
        );
        using (var googleLogin = await Api.GoogleLoginAsync(google))
        {
            googleLogin.StatusCode.ShouldBe(HttpStatusCode.OK);
            using var json = await AuthApi.ReadJsonAsync(googleLogin);
            json.RootElement.GetProperty("user").GetProperty("id").GetGuid().ShouldBe(userId);
        }

        (await Api.LoginAsync(VictimEmail, VictimPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Confirm_ForGoogleAccountWithoutPassword_Returns400()
    {
        var google = Factory.Google.Issue(new GoogleUserInfo("sub-g", "g@example.com", true, "G"));
        using var login = await Api.GoogleLoginAsync(google);
        using var json = await AuthApi.ReadJsonAsync(login);
        var userId = json.RootElement.GetProperty("user").GetProperty("id").GetGuid();

        using var response = await Api.Client.PostAsJsonAsync(
            "/api/auth/confirm-email",
            new
            {
                userId,
                token = "dG9rZW4tc2Fp",
                password = "batky12345",
            },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_token");
    }

    [Fact]
    public async Task GoogleLinking_ClearsRevocationCache_OldStampRejectedAndNewTokenAcceptedImmediately()
    {
        using (var register = await Api.RegisterAsync(VictimEmail, AttackerPassword))
        {
            register.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        string oldHash;
        Guid userId;
        await using (var scope = Factory.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = (await users.FindByEmailAsync(VictimEmail))!;
            userId = user.Id;
            var signingKey = scope
                .ServiceProvider.GetRequiredService<IOptions<JwtOptions>>()
                .Value.SigningKey;
            oldHash = SecurityStampClaim.Compute(user.SecurityStamp!, signingKey);
        }

        // Làm nóng đệm kiểm tra thu hồi bằng stamp cũ (như một request mang token cũ vừa đi qua).
        var checker = Factory.Services.GetRequiredService<AccessTokenStatusChecker>();
        (await checker.IsActiveAsync(userId, oldHash, Ct)).ShouldBeTrue();

        var google = Factory.Google.Issue(
            new GoogleUserInfo("sub-nannhan2", VictimEmail, true, "Nạn Nhân")
        );
        using var googleLogin = await Api.GoogleLoginAsync(google);
        googleLogin.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = (await googleLogin.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;

        // Ngay lập tức (không chờ hết hạn đệm): stamp cũ bị từ chối, token mới dùng được.
        (await checker.IsActiveAsync(userId, oldHash, Ct)).ShouldBeFalse();
        using var me = await Api.GetMeAsync(auth.AccessToken);
        me.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
