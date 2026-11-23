using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>Trạng thái người dùng cần cho việc kiểm tra access token (đọc từ CSDL, không có thông tin nhạy cảm khác).</summary>
public sealed record SecurityStampSnapshot(string Stamp, bool LockedByAdmin);

/// <summary>Nguồn dữ liệu cho <see cref="AccessTokenStatusChecker"/> (tách ra để test đếm số lần truy vấn).</summary>
public interface ISecurityStampLookup
{
    /// <summary>Trạng thái hiện tại, hoặc <c>null</c> nếu người dùng không còn tồn tại.</summary>
    Task<SecurityStampSnapshot?> FindAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>Truy vấn nhẹ một dòng (chỉ 2 cột) qua scope riêng — checker là singleton nên không giữ DbContext.</summary>
public sealed class EfSecurityStampLookup(IServiceScopeFactory scopeFactory) : ISecurityStampLookup
{
    public async Task<SecurityStampSnapshot?> FindAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await db
            .Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.SecurityStamp, u.LockoutEnd })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : new SecurityStampSnapshot(
                row.SecurityStamp ?? string.Empty,
                row.LockoutEnd is { } end && IdentityService.IsAdminLock(end)
            );
    }
}

/// <summary>
/// Claim "dấu vân tay security stamp": HMAC-SHA256(khoá ký JWT, stamp) cắt còn 16 byte, Base64Url. Không đảo ngược
/// được và không lộ stamp thật (stamp còn dùng làm khoá cho token xác nhận email/đặt lại mật khẩu của Identity).
/// </summary>
public static class SecurityStampClaim
{
    public const string Name = "sst";
    private const int HashBytes = 16;

    public static string Compute(string securityStamp, string signingKey)
    {
        ArgumentNullException.ThrowIfNull(securityStamp);
        ArgumentNullException.ThrowIfNull(signingKey);
        var mac = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(signingKey),
            Encoding.UTF8.GetBytes(securityStamp)
        );
        return Base64Url.EncodeToString(mac.AsSpan(0, HashBytes));
    }

    public static bool Matches(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(actual)
        );
}

/// <summary>
/// Kiểm tra access token còn hiệu lực sau khi chữ ký/hạn đã hợp lệ (gọi từ <c>OnTokenValidated</c>, dùng chung cho REST
/// và SignalR vì cả hai đi qua scheme JwtBearer). Token bị từ chối khi người dùng không còn, bị admin khoá, hoặc
/// security stamp đã đổi (khoá, đặt lại mật khẩu...). Trạng thái được đệm theo userId trong
/// <see cref="JwtOptions.RevocationCacheSeconds"/> giây nên không thêm truy vấn CSDL cho mỗi request.
/// </summary>
public sealed partial class AccessTokenStatusChecker(
    ISecurityStampLookup lookup,
    IMemoryCache cache,
    IOptions<JwtOptions> options,
    ILogger<AccessTokenStatusChecker> logger
) : IAccessTokenInvalidator
{
    /// <summary>Giá trị đệm: <c>ExpectedHash</c> null = người dùng không tồn tại.</summary>
    private sealed record Entry(string? ExpectedHash, bool LockedByAdmin);

    private readonly JwtOptions _options = options.Value;

    private static string Key(Guid userId) => $"tp:sst:{userId:N}";

    public void Invalidate(Guid userId) => cache.Remove(Key(userId));

    /// <summary>
    /// <paramref name="tokenStampHash"/> là claim <c>sst</c> của token. Lỗi tra cứu (CSDL) → coi là còn hiệu lực
    /// (fail-open có chủ đích): khi CSDL hỏng thì mọi endpoint cần dữ liệu cũng hỏng, còn trả 401 sẽ đá văng cả
    /// người dùng hợp lệ (client xoá phiên) chỉ vì sự cố thoáng qua; token vẫn bị chữ ký và hạn 15 phút giới hạn.
    /// Kết quả lỗi KHÔNG được đệm để request sau thử lại.
    /// </summary>
    public async ValueTask<bool> IsActiveAsync(
        Guid userId,
        string tokenStampHash,
        CancellationToken cancellationToken
    )
    {
        Entry entry;
        try
        {
            entry = await GetEntryAsync(userId, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogLookupFailed(logger, ex, userId);
            return true;
        }

        return entry is { ExpectedHash: { } expected, LockedByAdmin: false }
            && SecurityStampClaim.Matches(expected, tokenStampHash);
    }

    private async ValueTask<Entry> GetEntryAsync(Guid userId, CancellationToken cancellationToken)
    {
        var key = Key(userId);
        if (cache.TryGetValue(key, out Entry? cached) && cached is not null)
        {
            return cached;
        }

        var snapshot = await lookup.FindAsync(userId, cancellationToken);
        var entry = snapshot is null
            ? new Entry(null, false)
            : new Entry(
                SecurityStampClaim.Compute(snapshot.Stamp, _options.SigningKey),
                snapshot.LockedByAdmin
            );

        if (_options.RevocationCacheSeconds > 0)
        {
            cache.Set(key, entry, TimeSpan.FromSeconds(_options.RevocationCacheSeconds));
        }

        return entry;
    }

    /// <summary>Handler cho <c>JwtBearerEvents.OnTokenValidated</c>.</summary>
    public static async Task OnTokenValidated(TokenValidatedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var principal = context.Principal;
        var stampHash = principal?.FindFirstValue(SecurityStampClaim.Name);
        if (stampHash is null)
        {
            // Token phát hành trước khi có claim (hoặc người dùng giả trong test): hợp lệ tới hết hạn 15 phút, để
            // triển khai không làm văng người dùng đang đăng nhập. Xem ADR 0017.
            return;
        }

        var checker = context.HttpContext.RequestServices.GetService<AccessTokenStatusChecker>();
        if (checker is null)
        {
            return;
        }

        if (
            !Guid.TryParse(principal!.FindFirstValue("sub"), out var userId)
            || !await checker.IsActiveAsync(userId, stampHash, context.HttpContext.RequestAborted)
        )
        {
            context.Fail("Access token đã bị thu hồi.");
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không tra cứu được security stamp của người dùng {UserId}; tạm coi token còn hiệu lực"
    )]
    private static partial void LogLookupFailed(ILogger logger, Exception ex, Guid userId);
}
