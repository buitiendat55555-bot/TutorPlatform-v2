using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth.Abstractions;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

/// <summary>Refresh token thô (chỉ trả cho client một lần; CSDL chỉ lưu hash).</summary>
public sealed record IssuedRefreshToken(string Token, DateTimeOffset ExpiresAt);

/// <summary>Kết quả xoay vòng: token cũ đã bị thu hồi, <see cref="Token"/> là token mới cùng chuỗi.</summary>
public sealed record RotatedRefreshToken(Guid UserId, Guid FamilyId, IssuedRefreshToken Token);

/// <summary>Phát hành access token (JWT) và quản lý vòng đời refresh token.</summary>
public interface ITokenService
{
    AccessToken CreateAccessToken(UserAccount user);

    /// <summary>Tạo refresh token mở một chuỗi (family) mới — dùng khi đăng nhập.</summary>
    Task<IssuedRefreshToken> IssueRefreshTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Đổi refresh token hợp lệ lấy token mới cùng chuỗi và thu hồi token cũ (chỉ một request song song thắng).
    /// Token đã xoay mà dùng lại: trong ân hạn chỉ từ chối, quá ân hạn → thu hồi cả chuỗi; token thu hồi do đăng xuất/
    /// đặt lại/khoá luôn bị từ chối. Lỗi: <see cref="AuthErrors.InvalidRefreshToken"/>.
    /// </summary>
    Task<Result<RotatedRefreshToken>> RotateRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default
    );

    Task RevokeFamilyAsync(Guid familyId, CancellationToken cancellationToken = default);

    /// <summary>Thu hồi mọi refresh token còn hiệu lực của người dùng (đăng xuất mọi thiết bị).</summary>
    Task RevokeAllRefreshTokensAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Nếu token (còn hiệu lực hoặc token cũ đã xoay) thuộc <paramref name="userId"/>: thu hồi mọi token còn hiệu lực
    /// của chuỗi chứa nó. Trả về token có thuộc người dùng hay không.
    /// </summary>
    Task<bool> RevokeRefreshTokenAsync(
        string refreshToken,
        Guid userId,
        CancellationToken cancellationToken = default
    );
}
