using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TutorPlatform.Application.Admin.Users.ListUsers;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Api;

/// <summary>Biên dữ liệu vào qua HTTP: phân trang tràn số, nhiều lỗi validate cùng lúc, body quá lớn.</summary>
public class InputBoundaryTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    private async Task<HttpResponseMessage> AdminGetAsync(string adminToken, string query)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/users" + query);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        return await Api.Client.SendAsync(request, Ct);
    }

    [Fact]
    public async Task AdminList_PageIntMax_Returns200EmptyPage_WithRealTotals()
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);
        await Factory.CreateUserAsync("hv1@example.com", "Student");

        using var response = await AdminGetAsync(token, $"?page={int.MaxValue}&pageSize=100");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = (await response.Content.ReadFromJsonAsync<PagedResult<UserSummaryDto>>(Ct))!;
        page.Items.ShouldBeEmpty();
        page.Page.ShouldBe(int.MaxValue);
        page.PageSize.ShouldBe(100);
        page.TotalCount.ShouldBe(2);
        page.TotalPages.ShouldBe(1);
    }

    [Theory]
    [InlineData("?page=0&pageSize=0", 1, 1)]
    [InlineData("?page=-5&pageSize=-1", 1, 1)]
    [InlineData("?page=1&pageSize=2147483647", 1, PageRequest.MaxPageSize)]
    public async Task AdminList_OutOfRangePaging_IsClamped(
        string query,
        int expectedPage,
        int expectedSize
    )
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        using var response = await AdminGetAsync(token, query);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = (await response.Content.ReadFromJsonAsync<PagedResult<UserSummaryDto>>(Ct))!;
        page.Page.ShouldBe(expectedPage);
        page.PageSize.ShouldBe(expectedSize);
        page.Items.Count.ShouldBeLessThanOrEqualTo(expectedSize);
    }

    [Theory]
    [InlineData("?page=2147483648")]
    [InlineData("?pageSize=99999999999999999999")]
    [InlineData("?page=abc")]
    [InlineData("?page=1.5")]
    public async Task AdminList_UnparsablePaging_Returns400ProblemDetails_Not500(string query)
    {
        var token = await Factory.CreateAdminAndLoginAsync(Api);

        using var response = await AdminGetAsync(token, query);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Register_AllFieldsInvalid_ReturnsEveryFieldErrorAtOnce()
    {
        using var response = await Api.RegisterAsync(
            email: "khong-phai-email",
            password: "123",
            fullName: "",
            role: "Admin"
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldNotBeNull();
        using var json = await AuthApi.ReadJsonAsync(response);
        var errors = json
            .RootElement.GetProperty("errors")
            .EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Count());
        errors.Keys.ShouldBe(["email", "password", "fullName", "role"], ignoreOrder: true);
        errors.Values.ShouldAllBe(count => count >= 1);
        Factory.Emails.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Reset_AllFieldsInvalid_ReturnsEveryFieldErrorAtOnce()
    {
        using var response = await Api.ResetPasswordAsync(Guid.Empty, "", "abc");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var json = await AuthApi.ReadJsonAsync(response);
        json.RootElement.GetProperty("errors")
            .EnumerateObject()
            .Select(p => p.Name)
            .ShouldBe(["userId", "token", "newPassword"], ignoreOrder: true);
    }

    [Fact]
    public async Task BodyTooLarge_413_HasSecurityHeaders_AndNoStore()
    {
        using var response = await Api.Client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                email = "a@example.com",
                password = "matkhau123",
                fullName = new string('x', 70 * 1024),
                role = "Student",
            },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("request_too_large");
        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        response.Headers.GetValues("X-Frame-Options").ShouldBe(["DENY"]);
        response.Headers.GetValues("Referrer-Policy").ShouldBe(["no-referrer"]);
        response.Headers.CacheControl?.NoStore.ShouldBe(true);
        Factory.Emails.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task BodyExactlyAtLimit_IsNotRejectedAs413()
    {
        // Content-Length == 64 KB: biên trên được nhận (chỉ > giới hạn mới bị 413).
        var padding = new string(
            'a',
            (int)TutorPlatform.Api.Infrastructure.RequestBodyLimit.AuthMaxBodyBytes
        );
        var prefix = "{\"email\":\"a@example.com\",\"password\":\"";
        var suffix = "\"}";
        var body = prefix + padding[..(padding.Length - prefix.Length - suffix.Length)] + suffix;
        body.Length.ShouldBe(
            (int)TutorPlatform.Api.Infrastructure.RequestBodyLimit.AuthMaxBodyBytes
        );

        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        using var response = await Api.Client.PostAsync("/api/auth/login", content, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
