using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>Đọc người dùng hiện tại từ claim của access token (JwtBearer không đổi tên claim: <c>MapInboundClaims=false</c>).</summary>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId =>
        IsAuthenticated
        && Guid.TryParse(Principal!.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : null;

    public string? Email =>
        IsAuthenticated ? Principal!.FindFirstValue(JwtRegisteredClaimNames.Email) : null;

    public IReadOnlyCollection<string> Roles =>
        IsAuthenticated
            ? Principal!.FindAll(JwtTokenService.RoleClaim).Select(c => c.Value).ToList()
            : [];

    public bool IsInRole(string role) => IsAuthenticated && Principal!.IsInRole(role);
}
