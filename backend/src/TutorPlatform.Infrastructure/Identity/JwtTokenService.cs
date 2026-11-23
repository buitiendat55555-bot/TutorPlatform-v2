using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Access token: JWT HMAC-SHA256 (claim <c>sub</c>, <c>email</c>, <c>name</c>, <c>role</c>, <c>jti</c>).
/// Refresh token: 32 byte ngẫu nhiên (Base64Url), CSDL chỉ lưu SHA-256; xoay vòng mỗi lần dùng; dùng lại token đã
/// xoay quá ân hạn <c>Jwt:RefreshReuseGraceSeconds</c> → thu hồi cả chuỗi (family). Thời gian lấy từ <see cref="TimeProvider"/>.
/// </summary>
public sealed partial class JwtTokenService(
    IOptions<JwtOptions> options,
    TimeProvider timeProvider,
    AppDbContext dbContext,
    IHttpContextAccessor httpContextAccessor,
    ILogger<JwtTokenService> logger
) : ITokenService
{
    public const string RoleClaim = "role";
    public const int RefreshTokenBytes = 32;

    private static readonly JsonWebTokenHandler TokenHandler = new();

    private readonly JwtOptions _options = options.Value;

    public static SymmetricSecurityKey CreateSigningKey(string signingKey) =>
        new(Encoding.UTF8.GetBytes(signingKey));

    /// <summary>SHA-256 (hex chữ thường) của refresh token — giá trị lưu ở cột <c>token_hash</c>.</summary>
    public static string HashRefreshToken(string refreshToken)
    {
        ArgumentNullException.ThrowIfNull(refreshToken);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }

    public AccessToken CreateAccessToken(UserAccount user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        if (user.SecurityStamp is { } stamp)
        {
            claims.Add(
                new Claim(
                    SecurityStampClaim.Name,
                    SecurityStampClaim.Compute(stamp, _options.SigningKey)
                )
            );
        }

        claims.AddRange(user.Roles.Select(role => new Claim(RoleClaim, role)));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(
                CreateSigningKey(_options.SigningKey),
                SecurityAlgorithms.HmacSha256
            ),
        };

        return new AccessToken(TokenHandler.CreateToken(descriptor), expiresAt);
    }

    public async Task<IssuedRefreshToken> IssueRefreshTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var (entity, issued) = NewRefreshToken(userId, Guid.CreateVersion7());
        dbContext.RefreshTokens.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return issued;
    }

    public async Task<Result<RotatedRefreshToken>> RotateRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var hash = HashRefreshToken(refreshToken);
        var current = await dbContext
            .RefreshTokens.AsNoTracking()
            .Where(t => t.TokenHash == hash)
            .Select(t => new
            {
                t.Id,
                t.UserId,
                t.FamilyId,
                t.ExpiresAt,
                t.RevokedAt,
                t.ReplacedByTokenId,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (current is null)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var now = timeProvider.GetUtcNow();
        if (current.RevokedAt is { } revokedAt)
        {
            // Thu hồi do đăng xuất/đặt lại mật khẩu/khoá (không có token thay thế): chuỗi đã chết, chỉ từ chối.
            if (current.ReplacedByTokenId is null)
            {
                return AuthErrors.InvalidRefreshToken;
            }

            // Vừa xoay vòng trong ân hạn: request song song thua cuộc → từ chối nhưng giữ phiên của request thắng.
            if (now - revokedAt <= TimeSpan.FromSeconds(_options.RefreshReuseGraceSeconds))
            {
                return AuthErrors.InvalidRefreshToken;
            }

            // Token đã xoay bị dùng lại muộn: có thể bị đánh cắp → huỷ toàn bộ chuỗi.
            LogReuseDetected(logger, current.UserId, current.FamilyId);
            await RevokeFamilyAsync(current.FamilyId, cancellationToken);
            return AuthErrors.InvalidRefreshToken;
        }

        if (current.ExpiresAt <= now)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var (replacement, issued) = NewRefreshToken(current.UserId, current.FamilyId);

        // Thu hồi có điều kiện "revoked_at IS NULL" trong giao dịch: với hai request song song cùng token, UPDATE
        // thứ hai chờ khoá dòng rồi thấy 0 dòng → chỉ một request nhận token mới.
        async Task<bool> RevokeAndReplaceAsync(CancellationToken ct)
        {
            var updated = await dbContext
                .RefreshTokens.Where(t => t.Id == current.Id && t.RevokedAt == null)
                .ExecuteUpdateAsync(
                    s =>
                        s.SetProperty(t => t.RevokedAt, (DateTimeOffset?)now)
                            .SetProperty(t => t.ReplacedByTokenId, (Guid?)replacement.Id),
                    ct
                );
            if (updated == 0)
            {
                return false;
            }

            dbContext.RefreshTokens.Add(replacement);
            await dbContext.SaveChangesAsync(ct);
            return true;
        }

        bool rotated;
        if (dbContext.Database.CurrentTransaction is not null)
        {
            // Đã ở trong giao dịch của lời gọi ngoài (như EfUnitOfWork): chạy trong đó, lời gọi ngoài quyết định commit.
            rotated = await RevokeAndReplaceAsync(cancellationToken);
        }
        else
        {
            var strategy = dbContext.Database.CreateExecutionStrategy();
            rotated = await strategy.ExecuteAsync(
                async ct =>
                {
                    await using var transaction = await dbContext.Database.BeginTransactionAsync(
                        ct
                    );
                    if (!await RevokeAndReplaceAsync(ct))
                    {
                        return false;
                    }

                    await transaction.CommitAsync(ct);
                    return true;
                },
                cancellationToken
            );
        }

        if (!rotated)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        return new RotatedRefreshToken(current.UserId, current.FamilyId, issued);
    }

    public async Task RevokeFamilyAsync(
        Guid familyId,
        CancellationToken cancellationToken = default
    )
    {
        var now = timeProvider.GetUtcNow();
        await dbContext
            .RefreshTokens.Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(
                s => s.SetProperty(t => t.RevokedAt, (DateTimeOffset?)now),
                cancellationToken
            );
    }

    public async Task RevokeAllRefreshTokensAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var now = timeProvider.GetUtcNow();
        await dbContext
            .RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(
                s => s.SetProperty(t => t.RevokedAt, (DateTimeOffset?)now),
                cancellationToken
            );
    }

    public async Task<bool> RevokeRefreshTokenAsync(
        string refreshToken,
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return false;
        }

        // Thu hồi cả chuỗi chứa token (kể cả khi token gửi lên là token cũ đã xoay): client có thể chỉ còn giữ token
        // cũ, nhưng đăng xuất phải kết thúc phiên đó. Chỉ khi token thuộc người dùng hiện tại (chống IDOR).
        var hash = HashRefreshToken(refreshToken);
        var familyId = await dbContext
            .RefreshTokens.Where(t => t.TokenHash == hash && t.UserId == userId)
            .Select(t => (Guid?)t.FamilyId)
            .FirstOrDefaultAsync(cancellationToken);
        if (familyId is not { } family)
        {
            return false;
        }

        await RevokeFamilyAsync(family, cancellationToken);
        return true;
    }

    private (RefreshToken Entity, IssuedRefreshToken Issued) NewRefreshToken(
        Guid userId,
        Guid familyId
    )
    {
        var now = timeProvider.GetUtcNow();
        var raw = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        var ip = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

        var entity = new RefreshToken
        {
            UserId = userId,
            FamilyId = familyId,
            TokenHash = HashRefreshToken(raw),
            CreatedAt = now,
            ExpiresAt = now.AddDays(_options.RefreshTokenDays),
            CreatedByIp = ip is { Length: > RefreshToken.IpMaxLength }
                ? ip[..RefreshToken.IpMaxLength]
                : ip,
        };
        return (entity, new IssuedRefreshToken(raw, entity.ExpiresAt));
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Phát hiện dùng lại refresh token đã thu hồi (người dùng {UserId}, chuỗi {FamilyId}); thu hồi cả chuỗi"
    )]
    private static partial void LogReuseDetected(ILogger logger, Guid userId, Guid familyId);
}
