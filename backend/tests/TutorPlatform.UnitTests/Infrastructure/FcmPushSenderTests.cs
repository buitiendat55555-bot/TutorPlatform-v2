using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Push;

namespace TutorPlatform.UnitTests.Infrastructure;

public class FcmPushSenderTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly RSA _key = RSA.Create(2048);
    private readonly FakeTimeProvider _time = new(
        DateTimeOffset.FromUnixTimeSeconds(1_700_000_000)
    );

    private string AccountJson(string? projectId = "demo-project") =>
        JsonSerializer.Serialize(
            new Dictionary<string, string?>
            {
                ["type"] = "service_account",
                ["project_id"] = projectId,
                ["client_email"] = "fcm@demo-project.iam.gserviceaccount.com",
                ["private_key"] = _key.ExportPkcs8PrivateKeyPem(),
                ["token_uri"] = "https://oauth2.googleapis.com/token",
            }
        );

    private FcmPushSender Create(StubHttpHandler handler, string? projectId = null) =>
        new(
            new StubHttpClientFactory(handler),
            StubScopes.None,
            Options.Create(
                new FcmOptions { ServiceAccountJson = AccountJson(), ProjectId = projectId }
            ),
            _time,
            NullLogger<FcmPushSender>.Instance
        );

    private static PushMessage Message() =>
        new(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            NotificationType.BookingPaid,
            "Tiêu đề",
            "Nội dung",
            new NotificationDataDto(
                BookingId: Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Count: 3
            )
        );

    public void Dispose()
    {
        _key.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void ServiceAccount_Valid_Loads_AndHidesKeyInToString()
    {
        var account = FcmServiceAccount.Load(new FcmOptions { ServiceAccountJson = AccountJson() });

        account.ShouldNotBeNull();
        account.ProjectId.ShouldBe("demo-project");
        account.ToString().ShouldNotContain("PRIVATE KEY");
        new FcmOptions { ServiceAccountJson = "x" }
            .ToString()
            .ShouldNotContain("x");
    }

    [Fact]
    public void ServiceAccount_FromFile_Loads()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fcm-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, AccountJson());
        try
        {
            FcmServiceAccount.Load(new FcmOptions { ServiceAccountPath = path }).ShouldNotBeNull();
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"client_email":"a@b.c"}""")]
    [InlineData("""{"client_email":"a@b.c","private_key":"not a pem"}""")]
    public void ServiceAccount_Invalid_ReturnsNull(string json) =>
        FcmServiceAccount.Load(new FcmOptions { ServiceAccountJson = json }).ShouldBeNull();

    [Fact]
    public void ServiceAccount_MissingFile_ReturnsNull() =>
        FcmServiceAccount
            .Load(new FcmOptions { ServiceAccountPath = "/no/such/file.json" })
            .ShouldBeNull();

    [Fact]
    public void Assertion_IsRs256Jwt_WithExpectedClaims_AndValidSignature()
    {
        using var sender = Create(new StubHttpHandler((_, _) => new HttpResponseMessage()));

        var jwt = sender.BuildAssertion(_time.GetUtcNow());

        var parts = jwt.Split('.');
        parts.Length.ShouldBe(3);
        JsonDocument
            .Parse(Decode(parts[0]))
            .RootElement.GetProperty("alg")
            .GetString()
            .ShouldBe("RS256");
        var claims = JsonDocument.Parse(Decode(parts[1])).RootElement;
        claims.GetProperty("iss").GetString().ShouldBe("fcm@demo-project.iam.gserviceaccount.com");
        claims
            .GetProperty("scope")
            .GetString()
            .ShouldBe("https://www.googleapis.com/auth/firebase.messaging");
        claims.GetProperty("aud").GetString().ShouldBe("https://oauth2.googleapis.com/token");
        claims.GetProperty("iat").GetInt64().ShouldBe(1_700_000_000);
        (claims.GetProperty("exp").GetInt64() - 1_700_000_000).ShouldBeLessThanOrEqualTo(3600);
        _key.VerifyData(
                Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"),
                Decode(parts[2]),
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1
            )
            .ShouldBeTrue();
    }

    [Fact]
    public void Payload_HasNotificationAndStringOnlyData()
    {
        var json = JsonSerializer.SerializeToElement(
            FcmPushSender.BuildPayload("device-token", Message())
        );

        var message = json.GetProperty("message");
        message.GetProperty("token").GetString().ShouldBe("device-token");
        message.GetProperty("notification").GetProperty("title").GetString().ShouldBe("Tiêu đề");
        var data = message.GetProperty("data");
        data.GetProperty("type").GetString().ShouldBe("BookingPaid");
        data.GetProperty("bookingId").GetString().ShouldBe("22222222-2222-2222-2222-222222222222");
        data.GetProperty("count").GetString().ShouldBe("3");
        data.EnumerateObject().ShouldAllBe(p => p.Value.ValueKind == JsonValueKind.String);
        data.TryGetProperty("sessionId", out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "{}", true)]
    [InlineData(
        HttpStatusCode.BadRequest,
        """{"error":{"details":[{"errorCode":"UNREGISTERED"}]}}""",
        true
    )]
    [InlineData(HttpStatusCode.BadRequest, """{"error":{"status":"INVALID_ARGUMENT"}}""", false)]
    [InlineData(HttpStatusCode.InternalServerError, "{}", false)]
    [InlineData(HttpStatusCode.TooManyRequests, "{}", false)]
    public void IsUnregistered_Detects(HttpStatusCode status, string body, bool expected) =>
        FcmPushSender.IsUnregistered(status, body).ShouldBe(expected);

    [Fact]
    public async Task SendOne_PostsToProjectEndpoint_WithBearerToken()
    {
        var handler = new StubHttpHandler(
            (_, _) =>
                StubHttpHandler.Json(HttpStatusCode.OK, """{"name":"projects/x/messages/1"}""")
        );
        using var sender = Create(handler);

        await sender.SendOneAsync("access-token", "device-token", Message(), Ct);

        var (request, body) = handler.Calls.ShouldHaveSingleItem();
        request
            .RequestUri!.ToString()
            .ShouldBe("https://fcm.googleapis.com/v1/projects/demo-project/messages:send");
        request.Headers.Authorization!.Scheme.ShouldBe("Bearer");
        request.Headers.Authorization.Parameter.ShouldBe("access-token");
        body.ShouldContain("device-token");
    }

    [Fact]
    public async Task SendOne_ExplicitProjectIdWins()
    {
        var handler = new StubHttpHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK));
        using var sender = Create(handler, projectId: "other-project");

        await sender.SendOneAsync("a", "d", Message(), Ct);

        handler.Calls[0].Request.RequestUri!.AbsolutePath.ShouldContain("other-project");
    }

    private static byte[] Decode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '=');
        return Convert.FromBase64String(padded);
    }
}
