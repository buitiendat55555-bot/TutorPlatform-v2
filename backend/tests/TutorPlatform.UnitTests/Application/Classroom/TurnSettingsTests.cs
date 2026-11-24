using System.Security.Cryptography;
using System.Text;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.UnitTests.Application.Classroom;

public class TurnSettingsTests
{
    private const string Secret = "shared-secret-0123456789";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);

    private static TurnSettings Create(int ttl = 3600) =>
        new(
            ["turn:turn.example.com:3478?transport=udp", "turns:turn.example.com:5349"],
            Secret,
            ttl
        );

    [Fact]
    public void StaticCredential_IsReturnedVerbatim_ForAnyUser()
    {
        var turn = new TurnSettings(
            ["turn:relay.example.com:80"],
            "user-a",
            "cred-b",
            isStatic: true
        );

        var ice = turn.CreateIceServer(Guid.NewGuid(), Now);

        ice.Username.ShouldBe("user-a");
        ice.Credential.ShouldBe("cred-b");
        ice.Urls.ShouldBe(["turn:relay.example.com:80"]);
        turn.ToString().ShouldNotContain("cred-b");
    }

    [Theory]
    [InlineData("", "c")]
    [InlineData("u", " ")]
    public void StaticCredential_BlankPart_Throws(string user, string credential) =>
        Should.Throw<ArgumentException>(() =>
            new TurnSettings(["turn:relay.example.com:80"], user, credential, isStatic: true)
        );

    [Fact]
    public void Credential_FollowsTurnRestApiFormula()
    {
        var userId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        var ice = Create().CreateIceServer(userId, Now);

        ice.Username.ShouldBe($"1700003600:{userId}");
#pragma warning disable CA5350 // Công thức TURN REST API bắt buộc HMAC-SHA1.
        var expected = Convert.ToBase64String(
            HMACSHA1.HashData(Encoding.UTF8.GetBytes(Secret), Encoding.UTF8.GetBytes(ice.Username!))
        );
#pragma warning restore CA5350
        ice.Credential.ShouldBe(expected);
        ice.Urls.Count.ShouldBe(2);
    }

    [Fact]
    public void Credential_ExpiresAfterTtl_AndDiffersPerUserAndTime()
    {
        var a = Guid.NewGuid();
        var settings = Create(ttl: 600);

        var first = settings.CreateIceServer(a, Now);
        var later = settings.CreateIceServer(a, Now.AddMinutes(1));
        var other = settings.CreateIceServer(Guid.NewGuid(), Now);

        first
            .Username!.Split(':')[0]
            .ShouldBe(
                (Now.ToUnixTimeSeconds() + 600).ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                )
            );
        later.Credential.ShouldNotBe(first.Credential);
        other.Credential.ShouldNotBe(first.Credential);
    }

    [Fact]
    public void ToString_DoesNotLeakSecret() => Create().ToString().ShouldNotContain(Secret);

    [Theory]
    [InlineData("stun:stun.example.com", Secret, 3600)]
    [InlineData("turn:turn.example.com", "short", 3600)]
    [InlineData("turn:turn.example.com", Secret, 3601)]
    [InlineData("turn:turn.example.com", Secret, 10)]
    [InlineData("turn:turn.example.com", "", 3600)]
    public void Invalid_Throws(string url, string secret, int ttl) =>
        Should.Throw<ArgumentException>(() => new TurnSettings([url], secret, ttl));

    [Fact]
    public void NoUrls_Throws() =>
        Should.Throw<ArgumentException>(() => new TurnSettings([], Secret));

    [Fact]
    public void ClassroomSettings_WithoutTurn_KeepsStunOnly()
    {
        var settings = new ClassroomSettings();

        settings.Turn.ShouldBeNull();
        settings.IceServers.ShouldHaveSingleItem().Username.ShouldBeNull();
    }
}
