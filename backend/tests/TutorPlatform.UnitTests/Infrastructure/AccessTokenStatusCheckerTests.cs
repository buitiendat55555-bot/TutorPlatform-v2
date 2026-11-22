using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.UnitTests.Application.Auth;

namespace TutorPlatform.UnitTests.Infrastructure;

public sealed class AccessTokenStatusCheckerTests : IDisposable
{
    private const string Key = "khoa-ky-jwt-unit-test-dai-hon-32-byte-0123456789";

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly CountingLookup _lookup = new();
    private readonly Guid _userId = Guid.CreateVersion7();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _cache.Dispose();

    private AccessTokenStatusChecker Checker(int cacheSeconds = 30) =>
        new(
            _lookup,
            _cache,
            Options.Create(
                new JwtOptions { SigningKey = Key, RevocationCacheSeconds = cacheSeconds }
            ),
            NullLogger<AccessTokenStatusChecker>.Instance
        );

    private static string Hash(string stamp) => SecurityStampClaim.Compute(stamp, Key);

    [Fact]
    public void Claim_IsDeterministic_NotTheStamp_AndDependsOnKey()
    {
        var hash = Hash("stamp-that");

        hash.ShouldBe(Hash("stamp-that"));
        hash.ShouldNotContain("stamp-that");
        hash.Length.ShouldBe(22); // 16 byte Base64Url
        hash.ShouldNotBe(Hash("stamp-khac"));
        hash.ShouldNotBe(SecurityStampClaim.Compute("stamp-that", Key + "x"));
    }

    [Fact]
    public async Task MatchingStamp_IsActive_AndManyRequestsCostOneLookup()
    {
        _lookup.Snapshot = new SecurityStampSnapshot("s1", false);
        var checker = Checker();

        for (var i = 0; i < 100; i++)
        {
            (await checker.IsActiveAsync(_userId, Hash("s1"), Ct)).ShouldBeTrue();
        }

        _lookup.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task ChangedStamp_IsRejected()
    {
        _lookup.Snapshot = new SecurityStampSnapshot("s2", false);

        (await Checker().IsActiveAsync(_userId, Hash("s1"), Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task LockedByAdmin_IsRejected_EvenWithMatchingStamp()
    {
        _lookup.Snapshot = new SecurityStampSnapshot("s1", true);

        (await Checker().IsActiveAsync(_userId, Hash("s1"), Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task DeletedUser_IsRejected()
    {
        _lookup.Snapshot = null;

        (await Checker().IsActiveAsync(_userId, Hash("s1"), Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Invalidate_ForcesFreshLookup_SoRevocationIsImmediate()
    {
        _lookup.Snapshot = new SecurityStampSnapshot("s1", false);
        var checker = Checker();
        (await checker.IsActiveAsync(_userId, Hash("s1"), Ct)).ShouldBeTrue();

        _lookup.Snapshot = new SecurityStampSnapshot("s2", true); // admin vừa khoá
        (await checker.IsActiveAsync(_userId, Hash("s1"), Ct)).ShouldBeTrue(); // còn đệm
        checker.Invalidate(_userId);

        (await checker.IsActiveAsync(_userId, Hash("s1"), Ct)).ShouldBeFalse();
        _lookup.Calls.ShouldBe(2);
    }

    [Fact]
    public async Task Invalidate_OnlyAffectsThatUser()
    {
        _lookup.Snapshot = new SecurityStampSnapshot("s1", false);
        var checker = Checker();
        var other = Guid.CreateVersion7();
        await checker.IsActiveAsync(_userId, Hash("s1"), Ct);
        await checker.IsActiveAsync(other, Hash("s1"), Ct);

        checker.Invalidate(_userId);
        await checker.IsActiveAsync(other, Hash("s1"), Ct);

        _lookup.Calls.ShouldBe(2);
    }

    [Fact]
    public async Task ZeroCacheSeconds_LooksUpEveryTime()
    {
        _lookup.Snapshot = new SecurityStampSnapshot("s1", false);
        var checker = Checker(cacheSeconds: 0);

        await checker.IsActiveAsync(_userId, Hash("s1"), Ct);
        await checker.IsActiveAsync(_userId, Hash("s1"), Ct);

        _lookup.Calls.ShouldBe(2);
    }

    [Fact]
    public async Task LookupFailure_FailsOpen_AndIsNotCached()
    {
        _lookup.Throw = true;
        var checker = Checker();

        (await checker.IsActiveAsync(_userId, Hash("s1"), Ct)).ShouldBeTrue();

        _lookup.Throw = false;
        _lookup.Snapshot = new SecurityStampSnapshot("s2", false);
        (await checker.IsActiveAsync(_userId, Hash("s1"), Ct)).ShouldBeFalse();
    }

    [Fact]
    public void AccessToken_CarriesStampHashClaim_OnlyWhenUserHasStamp()
    {
        var with = JwtFor(AuthTestData.User() with { SecurityStamp = "bi-mat" });
        var without = JwtFor(AuthTestData.User());

        with.GetClaim(SecurityStampClaim.Name).Value.ShouldBe(Hash("bi-mat"));
        with.EncodedPayload.ShouldNotBeNullOrEmpty();
        with.ToString().ShouldNotContain("bi-mat");
        without.TryGetClaim(SecurityStampClaim.Name, out _).ShouldBeFalse();
    }

    private static JsonWebToken JwtFor(TutorPlatform.Application.Auth.Abstractions.UserAccount user)
    {
        var options = new JwtOptions
        {
            Issuer = "tutorplatform",
            Audience = "tutorplatform",
            SigningKey = Key,
        };
        using var db = new TutorPlatform.Infrastructure.Persistence.AppDbContext(
            new DbContextOptionsBuilder<TutorPlatform.Infrastructure.Persistence.AppDbContext>()
                .UseNpgsql("Host=unused")
                .Options
        );
        var service = new JwtTokenService(
            Options.Create(options),
            TimeProvider.System,
            db,
            new Microsoft.AspNetCore.Http.HttpContextAccessor(),
            NullLogger<JwtTokenService>.Instance
        );
        return new JsonWebToken(service.CreateAccessToken(user).Token);
    }

    private sealed class CountingLookup : ISecurityStampLookup
    {
        public SecurityStampSnapshot? Snapshot { get; set; }
        public bool Throw { get; set; }
        public int Calls { get; private set; }

        public Task<SecurityStampSnapshot?> FindAsync(Guid userId, CancellationToken ct)
        {
            Calls++;
            return Throw
                ? throw new InvalidOperationException("db down")
                : Task.FromResult(Snapshot);
        }
    }
}
