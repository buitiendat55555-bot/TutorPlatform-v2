using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Đọc người dùng hiện tại từ claim của access token (JwtBearer không đổi tên claim: <c>MapInboundClaims=false</c>).
/// Request HTTP: lấy từ <see cref="IHttpContextAccessor"/>. Lời gọi hub SignalR (scope DI riêng mỗi lời gọi, HttpContext
/// không đáng tin theo transport) gắn người gọi tường minh bằng <see cref="UsePrincipal"/>.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? _principal;

    private ClaimsPrincipal? Principal => _principal ?? httpContextAccessor.HttpContext?.User;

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

    /// <summary>Gắn người gọi cho scope hiện tại (hub: <c>Context.User</c> của kết nối đã xác thực).</summary>
    public void UsePrincipal(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        _principal = principal;
    }
}
