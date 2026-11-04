using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.UnitTests.Infrastructure;

public class CurrentUserTests
{
    private static CurrentUser Create(ClaimsPrincipal? principal)
    {
        var accessor = new HttpContextAccessor();
        if (principal is not null)
        {
            accessor.HttpContext = new DefaultHttpContext { User = principal };
        }

        return new CurrentUser(accessor);
    }

    private static ClaimsPrincipal Authenticated(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "Bearer", "sub", JwtTokenService.RoleClaim));

    [Fact]
    public void NoHttpContext_IsAnonymous()
    {
        var user = Create(null);

        user.IsAuthenticated.ShouldBeFalse();
        user.UserId.ShouldBeNull();
        user.Email.ShouldBeNull();
        user.Roles.ShouldBeEmpty();
        user.IsInRole("Admin").ShouldBeFalse();
    }

    [Fact]
    public void UnauthenticatedIdentity_IgnoresClaims()
    {
        // Claim nằm trong identity chưa xác thực (không có authenticationType) không được tin.
        var id = Guid.CreateVersion7();
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity([
                new Claim("sub", id.ToString()),
                new Claim(JwtTokenService.RoleClaim, "Admin"),
            ])
        );

        var user = Create(principal);

        user.IsAuthenticated.ShouldBeFalse();
        user.UserId.ShouldBeNull();
        user.Roles.ShouldBeEmpty();
        user.IsInRole("Admin").ShouldBeFalse();
    }

    [Fact]
    public void Authenticated_ReadsSubEmailAndRoles()
    {
        var id = Guid.CreateVersion7();
        var user = Create(
            Authenticated(
                new Claim("sub", id.ToString()),
                new Claim("email", "hv@example.com"),
                new Claim(JwtTokenService.RoleClaim, "Student"),
                new Claim(JwtTokenService.RoleClaim, "Tutor")
            )
        );

        user.IsAuthenticated.ShouldBeTrue();
        user.UserId.ShouldBe(id);
        user.Email.ShouldBe("hv@example.com");
        user.Roles.ShouldBe(["Student", "Tutor"], ignoreOrder: true);
        user.IsInRole("Tutor").ShouldBeTrue();
        user.IsInRole("Admin").ShouldBeFalse();
    }

    [Theory]
    [InlineData("khong-phai-guid")]
    [InlineData("")]
    public void SubNotAGuid_UserIdIsNull(string sub)
    {
        var user = Create(Authenticated(new Claim("sub", sub)));

        user.IsAuthenticated.ShouldBeTrue();
        user.UserId.ShouldBeNull();
    }

    [Fact]
    public void MissingSub_UserIdIsNull_EvenWithWsFederationNameIdentifier()
    {
        // MapInboundClaims=false: chỉ đọc claim "sub", không đọc claim nameidentifier kiểu WS-Federation.
        var user = Create(
            Authenticated(new Claim(ClaimTypes.NameIdentifier, Guid.CreateVersion7().ToString()))
        );

        user.UserId.ShouldBeNull();
    }
}
