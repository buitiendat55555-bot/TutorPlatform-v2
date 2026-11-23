using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Auth;

/// <summary>L1: access token bị thu hồi ngay (cùng instance) sau khi khoá / đặt lại mật khẩu (ADR 0017).</summary>
public class AccessTokenRevocationTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string NewPassword = "matkhaumoi456";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AuthApi Api => new(Factory, Factory.CreateClient());

    private CountingSecurityStampLookup Lookup =>
        Factory.Services.GetRequiredService<CountingSecurityStampLookup>();

    private async Task<HttpResponseMessage> AdminPostAsync(string url, string adminToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        return await Api.Client.SendAsync(request, Ct);
    }

    [Fact]
    public async Task NormalUser_TokenKeepsWorking_AndRequestsHitCacheNotDb()
    {
        var session = await Api.SignUpAndLoginAsync("binhthuong@example.com");
        var before = Lookup.Calls;

        for (var i = 0; i < 20; i++)
        {
            using var me = await Api.GetMeAsync(session.AccessToken);
            me.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        // Tối đa một truy vấn kiểm tra thu hồi cho 20 request (token cùng người dùng chung một khoá đệm).
        (Lookup.Calls - before).ShouldBeLessThanOrEqualTo(1);
    }

    [Fact]
    public async Task AdminLock_RejectsExistingAccessTokenImmediately()
    {
        var adminToken = await Factory.CreateAdminAndLoginAsync(Api);
        var session = await Api.SignUpAndLoginAsync("biKhoa@example.com");
        using (var ok = await Api.GetMeAsync(session.AccessToken)) // làm nóng đệm
        {
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        (
            await AdminPostAsync($"/api/admin/users/{session.User.Id}/lock", adminToken)
        ).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var me = await Api.GetMeAsync(session.AccessToken);
        me.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Mở khoá không hồi sinh token cũ (stamp đã đổi); đăng nhập lại cho token mới dùng được.
        (
            await AdminPostAsync($"/api/admin/users/{session.User.Id}/unlock", adminToken)
        ).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var stillOld = await Api.GetMeAsync(session.AccessToken);
        stillOld.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var login = await Api.LoginAsync("biKhoa@example.com");
        var fresh = (await login.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
        using var meFresh = await Api.GetMeAsync(fresh.AccessToken);
        meFresh.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AdminLock_DoesNotAffectOtherUsers()
    {
        var adminToken = await Factory.CreateAdminAndLoginAsync(Api);
        var victim = await Api.SignUpAndLoginAsync("nan@example.com");
        var other = await Api.SignUpAndLoginAsync("khac@example.com");

        (await AdminPostAsync($"/api/admin/users/{victim.User.Id}/lock", adminToken)).Dispose();

        using var me = await Api.GetMeAsync(other.AccessToken);
        me.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var admin = await Api.GetMeAsync(adminToken);
        admin.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PasswordReset_RejectsOldAccessTokenImmediately()
    {
        var session = await Api.SignUpAndLoginAsync("datlai@example.com");
        using (var ok = await Api.GetMeAsync(session.AccessToken))
        {
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        Factory.Emails.Clear();
        (await Api.ForgotPasswordAsync("datlai@example.com")).StatusCode.ShouldBe(
            HttpStatusCode.Accepted
        );
        var (userId, token) = FakeEmailSender.ParsePasswordResetLink(
            Factory.Emails.SentTo("datlai@example.com").ShouldHaveSingleItem()
        );
        (await Api.ResetPasswordAsync(userId, token, NewPassword)).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );

        using var me = await Api.GetMeAsync(session.AccessToken);
        me.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var login = await Api.LoginAsync("datlai@example.com", NewPassword);
        var fresh = (await login.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
        using var meFresh = await Api.GetMeAsync(fresh.AccessToken);
        meFresh.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task StampChangedBehindTheCache_IsRejectedOnceCacheEntryIsGone()
    {
        // Mô phỏng instance khác đổi stamp: instance này chỉ biết sau khi đệm hết hạn (ở đây: xoá thủ công).
        var session = await Api.SignUpAndLoginAsync("instancekhac@example.com");
        using (var ok = await Api.GetMeAsync(session.AccessToken))
        {
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        await using (var scope = Factory.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = (await users.FindByIdAsync(session.User.Id.ToString())).ShouldNotBeNull();
            (await users.UpdateSecurityStampAsync(user)).Succeeded.ShouldBeTrue();
        }

        using (var cached = await Api.GetMeAsync(session.AccessToken))
        {
            cached.StatusCode.ShouldBe(HttpStatusCode.OK); // còn trong cửa sổ đệm
        }

        Factory.Services.GetRequiredService<IAccessTokenInvalidator>().Invalidate(session.User.Id);
        using var rejected = await Api.GetMeAsync(session.AccessToken);
        rejected.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TokenWithoutStampClaim_StillAccepted()
    {
        // Token phát hành trước khi triển khai claim: CreateAuthenticatedClient tạo token không có SecurityStamp.
        using var client = Factory.CreateAuthenticatedClient();
        var before = Lookup.Calls;

        using var response = await client.GetAsync("/api/users/me", Ct);

        // Qua được xác thực (401 nếu có thì là của handler: người dùng giả không có trong CSDL, code nghiệp vụ).
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("auth.unauthenticated");
        }

        Lookup.Calls.ShouldBe(before); // không có claim thì không tra cứu
    }

    [Theory]
    [InlineData(RealtimeHubPaths.Chat)]
    [InlineData(RealtimeHubPaths.Notifications)]
    [InlineData(RealtimeHubPaths.Classroom)]
    public async Task Hub_RejectsRevokedToken_AcceptsActiveToken(string hubPath)
    {
        var adminToken = await Factory.CreateAdminAndLoginAsync(Api);
        var revoked = await Api.SignUpAndLoginAsync("hubbikhoa@example.com");
        var active = await Api.SignUpAndLoginAsync("hubbinhthuong@example.com");
        (
            await AdminPostAsync($"/api/admin/users/{revoked.User.Id}/lock", adminToken)
        ).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var bad = HubClient.Build(Factory, hubPath, revoked.AccessToken);
        var ex = await Should.ThrowAsync<HttpRequestException>(() => bad.StartAsync(Ct));
        ex.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        await using var good = HubClient.Build(Factory, hubPath, active.AccessToken);
        await good.StartAsync(Ct);
    }
}
