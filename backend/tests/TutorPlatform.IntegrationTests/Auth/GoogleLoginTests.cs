using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

public class GoogleLoginTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    private string GoogleToken(
        string email,
        string subject = "google-sub-1",
        bool emailVerified = true,
        string? name = "Trần Thị Google"
    ) => Factory.Google.Issue(new GoogleUserInfo(subject, email, emailVerified, name));

    private static async Task<AuthResponse> ReadAuthAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;

    private async Task<AppUser?> FindUserAsync(string email)
    {
        await using var scope = Factory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await users.FindByEmailAsync(email);
    }

    private async Task<IList<UserLoginInfo>> LoginsAsync(string email)
    {
        await using var scope = Factory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await users.GetLoginsAsync((await users.FindByEmailAsync(email))!);
    }

    [Fact]
    public async Task NewUser_CreatesConfirmedStudent_WithGoogleLogin_AndProfile()
    {
        using var response = await Api.GoogleLoginAsync(GoogleToken("moi@gmail.com", "sub-moi"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = await ReadAuthAsync(response);
        auth.User.Email.ShouldBe("moi@gmail.com");
        auth.User.FullName.ShouldBe("Trần Thị Google");
        auth.User.Roles.ShouldBe(["Student"]);

        var user = (await FindUserAsync("moi@gmail.com")).ShouldNotBeNull();
        user.EmailConfirmed.ShouldBeTrue();
        user.PasswordHash.ShouldBeNull();
        var login = (await LoginsAsync("moi@gmail.com")).ShouldHaveSingleItem();
        login.LoginProvider.ShouldBe("Google");
        login.ProviderKey.ShouldBe("sub-moi");

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.StudentProfiles.CountAsync(p => p.UserId == user.Id, Ct)).ShouldBe(1);

        (await Api.GetMeAsync(auth.AccessToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await Api.RefreshAsync(auth.RefreshToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task NewUser_WithTutorRole_CreatesTutor_WithoutStudentProfile()
    {
        using var response = await Api.GoogleLoginAsync(
            GoogleToken("giasu@gmail.com", "sub-gs"),
            "Tutor"
        );

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAuthAsync(response)).User.Roles.ShouldBe(["Tutor"]);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.StudentProfiles.CountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task AdminRole_Returns400()
    {
        using var response = await Api.GoogleLoginAsync(GoogleToken("ad@gmail.com"), "Admin");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("errors").TryGetProperty("role", out _).ShouldBeTrue();
        (await FindUserAsync("ad@gmail.com")).ShouldBeNull();
    }

    [Fact]
    public async Task ExistingGoogleLogin_SignsInSameUser_IgnoringRequestedRole()
    {
        var first = await ReadAuthAsync(
            await Api.GoogleLoginAsync(GoogleToken("lai@gmail.com", "sub-lai"))
        );

        using var second = await Api.GoogleLoginAsync(
            GoogleToken("lai@gmail.com", "sub-lai"),
            "Tutor"
        );

        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = await ReadAuthAsync(second);
        auth.User.Id.ShouldBe(first.User.Id);
        auth.User.Roles.ShouldBe(["Student"]);
        (await LoginsAsync("lai@gmail.com")).Count.ShouldBe(1);
    }

    [Fact]
    public async Task ExistingGoogleLogin_MatchedBySubject_EvenIfGoogleEmailChanged()
    {
        var first = await ReadAuthAsync(
            await Api.GoogleLoginAsync(GoogleToken("cu@gmail.com", "sub-doi"))
        );

        using var response = await Api.GoogleLoginAsync(GoogleToken("moi2@gmail.com", "sub-doi"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAuthAsync(response)).User.Id.ShouldBe(first.User.Id);
    }

    [Fact]
    public async Task ExistingConfirmedPasswordUser_SameEmail_LinksAndSignsIn_PasswordStillWorks()
    {
        var userId = await Api.RegisterConfirmedAsync("coroi@gmail.com", role: "Tutor");

        using var response = await Api.GoogleLoginAsync(GoogleToken("coroi@gmail.com", "sub-x"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = await ReadAuthAsync(response);
        auth.User.Id.ShouldBe(userId);
        auth.User.Roles.ShouldBe(["Tutor"]);
        (await LoginsAsync("coroi@gmail.com")).ShouldHaveSingleItem().ProviderKey.ShouldBe("sub-x");
        (await Api.LoginAsync("coroi@gmail.com")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ExistingUnconfirmedUser_SameEmail_ConfirmsLinks_AndRemovesPassword()
    {
        // Kẻ tấn công đăng ký trước bằng email của nạn nhân (không xác nhận được vì không có hộp thư).
        (await Api.RegisterAsync("nannhan@gmail.com", "matkhaukecap1")).Dispose();

        using var response = await Api.GoogleLoginAsync(GoogleToken("nannhan@gmail.com", "sub-nn"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var user = (await FindUserAsync("nannhan@gmail.com")).ShouldNotBeNull();
        user.EmailConfirmed.ShouldBeTrue();
        user.PasswordHash.ShouldBeNull();
        (await LoginsAsync("nannhan@gmail.com")).ShouldHaveSingleItem();

        // Mật khẩu do người chưa chứng minh sở hữu email đặt không còn đăng nhập được.
        using var attacker = await Api.LoginAsync("nannhan@gmail.com", "matkhaukecap1");
        attacker.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task EmailNotVerifiedByGoogle_Returns401_NoUserCreated()
    {
        using var response = await Api.GoogleLoginAsync(
            GoogleToken("chuaxm@gmail.com", emailVerified: false)
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_google_token");
        (await FindUserAsync("chuaxm@gmail.com")).ShouldBeNull();
    }

    [Fact]
    public async Task EmailNotVerified_DoesNotLinkExistingAccount()
    {
        await Api.RegisterConfirmedAsync("coroi2@gmail.com");

        using var response = await Api.GoogleLoginAsync(
            GoogleToken("coroi2@gmail.com", emailVerified: false)
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await LoginsAsync("coroi2@gmail.com")).ShouldBeEmpty();
    }

    [Fact]
    public async Task InvalidToken_Returns401()
    {
        using var response = await Api.GoogleLoginAsync("token-gia-mao");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.invalid_google_token");
    }

    [Fact]
    public async Task EmptyToken_Returns400()
    {
        using var response = await Api.GoogleLoginAsync("");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("errors").TryGetProperty("idToken", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task TempLockedByWrongPasswords_StillSignsInWithGoogle_AndRefreshes()
    {
        // Kẻ biết email cố tình nhập sai 5 lần để khoá → không được chặn chủ tài khoản đăng nhập bằng Google.
        await Api.RegisterConfirmedAsync("bikhoa@gmail.com");
        for (var i = 0; i < 5; i++)
        {
            (await Api.LoginAsync("bikhoa@gmail.com", "saimatkhau9")).Dispose();
        }

        using (var locked = await Api.LoginAsync("bikhoa@gmail.com"))
        {
            (await AuthApi.ReadProblemCodeAsync(locked)).ShouldBe("auth.locked_out");
        }

        using var response = await Api.GoogleLoginAsync(GoogleToken("bikhoa@gmail.com", "sub-k"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await LoginsAsync("bikhoa@gmail.com")).ShouldHaveSingleItem();
        var auth = await ReadAuthAsync(response);
        (await Api.RefreshAsync(auth.RefreshToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AdminLockedUser_SameEmail_Returns403LockedOut_WithoutLinking()
    {
        var userId = await Api.RegisterConfirmedAsync("adminkhoa@gmail.com");
        await LockByAdminAsync(userId);

        using var response = await Api.GoogleLoginAsync(
            GoogleToken("adminkhoa@gmail.com", "sub-ak")
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.locked_out");
        (await LoginsAsync("adminkhoa@gmail.com")).ShouldBeEmpty();
    }

    private async Task LockByAdminAsync(Guid userId)
    {
        await using var scope = Factory.CreateScope();
        await scope
            .ServiceProvider.GetRequiredService<IIdentityService>()
            .LockUntilUnlockedAsync(userId, Ct);
    }

    [Fact]
    public async Task AdminLockedUser_WithExistingGoogleLogin_Returns403LockedOut()
    {
        var first = await ReadAuthAsync(
            await Api.GoogleLoginAsync(GoogleToken("khoa2@gmail.com", "sub-k2"))
        );
        await LockByAdminAsync(first.User.Id);

        using var response = await Api.GoogleLoginAsync(GoogleToken("khoa2@gmail.com", "sub-k2"));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.locked_out");
    }

    [Fact]
    public async Task NotConfigured_Returns404GoogleDisabled()
    {
        await using var disabled = Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.PostConfigure<GoogleAuthOptions>(o => o.ClientIds = [])
            )
        );
        using var client = disabled.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/google",
            new { idToken = GoogleToken("tat@gmail.com") },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.google_disabled");
        (await FindUserAsync("tat@gmail.com")).ShouldBeNull();
    }
}
