using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Auth.Register;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

public class RegisterLoginTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    [Fact]
    public async Task Register_Student_Returns201_WithoutTokens_AndSendsOneConfirmationEmail()
    {
        using var response = await Api.RegisterAsync(
            "hocvien@example.com",
            fullName: "  Trần Thị B  "
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location?.OriginalString.ShouldBe("/api/users/me");
        var body = await response.Content.ReadAsStringAsync(Ct);
        body.ShouldNotContain("accessToken", Case.Insensitive);
        body.ShouldNotContain("refreshToken", Case.Insensitive);
        var user = (await response.Content.ReadFromJsonAsync<RegisteredUserDto>(Ct))!;
        user.Email.ShouldBe("hocvien@example.com");
        user.FullName.ShouldBe("Trần Thị B");
        user.Roles.ShouldBe(["Student"]);
        user.EmailConfirmed.ShouldBeFalse();

        var mails = Factory.Emails.SentTo("hocvien@example.com");
        mails.Count.ShouldBe(1);
        var (userId, token) = FakeEmailSender.ParseConfirmationLink(mails[0]);
        userId.ShouldBe(user.Id);
        token.ShouldNotBeNullOrWhiteSpace();
        mails[0].HtmlBody.ShouldContain("http://localhost:5173/confirm-email?userId=");
    }

    [Fact]
    public async Task Register_Student_CreatesStudentProfile()
    {
        using var response = await Api.RegisterAsync("hv@example.com");
        var user = (await response.Content.ReadFromJsonAsync<RegisteredUserDto>(Ct))!;

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.StudentProfiles.CountAsync(p => p.UserId == user.Id, Ct)).ShouldBe(1);
        (await db.TutorProfiles.CountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Register_Tutor_AssignsRole_ButDoesNotCreateAnyProfile()
    {
        using var response = await Api.RegisterAsync("giasu@example.com", role: "Tutor");

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var user = (await response.Content.ReadFromJsonAsync<RegisteredUserDto>(Ct))!;
        user.Roles.ShouldBe(["Tutor"]);

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.TutorProfiles.CountAsync(Ct)).ShouldBe(0);
        (await db.StudentProfiles.CountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Register_DuplicateEmail_CaseInsensitive_Returns409()
    {
        using var first = await Api.RegisterAsync("trung@example.com");
        first.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var second = await Api.RegisterAsync("TRUNG@example.com");

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await AuthApi.ReadProblemCodeAsync(second)).ShouldBe("auth.email_taken");
        Factory.Emails.Messages.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("khong-phai-email", "matkhau123", "Tên", "Student", "email")]
    [InlineData("a@example.com", "ngan1", "Tên", "Student", "password")]
    [InlineData("a@example.com", "chikhongcoso", "Tên", "Student", "password")]
    [InlineData("a@example.com", "1234567890", "Tên", "Student", "password")]
    [InlineData("a@example.com", "matkhau123", "   ", "Student", "fullName")]
    [InlineData(
        "a@example.com",
        "matkhau123",
        "Nhận quà www.lua-dao.example",
        "Student",
        "fullName"
    )]
    [InlineData("a@example.com", "matkhau123", "Xem http://lua-dao.example", "Student", "fullName")]
    [InlineData("a@example.com", "matkhau123", "Tên", "Admin", "role")]
    [InlineData("a@example.com", "matkhau123", "Tên", "Superuser", "role")]
    public async Task Register_InvalidInput_Returns400_WithFieldErrors(
        string email,
        string password,
        string fullName,
        string role,
        string field
    )
    {
        using var response = await Api.RegisterAsync(email, password, fullName, role);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
        Factory.Emails.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Login_Confirmed_Returns200_WithTokenPair()
    {
        await Api.RegisterConfirmedAsync("ok@example.com");

        using var response = await Api.LoginAsync("OK@example.com");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
        auth.AccessToken.ShouldNotBeNullOrWhiteSpace();
        auth.RefreshToken.ShouldNotBeNullOrWhiteSpace();
        var now = Factory.Time.GetUtcNow();
        auth.AccessTokenExpiresAt.ShouldBe(now.AddMinutes(15), TimeSpan.FromSeconds(1));
        auth.RefreshTokenExpiresAt.ShouldBe(now.AddDays(7), TimeSpan.FromSeconds(1));
        auth.User.Email.ShouldBe("ok@example.com");
        auth.User.Roles.ShouldBe(["Student"]);
    }

    [Fact]
    public async Task Login_UnknownEmail_AndWrongPassword_ReturnSameProblem()
    {
        await Api.RegisterConfirmedAsync("that@example.com");

        using var unknown = await Api.LoginAsync("khongco@example.com");
        using var wrong = await Api.LoginAsync("that@example.com", "saimatkhau9");

        unknown.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var a = await AuthApi.ReadJsonAsync(unknown);
        using var b = await AuthApi.ReadJsonAsync(wrong);
        a.RootElement.GetProperty("code").GetString().ShouldBe("auth.invalid_credentials");
        b.RootElement.GetProperty("code").GetString().ShouldBe("auth.invalid_credentials");
        a.RootElement.GetProperty("detail")
            .GetString()
            .ShouldBe(b.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Login_EmptyBody_Returns400()
    {
        using var response = await Api.LoginAsync("", "");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_LocksOutAfterFiveFailures_EvenCorrectPasswordRejected()
    {
        await Api.RegisterConfirmedAsync("khoa@example.com");

        for (var i = 0; i < 5; i++)
        {
            using var failed = await Api.LoginAsync("khoa@example.com", "saimatkhau9");
            failed.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        using var correct = await Api.LoginAsync("khoa@example.com");

        correct.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await AuthApi.ReadProblemCodeAsync(correct)).ShouldBe("auth.locked_out");
    }

    [Fact]
    public async Task Login_FailureCount_ResetsAfterSuccessfulLogin()
    {
        await Api.RegisterConfirmedAsync("reset@example.com");
        for (var i = 0; i < 4; i++)
        {
            (await Api.LoginAsync("reset@example.com", "saimatkhau9")).Dispose();
        }

        (await Api.LoginAsync("reset@example.com")).StatusCode.ShouldBe(HttpStatusCode.OK);
        for (var i = 0; i < 4; i++)
        {
            (await Api.LoginAsync("reset@example.com", "saimatkhau9")).Dispose();
        }

        using var stillOk = await Api.LoginAsync("reset@example.com");
        stillOk.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_TenConcurrentWrongPasswords_LocksAccount()
    {
        await Api.RegisterConfirmedAsync("songsong@example.com");

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 10)
                .Select(_ =>
                    new AuthApi(Factory, Factory.CreateClient()).LoginAsync(
                        "songsong@example.com",
                        "saimatkhau9"
                    )
                )
        );
        foreach (var r in responses)
        {
            r.Dispose();
        }

        // Mỗi lần sai đều được đếm (không mất do xung đột concurrency stamp) → đủ 5 lần → khoá.
        using var login = await Api.LoginAsync("songsong@example.com");
        login.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await AuthApi.ReadProblemCodeAsync(login)).ShouldBe("auth.locked_out");
    }

    [Fact]
    public async Task AuthEndpoint_BodyOver64KB_Returns413ProblemDetails()
    {
        var huge = new string('a', 70 * 1024);

        using var response = await Api.Client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "a@example.com", password = huge },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("status").GetInt32().ShouldBe(413);
    }

    [Fact]
    public async Task AuthEndpoint_BodyUnderLimit_IsProcessedNormally()
    {
        // Mật khẩu 1000 ký tự (dưới 64 KB) vẫn tới validator → 400 thay vì 413.
        using var response = await Api.LoginAsync("a@example.com", new string('a', 1000));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
