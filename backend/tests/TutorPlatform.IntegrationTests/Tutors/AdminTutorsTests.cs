using System.Net;
using System.Net.Http.Json;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Tutors;

/// <summary><c>/api/admin/tutors</c>: danh sách, chi tiết, tải bằng cấp, duyệt/từ chối hồ sơ gia sư.</summary>
public class AdminTutorsTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Url = "/api/admin/tutors";

    private AuthApi Auth { get; } = new(factory, factory.CreateClient());

    private TutorApi Api { get; } = new(factory.CreateClient());

    private async Task<(string Token, Guid ProfileId)> TutorWithProfileAsync(string email)
    {
        var token = (await Auth.SignUpAndLoginAsync(email, "Tutor")).AccessToken;
        return (token, await Api.CreateProfileAsync(token));
    }

    private Task<HttpResponseMessage> RejectAsync(string admin, Guid id, string? reason) =>
        Api.SendAsync(
            HttpMethod.Post,
            $"{Url}/{id}/reject",
            admin,
            JsonContent.Create(new { reason })
        );

    [Theory]
    [InlineData("Student")]
    [InlineData("Tutor")]
    public async Task AdminEndpoints_NonAdmin_Returns403(string role)
    {
        using var client = Factory.CreateAuthenticatedClient(role);
        var id = Guid.CreateVersion7();
        var ct = TestContext.Current.CancellationToken;

        using var list = await client.GetAsync(Url, ct);
        using var detail = await client.GetAsync($"{Url}/{id}", ct);
        using var file = await client.GetAsync($"{Url}/{id}/certificates/{id}/file", ct);
        using var approve = await client.PostAsync($"{Url}/{id}/approve", null, ct);
        using var reject = await client.PostAsJsonAsync(
            $"{Url}/{id}/reject",
            new { reason = "x" },
            ct
        );

        foreach (var response in new[] { list, detail, file, approve, reject })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact]
    public async Task List_Anonymous_Returns401()
    {
        using var response = await Factory
            .CreateClient()
            .GetAsync(Url, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task List_FiltersByStatus_WithNameAndEmail()
    {
        var admin = await Factory.CreateAdminAndLoginAsync(Auth);
        var (_, first) = await TutorWithProfileAsync("gs1@example.com");
        Factory.Time.Advance(TimeSpan.FromSeconds(1));
        var (_, second) = await TutorWithProfileAsync("gs2@example.com");
        using (var approve = await Api.SendAsync(HttpMethod.Post, $"{Url}/{second}/approve", admin))
        {
            approve.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var pending = await Api.SendAsync(HttpMethod.Get, $"{Url}?status=Pending", admin);
        using var all = await Api.SendAsync(HttpMethod.Get, $"{Url}?page=1&pageSize=10", admin);
        using var invalid = await Api.SendAsync(HttpMethod.Get, $"{Url}?status=Unknown", admin);

        pending.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await TutorApi.ReadAsync(pending);
        page.GetProperty("totalCount").GetInt32().ShouldBe(1);
        var item = page.GetProperty("items")[0];
        item.GetProperty("id").GetGuid().ShouldBe(first);
        item.GetProperty("email").GetString().ShouldBe("gs1@example.com");
        item.GetProperty("fullName").GetString().ShouldBe("Nguyễn Văn A");
        item.GetProperty("status").GetString().ShouldBe("Pending");
        var allItems = (await TutorApi.ReadAsync(all)).GetProperty("items");
        allItems
            .EnumerateArray()
            .Select(i => i.GetProperty("id").GetGuid())
            .ShouldBe([first, second]);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Detail_IncludesCertificates_AndAdminCanDownloadFile()
    {
        var admin = await Factory.CreateAdminAndLoginAsync(Auth);
        var (tutor, profileId) = await TutorWithProfileAsync("gs@example.com");
        var (_, otherProfile) = await TutorWithProfileAsync("khac@example.com");
        var certId = await Api.UploadValidAsync(tutor);

        using var detail = await Api.SendAsync(HttpMethod.Get, $"{Url}/{profileId}", admin);
        using var file = await Api.SendAsync(
            HttpMethod.Get,
            $"{Url}/{profileId}/certificates/{certId}/file",
            admin
        );
        using var wrongProfile = await Api.SendAsync(
            HttpMethod.Get,
            $"{Url}/{otherProfile}/certificates/{certId}/file",
            admin
        );
        using var missing = await Api.SendAsync(
            HttpMethod.Get,
            $"{Url}/{Guid.CreateVersion7()}",
            admin
        );

        detail.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await TutorApi.ReadAsync(detail);
        json.GetProperty("email").GetString().ShouldBe("gs@example.com");
        var cert = json.GetProperty("certificates").EnumerateArray().ShouldHaveSingleItem();
        cert.GetProperty("id").GetGuid().ShouldBe(certId);
        cert.TryGetProperty("storageKey", out _).ShouldBeFalse();
        file.StatusCode.ShouldBe(HttpStatusCode.OK);
        file.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("attachment");
        wrongProfile.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await AuthApi.ReadProblemCodeAsync(missing)).ShouldBe("tutor.not_found");
    }

    [Fact]
    public async Task Approve_Pending_204_ThenAgain_409()
    {
        var admin = await Factory.CreateAdminAndLoginAsync(Auth);
        var (tutor, id) = await TutorWithProfileAsync("gs@example.com");

        using var first = await Api.SendAsync(HttpMethod.Post, $"{Url}/{id}/approve", admin);
        using var second = await Api.SendAsync(HttpMethod.Post, $"{Url}/{id}/approve", admin);
        using var reject = await RejectAsync(admin, id, "Muộn rồi");
        using var profile = await Api.GetProfileAsync(tutor);

        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await AuthApi.ReadProblemCodeAsync(second)).ShouldBe("tutor.invalid_status");
        reject.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await TutorApi.ReadAsync(profile)).GetProperty("status").GetString().ShouldBe("Approved");
    }

    [Fact]
    public async Task Reject_RequiresReason_ThenTutorEdits_BackToPending()
    {
        var admin = await Factory.CreateAdminAndLoginAsync(Auth);
        var (tutor, id) = await TutorWithProfileAsync("gs@example.com");

        using var noReason = await RejectAsync(admin, id, "  ");
        using var reject = await RejectAsync(admin, id, "Ảnh bằng cấp bị mờ");
        using var rejected = await Api.GetProfileAsync(tutor);
        using var edit = await Api.PutProfileAsync(tutor);
        using var approveAgain = await Api.SendAsync(HttpMethod.Post, $"{Url}/{id}/approve", admin);

        noReason.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        reject.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var rejectedJson = await TutorApi.ReadAsync(rejected);
        rejectedJson.GetProperty("status").GetString().ShouldBe("Rejected");
        rejectedJson.GetProperty("rejectionReason").GetString().ShouldBe("Ảnh bằng cấp bị mờ");
        edit.StatusCode.ShouldBe(HttpStatusCode.OK);
        var edited = await TutorApi.ReadAsync(edit);
        edited.GetProperty("status").GetString().ShouldBe("Pending");
        edited
            .GetProperty("rejectionReason")
            .ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
        approveAgain.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}
