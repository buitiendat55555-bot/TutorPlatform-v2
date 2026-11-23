using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Infrastructure.Files;
using TutorPlatform.Infrastructure.Push;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Config;

/// <summary>
/// Dịch vụ ngoài bật bằng cấu hình (Cloudinary, FCM, Brevo SMTP, TURN): mặc định dùng bản cục bộ và API khởi động bình
/// thường; cấu hình sai khi đã bật ⇒ API từ chối khởi động; TURN chỉ phát credential ngắn hạn cho thành viên buổi học;
/// email thử chỉ Admin và chỉ gửi tới chính mình.
/// </summary>
public class ExternalServicesTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string TurnSecret = "turn-shared-secret-0123456789";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    // ---------- Mặc định = cục bộ ----------

    [Fact]
    public void Defaults_UseLocalStorage_AndNoOpPush()
    {
        Factory.Services.GetRequiredService<IFileStorage>().ShouldBeOfType<LocalFileStorage>();
        Factory
            .Services.GetRequiredService<TutorPlatform.Application.Notifications.IPushSender>()
            .ShouldBeOfType<TutorPlatform.Infrastructure.Realtime.NoOpPushSender>();
    }

    // ---------- Khởi động ----------

    [Fact]
    public void Cloudinary_Enabled_WithValidUrl_UsesCloudinaryStorage()
    {
        using var host = Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Storage:Provider", "Cloudinary");
            b.UseSetting("Storage:Cloudinary:Url", "cloudinary://123:abc@democloud");
        });

        host.Services.GetRequiredService<IFileStorage>().ShouldBeOfType<CloudinaryFileStorage>();
    }

    [Fact]
    public void Cloudinary_Enabled_WithoutUrl_FailsStartup_WithoutLeakingValue()
    {
        using var host = Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Storage:Provider", "Cloudinary");
            b.UseSetting("Storage:Cloudinary:Url", "cloudinary://only-key-no-secret@cloud");
        });

        var ex = Should.Throw<Exception>(() => host.CreateClient());

        ex.ToString().ShouldContain("CLOUDINARY_URL");
        ex.ToString().ShouldNotContain("only-key-no-secret");
    }

    [Fact]
    public void Fcm_Enabled_WithoutServiceAccount_FailsStartup() =>
        Should.Throw<Exception>(() =>
            Factory.WithWebHostBuilder(b => b.UseSetting("Push:Provider", "Fcm")).CreateClient()
        );

    [Fact]
    public void Fcm_Enabled_WithValidServiceAccount_UsesFcmSender()
    {
        using var rsa = RSA.Create(2048);
        var json = JsonSerializer.Serialize(
            new
            {
                client_email = "fcm@demo.iam.gserviceaccount.com",
                private_key = rsa.ExportPkcs8PrivateKeyPem(),
                project_id = "demo",
            }
        );
        using var host = Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Push:Provider", "Fcm");
            b.UseSetting("Fcm:ServiceAccountJson", json);
        });

        host.Services.GetRequiredService<TutorPlatform.Application.Notifications.IPushSender>()
            .ShouldBeOfType<FcmPushSender>();
    }

    [Fact]
    public void Smtp_RemoteHostWithoutCredentials_FailsStartup() =>
        Should.Throw<Exception>(() =>
            Factory
                .WithWebHostBuilder(b => b.UseSetting("Smtp:Host", "smtp-relay.brevo.com"))
                .CreateClient()
        );

    [Fact]
    public void Smtp_BrevoFullyConfigured_Starts()
    {
        using var host = Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Smtp:Host", "smtp-relay.brevo.com");
            b.UseSetting("Smtp:Port", "587");
            b.UseSetting("Smtp:User", "me@example.com");
            b.UseSetting("Smtp:Password", "xsmtpsib-fake");
            b.UseSetting("Smtp:From", "no-reply@tutorplatform.example.com");
        });

        using var client = host.CreateClient();
    }

    [Theory]
    [InlineData("stun-only", "turn-shared-secret-0123456789")]
    [InlineData("turn:turn.example.com", "short")]
    public void Turn_Misconfigured_FailsStartup(string url, string secret) =>
        Should.Throw<Exception>(() =>
            Factory
                .WithWebHostBuilder(b =>
                {
                    b.UseSetting("Classroom:Turn:Urls:0", url);
                    b.UseSetting("Classroom:Turn:SharedSecret", secret);
                })
                .CreateClient()
        );

    [Fact]
    public void Turn_SecretWithoutUrls_FailsStartup() =>
        Should.Throw<Exception>(() =>
            Factory
                .WithWebHostBuilder(b => b.UseSetting("Classroom:Turn:SharedSecret", TurnSecret))
                .CreateClient()
        );

    // ---------- TURN trong thông tin phòng học ----------

    [Fact]
    public async Task Turn_Enabled_IssuesShortLivedCredentialsToSessionMembersOnly()
    {
        var student = await _s.StudentAsync();
        var stranger = await _s.StudentAsync("Người lạ");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        using var host = Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Classroom:Turn:Urls:0", "turn:turn.example.com:3478?transport=udp");
            b.UseSetting("Classroom:Turn:Urls:1", "turns:turn.example.com:5349");
            b.UseSetting("Classroom:Turn:SharedSecret", TurnSecret);
            b.UseSetting("Classroom:Turn:TtlSeconds", "1800");
        });
        var url = $"/api/classroom/sessions/{session.Id}";

        var studentInfo = await GetAsync(host, url, _s.StudentToken(student));
        var tutorInfo = await GetAsync(host, url, _s.TutorToken());
        using var strangerResponse = await SendAsync(host, url, _s.StudentToken(stranger));

        strangerResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        foreach (
            var (info, userId) in new[] { (studentInfo, student), (tutorInfo, _s.Tutor.UserId) }
        )
        {
            var servers = info.GetProperty("iceServers").EnumerateArray().ToList();
            servers.Count.ShouldBe(2); // STUN mặc định + TURN
            servers[0].TryGetProperty("credential", out var none).ShouldBeTrue();
            none.ValueKind.ShouldBe(JsonValueKind.Null);
            var turn = servers[1];
            turn.GetProperty("urls").GetArrayLength().ShouldBe(2);
            var username = turn.GetProperty("username").GetString()!;
            var expiry = long.Parse(
                username.Split(':')[0],
                System.Globalization.CultureInfo.InvariantCulture
            );
            username.Split(':')[1].ShouldBe(userId.ToString());
            expiry.ShouldBe(Factory.Time.GetUtcNow().ToUnixTimeSeconds() + 1800);
#pragma warning disable CA5350
            var expected = Convert.ToBase64String(
                HMACSHA1.HashData(
                    Encoding.UTF8.GetBytes(TurnSecret),
                    Encoding.UTF8.GetBytes(username)
                )
            );
#pragma warning restore CA5350
            turn.GetProperty("credential").GetString().ShouldBe(expected);
            info.ToString().ShouldNotContain(TurnSecret);
        }

        // Credential riêng từng người.
        studentInfo
            .GetProperty("iceServers")[1]
            .GetProperty("credential")
            .GetString()
            .ShouldNotBe(
                tutorInfo.GetProperty("iceServers")[1].GetProperty("credential").GetString()
            );
    }

    [Fact]
    public async Task Turn_Disabled_KeepsStunOnly()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();

        var info = await GetAsync(
            Factory,
            $"/api/classroom/sessions/{session.Id}",
            _s.StudentToken(student)
        );

        info.GetProperty("iceServers").GetArrayLength().ShouldBe(1);
    }

    // ---------- Email thử ----------

    [Fact]
    public async Task TestEmail_Admin_SendsOnlyToOwnAddress()
    {
        var api = new AuthApi(Factory, Factory.CreateClient());
        var admin = await Factory.CreateAdminAndLoginAsync(api, "admin-test-mail@example.com");

        using var response = await SendAsync(
            Factory,
            "/api/admin/email/test",
            admin,
            HttpMethod.Post
        );

        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync(Ct)
        );
        Factory.Emails.SentTo("admin-test-mail@example.com").ShouldHaveSingleItem();
        Factory.Emails.Messages.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task TestEmail_NonAdminAndAnonymous_Rejected()
    {
        var student = await _s.StudentAsync();

        using var forbidden = await SendAsync(
            Factory,
            "/api/admin/email/test",
            _s.StudentToken(student),
            HttpMethod.Post
        );
        using var anonymous = await SendAsync(
            Factory,
            "/api/admin/email/test",
            null,
            HttpMethod.Post
        );

        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        Factory.Emails.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task TestEmail_IsRateLimited()
    {
        var api = new AuthApi(Factory, Factory.CreateClient());
        var admin = await Factory.CreateAdminAndLoginAsync(api, "admin-rl-mail@example.com");
        using var host = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:EmailTest:PermitLimit", "1")
        );

        using var first = await SendAsync(host, "/api/admin/email/test", admin, HttpMethod.Post);
        using var second = await SendAsync(host, "/api/admin/email/test", admin, HttpMethod.Post);

        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> host,
        string url,
        string? bearer,
        HttpMethod? method = null
    )
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(method ?? HttpMethod.Get, url);
        if (bearer is not null)
        {
            request.Headers.Authorization = new("Bearer", bearer);
        }

        return await client.SendAsync(request, Ct);
    }

    private static async Task<JsonElement> GetAsync(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> host,
        string url,
        string bearer
    )
    {
        using var response = await SendAsync(host, url, bearer);
        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync(Ct)
        );
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct)).RootElement.Clone();
    }
}
