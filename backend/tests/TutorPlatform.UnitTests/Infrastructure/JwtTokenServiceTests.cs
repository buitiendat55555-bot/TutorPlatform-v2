using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.UnitTests.Application.Auth;

namespace TutorPlatform.UnitTests.Infrastructure;

public sealed class JwtTokenServiceTests : IDisposable
{
    private const string Key = "khoa-ky-jwt-unit-test-dai-hon-32-byte-0123456789";

    private static readonly JwtOptions Options = new()
    {
        Issuer = "tutorplatform",
        Audience = "tutorplatform",
        SigningKey = Key,
        AccessTokenMinutes = 15,
        RefreshTokenDays = 7,
    };

    private readonly FakeTimeProvider _time = new(AuthTestData.Now);

    // Không kết nối CSDL: chỉ cần đối tượng để dựng service (phần refresh token test ở integration).
    private readonly AppDbContext _db = new(
        new DbContextOptionsBuilder<AppDbContext>().UseNpgsql("Host=unused").Options
    );

    private JwtTokenService Service =>
        new(
            Microsoft.Extensions.Options.Options.Create(Options),
            _time,
            _db,
            new HttpContextAccessor(),
            NullLogger<JwtTokenService>.Instance
        );

    public void Dispose() => _db.Dispose();

    [Fact]
    public void AccessToken_HasExpectedClaims()
    {
        var user = AuthTestData.User("Tutor") with { Roles = ["Student", "Tutor"] };

        var token = new JsonWebToken(Service.CreateAccessToken(user).Token);

        token.Subject.ShouldBe(user.Id.ToString());
        token.GetClaim("email").Value.ShouldBe(user.Email);
        token.GetClaim("name").Value.ShouldBe(user.FullName);
        token
            .Claims.Where(c => c.Type == "role")
            .Select(c => c.Value)
            .ShouldBe(["Student", "Tutor"]);
        token.Id.ShouldNotBeNullOrWhiteSpace();
        token.Issuer.ShouldBe("tutorplatform");
        token.Audiences.ShouldBe(["tutorplatform"]);
        token.Alg.ShouldBe("HS256");
    }

    [Fact]
    public void AccessToken_ExpiresIn15Minutes_FromTimeProvider()
    {
        var access = Service.CreateAccessToken(AuthTestData.User());

        access.ExpiresAt.ShouldBe(AuthTestData.Now.AddMinutes(15));
        var token = new JsonWebToken(access.Token);
        token.ValidTo.ShouldBe(AuthTestData.Now.AddMinutes(15).UtcDateTime);
        token.IssuedAt.ShouldBe(AuthTestData.Now.UtcDateTime);
    }

    [Fact]
    public void AccessToken_UniqueJtiPerToken()
    {
        var user = AuthTestData.User();

        new JsonWebToken(Service.CreateAccessToken(user).Token).Id.ShouldNotBe(
            new JsonWebToken(Service.CreateAccessToken(user).Token).Id
        );
    }

    [Fact]
    public async Task AccessToken_ValidatesWithBearerParameters_AndExpiresWithFakeTime()
    {
        var access = Service.CreateAccessToken(AuthTestData.User());
        var bearer = new JwtBearerOptions();
        AuthServiceCollectionExtensions.ConfigureJwtBearer(bearer, Options, _time);
        var handler = new JsonWebTokenHandler { MapInboundClaims = false };

        var valid = await handler.ValidateTokenAsync(
            access.Token,
            bearer.TokenValidationParameters
        );
        valid.IsValid.ShouldBeTrue();
        new System.Security.Claims.ClaimsPrincipal(valid.ClaimsIdentity)
            .IsInRole("Student")
            .ShouldBeTrue();

        _time.Advance(TimeSpan.FromMinutes(16));
        var expired = await handler.ValidateTokenAsync(
            access.Token,
            bearer.TokenValidationParameters
        );
        expired.IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(-20, true)] // còn hạn
    [InlineData(0, true)] // đúng thời điểm hết hạn: còn trong 30 s lệch đồng hồ
    [InlineData(29, true)]
    [InlineData(31, false)]
    public void Lifetime_RespectsClockSkew(int secondsAfterExpiry, bool expected)
    {
        var expires = AuthTestData.Now.UtcDateTime;
        var now = AuthTestData.Now.AddSeconds(secondsAfterExpiry);

        AuthServiceCollectionExtensions
            .IsWithinLifetime(expires.AddMinutes(-15), expires, now, TimeSpan.FromSeconds(30))
            .ShouldBe(expected);
    }

    [Fact]
    public void Lifetime_WithoutExpiry_IsRejected() =>
        AuthServiceCollectionExtensions
            .IsWithinLifetime(null, null, AuthTestData.Now, TimeSpan.Zero)
            .ShouldBeFalse();

    [Fact]
    public void HashRefreshToken_IsStableSha256Hex()
    {
        var a = JwtTokenService.HashRefreshToken("abc");

        a.ShouldBe("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
        JwtTokenService.HashRefreshToken("abc").ShouldBe(a);
        JwtTokenService.HashRefreshToken("abd").ShouldNotBe(a);
    }
}

public class JwtOptionsValidatorTests
{
    [Theory]
    [InlineData("")]
    [InlineData("qua-ngan")]
    [InlineData("0123456789012345678901234567890")] // 31 byte
    public void ShortKey_IsRejected(string key) =>
        new JwtOptionsValidator()
            .Validate(null, new JwtOptions { SigningKey = key })
            .Failed.ShouldBeTrue();

    [Fact]
    public void Key32Bytes_IsAccepted() =>
        new JwtOptionsValidator()
            .Validate(null, new JwtOptions { SigningKey = new string('k', 32) })
            .Succeeded.ShouldBeTrue();

    [Fact]
    public void MissingKey_ThrowsWhenOptionsResolved()
    {
        using var provider = new ServiceCollection()
            .AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>()
            .AddOptions()
            .BuildServiceProvider();

        Should.Throw<OptionsValidationException>(() =>
            _ = provider.GetRequiredService<IOptions<JwtOptions>>().Value
        );
    }
}
