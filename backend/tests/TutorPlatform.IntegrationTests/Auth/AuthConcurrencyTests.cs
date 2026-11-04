using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

/// <summary>Request song song cùng tạo một tài khoản, và Google <c>sub</c> được ưu tiên hơn email.</summary>
public class AuthConcurrencyTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    private async Task<(int Users, int StudentProfiles, int Logins)> CountsAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (
            await db.Users.CountAsync(Ct),
            await db.StudentProfiles.CountAsync(Ct),
            await db.UserLogins.CountAsync(Ct)
        );
    }

    private static void DisposeAll(IEnumerable<HttpResponseMessage> responses)
    {
        foreach (var r in responses)
        {
            r.Dispose();
        }
    }

    [Fact]
    public async Task Register_ConcurrentSameEmail_OneCreated_OthersConflict()
    {
        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 5)
                .Select(i =>
                    new AuthApi(Factory, Factory.CreateClient()).RegisterAsync(
                        i % 2 == 0 ? "trung@example.com" : "TRUNG@example.com"
                    )
                )
        );

        try
        {
            responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
            foreach (var conflict in responses.Where(r => r.StatusCode != HttpStatusCode.Created))
            {
                conflict.StatusCode.ShouldBe(HttpStatusCode.Conflict);
                (await AuthApi.ReadProblemCodeAsync(conflict)).ShouldBe("auth.email_taken");
            }

            var (users, profiles, _) = await CountsAsync();
            users.ShouldBe(1);
            profiles.ShouldBe(1);
            Factory.Emails.SentTo("trung@example.com").Count.ShouldBe(1);
        }
        finally
        {
            DisposeAll(responses);
        }
    }

    [Fact]
    public async Task GoogleFirstLogin_ConcurrentSameSubject_CreatesExactlyOneAccount_No5xx()
    {
        var token = Factory.Google.Issue(
            new GoogleUserInfo("sub-songsong", "songsong@gmail.com", true, "Người Song Song")
        );

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 4)
                .Select(_ => new AuthApi(Factory, Factory.CreateClient()).GoogleLoginAsync(token))
        );

        try
        {
            responses.ShouldContain(r => r.StatusCode == HttpStatusCode.OK);
            responses.ShouldAllBe(r =>
                r.StatusCode == HttpStatusCode.OK || r.StatusCode == HttpStatusCode.Conflict
            );

            var (users, profiles, logins) = await CountsAsync();
            users.ShouldBe(1);
            profiles.ShouldBe(1);
            logins.ShouldBe(1);

            // Sau cơn tranh chấp, đăng nhập lại luôn thành công vào đúng tài khoản đó.
            using var again = await Api.GoogleLoginAsync(token);
            again.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            DisposeAll(responses);
        }
    }

    [Fact]
    public async Task GoogleLogin_LinkedSubject_WithEmailOfAnotherUser_SignsInSubjectOwner_NotOtherUser()
    {
        // A đã liên kết Google (sub-a). Sau đó Google trả email trùng tài khoản B (vd. A đổi email Google) →
        // phải nhận diện theo sub, không được liên kết/đăng nhập vào B.
        using var first = await Api.GoogleLoginAsync(
            Factory.Google.Issue(new GoogleUserInfo("sub-a", "a@gmail.com", true, "Người A"))
        );
        var a = (await first.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
        var b = await Api.RegisterConfirmedAsync("b@gmail.com");

        using var response = await Api.GoogleLoginAsync(
            Factory.Google.Issue(new GoogleUserInfo("sub-a", "b@gmail.com", true, "Người A"))
        );

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
        auth.User.Id.ShouldBe(a.User.Id);
        auth.User.Id.ShouldNotBe(b);

        await using var scope = Factory.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var userB = (await userManager.FindByIdAsync(b.ToString())).ShouldNotBeNull();
        (await userManager.GetLoginsAsync(userB)).ShouldBeEmpty();
        (await userManager.HasPasswordAsync(userB)).ShouldBeTrue();
    }
}
