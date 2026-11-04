using TutorPlatform.Application.Auth.Abstractions;

namespace TutorPlatform.Application.Auth.Common;

/// <summary>Người dùng gắn với cặp token (phần <c>user</c> của <see cref="AuthResponse"/>).</summary>
public sealed record AuthUserDto(
    Guid Id,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles
)
{
    public static AuthUserDto From(UserAccount user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new AuthUserDto(user.Id, user.Email, user.FullName, user.Roles);
    }
}

/// <summary>Kết quả đăng nhập/làm mới: access token (JWT, 15 phút) + refresh token (xoay vòng, 7 ngày).</summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    AuthUserDto User
)
{
    public static AuthResponse Create(
        AccessToken accessToken,
        IssuedRefreshToken refreshToken,
        UserAccount user
    )
    {
        ArgumentNullException.ThrowIfNull(accessToken);
        ArgumentNullException.ThrowIfNull(refreshToken);
        return new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAt,
            refreshToken.Token,
            refreshToken.ExpiresAt,
            AuthUserDto.From(user)
        );
    }
}
