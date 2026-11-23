using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Push;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Notifications;

/// <summary>
/// Token push thiết bị (<c>PUT/DELETE /api/devices/push-token</c>): đăng ký idempotent, chuyển chủ khi đổi tài khoản,
/// không gỡ được token của người khác, kiểm hợp lệ; cùng <c>FcmPushSender</c> với HTTP giả: gửi tới mọi thiết bị của
/// người nhận và xoá token khi FCM trả NOT_FOUND/UNREGISTERED.
/// </summary>
public class DeviceTokenTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Url = "/api/devices/push-token";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(Guid Id, string Token)> UserAsync(string role = "Student")
    {
        var id = await Factory.CreateUserAsync($"u-{Guid.NewGuid():N}@example.com", role);
        return (id, Factory.TokenFor(id, role));
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string? bearer,
        object? body = null,
        string url = Url
    )
    {
        using var client = Factory.CreateClient();
        using var request = new HttpRequestMessage(method, url);
        if (bearer is not null)
        {
            request.Headers.Authorization = new("Bearer", bearer);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request, Ct);
    }

    private async Task<List<DeviceToken>> TokensAsync()
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .DeviceTokens.AsNoTracking()
            .ToListAsync(Ct);
    }

    [Fact]
    public async Task Register_Anonymous_Returns401()
    {
        using var response = await SendAsync(
            HttpMethod.Put,
            null,
            new { token = "t", platform = "android" }
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_IsIdempotent_AndRefreshesLastSeen()
    {
        var (user, jwt) = await UserAsync();

        using (
            var first = await SendAsync(
                HttpMethod.Put,
                jwt,
                new { token = "tok-1", platform = "android" }
            )
        )
        {
            first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        Factory.Time.Advance(TimeSpan.FromMinutes(5));
        using (
            var again = await SendAsync(
                HttpMethod.Put,
                jwt,
                new { token = "tok-1", platform = "ios" }
            )
        )
        {
            again.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        var row = (await TokensAsync()).ShouldHaveSingleItem();
        row.UserId.ShouldBe(user);
        row.Platform.ShouldBe(DevicePlatform.Ios);
        row.LastSeenAt.ShouldBeGreaterThan(row.CreatedAt);
    }

    [Fact]
    public async Task Register_SameTokenFromAnotherAccount_MovesOwnership()
    {
        var (_, jwtA) = await UserAsync();
        var (userB, jwtB) = await UserAsync("Tutor");

        (
            await SendAsync(
                HttpMethod.Put,
                jwtA,
                new { token = "shared-device", platform = "android" }
            )
        ).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (
            await SendAsync(
                HttpMethod.Put,
                jwtB,
                new { token = "shared-device", platform = "android" }
            )
        ).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await TokensAsync()).ShouldHaveSingleItem().UserId.ShouldBe(userB);
    }

    [Theory]
    [InlineData("", "android")]
    [InlineData("   ", "android")]
    [InlineData("has space", "android")]
    [InlineData("ok-token", "windows")]
    [InlineData("ok-token", "")]
    public async Task Register_InvalidInput_Returns400(string token, string platform)
    {
        var (_, jwt) = await UserAsync();

        using var response = await SendAsync(HttpMethod.Put, jwt, new { token, platform });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await TokensAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task Register_TokenLongerThan4096_Returns400_AndExactly4096Works()
    {
        var (_, jwt) = await UserAsync();

        using var tooLong = await SendAsync(
            HttpMethod.Put,
            jwt,
            new { token = new string('a', 4097), platform = "android" }
        );
        using var exact = await SendAsync(
            HttpMethod.Put,
            jwt,
            new { token = new string('b', 4096), platform = "android" }
        );

        tooLong.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        exact.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Register_KeepsAtMostTwentyDevicesPerUser()
    {
        var (user, jwt) = await UserAsync();

        for (var i = 0; i < DeviceToken.MaxPerUser + 3; i++)
        {
            Factory.Time.Advance(TimeSpan.FromSeconds(1));
            (
                await SendAsync(
                    HttpMethod.Put,
                    jwt,
                    new { token = $"tok-{i}", platform = "android" }
                )
            ).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        var tokens = await TokensAsync();
        tokens.Count.ShouldBe(DeviceToken.MaxPerUser);
        tokens.ShouldAllBe(t => t.UserId == user);
        tokens.ShouldNotContain(t => t.Token == "tok-0");
        tokens.ShouldContain(t => t.Token == $"tok-{DeviceToken.MaxPerUser + 2}");
    }

    [Fact]
    public async Task Unregister_RemovesOwnToken_Idempotent_AndCannotRemoveOthers()
    {
        var (_, jwtA) = await UserAsync();
        var (_, jwtB) = await UserAsync();
        await SendAsync(HttpMethod.Put, jwtA, new { token = "tok-a", platform = "android" });

        // Người khác gỡ ⇒ 204 nhưng token của A còn nguyên (không lộ, không xoá được).
        (await SendAsync(HttpMethod.Delete, jwtB, new { token = "tok-a" })).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );
        (await TokensAsync()).ShouldHaveSingleItem();

        (await SendAsync(HttpMethod.Delete, jwtA, new { token = "tok-a" })).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );
        (await TokensAsync()).ShouldBeEmpty();

        (await SendAsync(HttpMethod.Delete, jwtA, new { token = "tok-a" })).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );
    }

    [Fact]
    public async Task Unregister_AcceptsQueryString_AndRejectsMissingToken()
    {
        var (_, jwt) = await UserAsync();
        await SendAsync(HttpMethod.Put, jwt, new { token = "tok-q", platform = "android" });

        (await SendAsync(HttpMethod.Delete, jwt, url: Url + "?token=tok-q")).StatusCode.ShouldBe(
            HttpStatusCode.NoContent
        );
        (await TokensAsync()).ShouldBeEmpty();

        (await SendAsync(HttpMethod.Delete, jwt)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Fcm_SendsToEveryDevice_AndDeletesUnregisteredToken()
    {
        var (user, jwt) = await UserAsync();
        await SendAsync(HttpMethod.Put, jwt, new { token = "good-token", platform = "android" });
        await SendAsync(HttpMethod.Put, jwt, new { token = "dead-token", platform = "android" });

        using var rsa = RSA.Create(2048);
        var account = JsonSerializer.Serialize(
            new
            {
                client_email = "fcm@demo.iam.gserviceaccount.com",
                private_key = rsa.ExportPkcs8PrivateKeyPem(),
                token_uri = "https://oauth2.googleapis.com/token",
                project_id = "demo",
            }
        );
        var sent = new List<string>();
        var handler = new FakeFcmHandler(sent);
        using var sender = new FcmPushSender(
            new FakeHttpClientFactory(handler),
            Factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new FcmOptions { ServiceAccountJson = account }),
            Factory.Time,
            NullLogger<FcmPushSender>.Instance
        );

        await sender.SendAsync(
            user,
            new PushMessage(
                Guid.NewGuid(),
                NotificationType.BookingPaid,
                "Tiêu đề",
                "Nội dung",
                new NotificationDataDto()
            ),
            Ct
        );

        handler.TokenRequests.ShouldBe(1);
        sent.Count.ShouldBe(2);
        sent.ShouldContain(b => b.Contains("good-token", StringComparison.Ordinal));
        (await TokensAsync()).ShouldHaveSingleItem().Token.ShouldBe("good-token");

        // Lần gửi sau dùng lại access token đã cache.
        await sender.SendAsync(
            user,
            new PushMessage(
                Guid.NewGuid(),
                NotificationType.BookingPaid,
                "T",
                "N",
                new NotificationDataDto()
            ),
            Ct
        );
        handler.TokenRequests.ShouldBe(1);
    }

    [Fact]
    public async Task Fcm_UserWithoutDevices_MakesNoHttpCall()
    {
        var (user, _) = await UserAsync();
        using var rsa = RSA.Create(2048);
        var handler = new FakeFcmHandler([]);
        using var sender = new FcmPushSender(
            new FakeHttpClientFactory(handler),
            Factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(
                new FcmOptions
                {
                    ProjectId = "demo",
                    ServiceAccountJson = JsonSerializer.Serialize(
                        new { client_email = "a@b.c", private_key = rsa.ExportPkcs8PrivateKeyPem() }
                    ),
                }
            ),
            Factory.Time,
            NullLogger<FcmPushSender>.Instance
        );

        await sender.SendAsync(
            user,
            new PushMessage(
                Guid.NewGuid(),
                NotificationType.BookingPaid,
                "T",
                "N",
                new NotificationDataDto()
            ),
            Ct
        );

        handler.TokenRequests.ShouldBe(0);
    }

    private sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    /// <summary>OAuth2 trả access token; FCM trả 404 cho "dead-token", 200 cho token khác.</summary>
    private sealed class FakeFcmHandler(List<string> sent) : HttpMessageHandler
    {
        public int TokenRequests { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            var body = await request.Content!.ReadAsStringAsync(cancellationToken);
            if (request.RequestUri!.Host == "oauth2.googleapis.com")
            {
                TokenRequests++;
                return Json(HttpStatusCode.OK, """{"access_token":"at-1","expires_in":3600}""");
            }

            sent.Add(body);
            return body.Contains("dead-token", StringComparison.Ordinal)
                ? Json(HttpStatusCode.NotFound, """{"error":{"status":"NOT_FOUND"}}""")
                : Json(HttpStatusCode.OK, """{"name":"projects/demo/messages/1"}""");
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
            new(status)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
    }
}
