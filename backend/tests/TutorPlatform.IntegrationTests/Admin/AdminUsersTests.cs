using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TutorPlatform.Application.Admin.Users.ListUsers;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Admin;

public class AdminUsersTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string UsersUrl = "/api/admin/users";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api { get; } = new(factory, factory.CreateClient());

    [Fact]
    public async Task List_Anonymous_Returns401()
    {
        using var response = await Factory.CreateClient().GetAsync(UsersUrl, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("Student")]
    [InlineData("Tutor")]
    public async Task List_NonAdmin_Returns403(string role)
    {
        using var client = Factory.CreateAuthenticatedClient(role);

        using var response = await client.GetAsync(UsersUrl, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("Student")]
    [InlineData("Tutor")]
    public async Task Lock_NonAdmin_Returns403(string role)
    {
        using var client = Factory.CreateAuthenticatedClient(role);

        using var response = await client.PostAsync(
            $"{UsersUrl}/{Guid.CreateVersion7()}/lock",
            null,
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task List_Admin_PagesNewestFirst_WithTotals()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var ids = new List<Guid>();
        for (var i = 1; i <= 4; i++)
        {
            Factory.Time.Advance(TimeSpan.FromSeconds(1));
            ids.Add(await Factory.CreateUserAsync($"u{i}@example.com", "Student", $"Học viên {i}"));
        }

        var page1 = await ListAsync(token, "?page=1&pageSize=2");
        var page3 = await ListAsync(token, "?page=3&pageSize=2");

        page1.TotalCount.ShouldBe(5);
        page1.TotalPages.ShouldBe(3);
        page1.Page.ShouldBe(1);
        page1.PageSize.ShouldBe(2);
        page1.Items.Select(u => u.Id).ShouldBe([ids[3], ids[2]]);
        page3.Items.Count.ShouldBe(1);
        page3.Items[0].Email.ShouldBe("admin@example.com");
        page3.Items[0].Roles.ShouldBe(["Admin"]);
        page3.Items[0].EmailConfirmed.ShouldBeTrue();
        page3.Items[0].IsLocked.ShouldBeFalse();
    }

    [Fact]
    public async Task List_DoesNotExposeSecrets()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        using var response = await SendAsync(HttpMethod.Get, UsersUrl, token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = await AuthApi.ReadJsonAsync(response);
        var item = json.RootElement.GetProperty("items")[0];
        item.EnumerateObject()
            .Select(p => p.Name)
            .ShouldBe(
                ["id", "email", "fullName", "roles", "emailConfirmed", "isLocked", "createdAt"],
                ignoreOrder: true
            );
    }

    [Fact]
    public async Task List_SearchMatchesEmailOrFullName_CaseInsensitive()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        await Factory.CreateUserAsync("lan.tran@example.com", "Tutor", "Trần Thị Lan");
        await Factory.CreateUserAsync("binh@example.com", "Student", "Lê Văn Bình");
        await Factory.CreateUserAsync("100%@example.com", "Student", "Phần trăm");

        (await ListAsync(token, "?search=TRẦN"))
            .Items.Select(u => u.Email)
            .ShouldBe(["lan.tran@example.com"]);
        (await ListAsync(token, "?search=BINH@"))
            .Items.Select(u => u.Email)
            .ShouldBe(["binh@example.com"]);
        // Ký tự đại diện của LIKE được hiểu theo nghĩa đen.
        (await ListAsync(token, "?search=%25"))
            .Items.Select(u => u.Email)
            .ShouldBe(["100%@example.com"]);
        (await ListAsync(token, "?search=khong-co-ai")).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task List_FilterByRole_CaseInsensitive()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        await Factory.CreateUserAsync("t1@example.com", "Tutor");
        await Factory.CreateUserAsync("t2@example.com", "Tutor");
        await Factory.CreateUserAsync("s1@example.com", "Student");

        var tutors = await ListAsync(token, "?role=tutor");

        tutors.TotalCount.ShouldBe(2);
        tutors.Items.ShouldAllBe(u => u.Roles.Count == 1 && u.Roles[0] == "Tutor");
    }

    [Fact]
    public async Task List_UnknownRole_Returns400()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        using var response = await SendAsync(HttpMethod.Get, $"{UsersUrl}?role=Hacker", token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("errors").TryGetProperty("role", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task List_PageSizeAboveMax_IsClampedTo100()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        var page = await ListAsync(token, "?pageSize=1000");

        page.PageSize.ShouldBe(PageRequest.MaxPageSize);
    }

    [Fact]
    public async Task Lock_BlocksLoginAndRefresh_UnlockRestoresLogin()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var session = await Api.SignUpAndLoginAsync("bikhoa@example.com");

        using (var locked = await SendAsync(HttpMethod.Post, LockUrl(session.User.Id), token))
        {
            locked.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var login = await Api.LoginAsync("bikhoa@example.com"))
        {
            login.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await AuthApi.ReadProblemCodeAsync(login)).ShouldBe("auth.locked_out");
        }

        using (var refresh = await Api.RefreshAsync(session.RefreshToken))
        {
            refresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        var listed = await ListAsync(token, "?search=bikhoa");
        listed.Items.Single().IsLocked.ShouldBeTrue();

        using (var unlocked = await SendAsync(HttpMethod.Post, UnlockUrl(session.User.Id), token))
        {
            unlocked.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var login = await Api.LoginAsync("bikhoa@example.com"))
        {
            login.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (await ListAsync(token, "?search=bikhoa")).Items.Single().IsLocked.ShouldBeFalse();
    }

    [Fact]
    public async Task Lock_IsNotLiftedByPasswordReset()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var userId = await Api.RegisterConfirmedAsync("datlai@example.com");
        (await SendAsync(HttpMethod.Post, LockUrl(userId), token)).Dispose();

        (await Api.ForgotPasswordAsync("datlai@example.com")).Dispose();
        var (_, resetToken) = FakeEmailSender.ParsePasswordResetLink(
            Factory.Emails.SentTo("datlai@example.com")[^1]
        );
        using (var reset = await Api.ResetPasswordAsync(userId, resetToken, "matkhaumoi456"))
        {
            reset.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var login = await Api.LoginAsync("datlai@example.com", "matkhaumoi456");
        login.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await AuthApi.ReadProblemCodeAsync(login)).ShouldBe("auth.locked_out");
    }

    [Fact]
    public async Task Lock_Self_Returns400()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var me = await AuthApi.ReadMeAsync(await Api.GetMeAsync(token));

        using var response = await SendAsync(HttpMethod.Post, LockUrl(me.Id), token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("admin.cannot_lock_self");
    }

    [Fact]
    public async Task Lock_OtherAdmin_Returns400()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        var otherAdmin = await Factory.CreateUserAsync("admin2@example.com", "Admin");

        using var response = await SendAsync(HttpMethod.Post, LockUrl(otherAdmin), token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("admin.cannot_lock_admin");
    }

    [Theory]
    [InlineData("lock")]
    [InlineData("unlock")]
    public async Task LockOrUnlock_UnknownUser_Returns404(string action)
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        using var response = await SendAsync(
            HttpMethod.Post,
            $"{UsersUrl}/{Guid.CreateVersion7()}/{action}",
            token
        );

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("admin.user_not_found");
    }

    private static string LockUrl(Guid id) => $"{UsersUrl}/{id}/lock";

    private static string UnlockUrl(Guid id) => $"{UsersUrl}/{id}/unlock";

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string token)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Api.Client.SendAsync(request, Ct);
    }

    private async Task<PagedResult<UserSummaryDto>> ListAsync(string token, string queryString)
    {
        using var response = await SendAsync(HttpMethod.Get, UsersUrl + queryString, token);
        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync(Ct)
        );
        return (
            await response.Content.ReadFromJsonAsync<PagedResult<UserSummaryDto>>(
                JsonSerializerOptions.Web,
                Ct
            )
        )!;
    }
}
