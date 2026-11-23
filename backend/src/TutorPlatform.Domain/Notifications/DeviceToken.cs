using System.Security.Cryptography;
using System.Text;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Notifications;

/// <summary>Nền tảng của thiết bị nhận push.</summary>
public enum DevicePlatform
{
    Android,
    Ios,
}

/// <summary>
/// Token push (FCM) của một thiết bị. Một token thuộc đúng một tài khoản tại một thời điểm: thiết bị đăng nhập tài khoản
/// khác thì token chuyển chủ (<see cref="Reassign"/>). Chỉ lưu chuỗi token (không bí mật nhưng không bao giờ ghi log).
/// <see cref="TokenHash"/> (SHA-256 hex) là khoá duy nhất — token dài tới 4096 ký tự vượt giới hạn kích thước của index.
/// </summary>
public sealed class DeviceToken : Entity
{
    public const int TokenMaxLength = 4096;
    public const int MaxPerUser = 20;

    private DeviceToken() { }

    private DeviceToken(Guid userId, string token, DevicePlatform platform, DateTimeOffset now)
    {
        UserId = userId;
        Token = token;
        TokenHash = HashOf(token);
        Platform = platform;
        CreatedAt = now;
        LastSeenAt = now;
    }

    public Guid UserId { get; private set; }

    public string Token { get; private set; } = string.Empty;

    /// <summary>SHA-256 (hex thường, 64 ký tự) của <see cref="Token"/>; có chỉ mục duy nhất.</summary>
    public string TokenHash { get; private set; } = string.Empty;

    public DevicePlatform Platform { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastSeenAt { get; private set; }

    public static bool IsValidToken(string? token) =>
        !string.IsNullOrWhiteSpace(token)
        && token.Length <= TokenMaxLength
        && token.All(c => !char.IsWhiteSpace(c) && !char.IsControl(c));

    public static string HashOf(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    public static DeviceToken Register(
        Guid userId,
        string token,
        DevicePlatform platform,
        DateTimeOffset now
    )
    {
        if (!IsValidToken(token))
        {
            throw new ArgumentException("Token thiết bị không hợp lệ.", nameof(token));
        }

        return new DeviceToken(userId, token, platform, now);
    }

    /// <summary>Thiết bị còn hoạt động: làm mới mốc thấy, nền tảng và chủ sở hữu (đổi tài khoản trên cùng thiết bị).</summary>
    public void Reassign(Guid userId, DevicePlatform platform, DateTimeOffset now)
    {
        UserId = userId;
        Platform = platform;
        LastSeenAt = now;
    }
}
