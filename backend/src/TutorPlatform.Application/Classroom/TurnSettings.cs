using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace TutorPlatform.Application.Classroom;

/// <summary>
/// Cấu hình TURN (<c>Classroom:Turn</c>) theo "TURN REST API" (coturn <c>use-auth-secret</c> + <c>static-auth-secret</c>):
/// API phát credential ngắn hạn <c>username = {hết hạn unix}:{userId}</c>, <c>credential = base64(HMAC-SHA1(secret, username))</c>.
/// Secret dùng chung với máy chủ TURN, chỉ đặt qua biến môi trường; <see cref="ToString"/> không lộ secret.
/// </summary>
public sealed class TurnSettings
{
    public const int MinSecretLength = 16;
    public const int MaxTtlSeconds = 3600;
    public const int DefaultTtlSeconds = 3600;
    public const int MinTtlSeconds = 60;

    private readonly byte[]? _secret;
    private readonly string? _staticUsername;
    private readonly string? _staticCredential;

    public TurnSettings(
        IReadOnlyList<string> urls,
        string sharedSecret,
        int ttlSeconds = DefaultTtlSeconds
    )
    {
        ArgumentNullException.ThrowIfNull(urls);
        if (
            urls.Count == 0
            || urls.Any(u =>
                string.IsNullOrWhiteSpace(u)
                || !(
                    u.StartsWith("turn:", StringComparison.OrdinalIgnoreCase)
                    || u.StartsWith("turns:", StringComparison.OrdinalIgnoreCase)
                )
            )
        )
        {
            throw new ArgumentException(
                "Classroom:Turn:Urls cần ít nhất một URL turn:/turns:.",
                nameof(urls)
            );
        }

        if (string.IsNullOrWhiteSpace(sharedSecret) || sharedSecret.Length < MinSecretLength)
        {
            throw new ArgumentException(
                $"Classroom:Turn:SharedSecret cần ít nhất {MinSecretLength} ký tự.",
                nameof(sharedSecret)
            );
        }

        if (ttlSeconds is < MinTtlSeconds or > MaxTtlSeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ttlSeconds),
                $"Classroom:Turn:TtlSeconds phải từ {MinTtlSeconds} tới {MaxTtlSeconds}."
            );
        }

        Urls = urls;
        _secret = Encoding.UTF8.GetBytes(sharedSecret);
        Ttl = TimeSpan.FromSeconds(ttlSeconds);
    }

    /// <summary>
    /// Chế độ credential tĩnh cho dịch vụ TURN thuê (Metered, Twilio...) tự cấp username/credential cố định: API phát lại đúng
    /// cặp này cho người trong buổi học. Không có tính ngắn hạn; xoay khoá ở nhà cung cấp khi cần.
    /// </summary>
    public TurnSettings(
        IReadOnlyList<string> urls,
        string username,
        string credential,
        bool isStatic
    )
    {
        ArgumentNullException.ThrowIfNull(urls);
        if (!isStatic)
        {
            throw new ArgumentException("Dùng hàm tạo secret dùng chung.", nameof(isStatic));
        }

        if (urls.Count == 0 || urls.Any(u => !IsTurnUrl(u)))
        {
            throw new ArgumentException(
                "Classroom:Turn:Urls cần ít nhất một URL turn:/turns:.",
                nameof(urls)
            );
        }

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(credential))
        {
            throw new ArgumentException(
                "Classroom:Turn:Username và Credential không được rỗng.",
                nameof(username)
            );
        }

        Urls = urls;
        _staticUsername = username;
        _staticCredential = credential;
        Ttl = TimeSpan.FromSeconds(DefaultTtlSeconds);
    }

    private static bool IsTurnUrl(string? u) =>
        !string.IsNullOrWhiteSpace(u)
        && (
            u.StartsWith("turn:", StringComparison.OrdinalIgnoreCase)
            || u.StartsWith("turns:", StringComparison.OrdinalIgnoreCase)
        );

    public IReadOnlyList<string> Urls { get; }

    public TimeSpan Ttl { get; }

    /// <summary>Credential TURN cho <paramref name="userId"/> hiệu lực tới <c>now + Ttl</c>.</summary>
    public IceServerDto CreateIceServer(Guid userId, DateTimeOffset now)
    {
        if (_staticUsername is not null)
        {
            return new IceServerDto(Urls, _staticUsername, _staticCredential!);
        }

        var expiry = (now + Ttl).ToUnixTimeSeconds();
        var username =
            $"{expiry.ToString(CultureInfo.InvariantCulture)}:{userId.ToString("D", CultureInfo.InvariantCulture)}";
#pragma warning disable CA5350 // HMAC-SHA1 là bắt buộc theo TURN REST API (coturn use-auth-secret); khoá ngẫu nhiên, không dùng để băm mật khẩu.
        var credential = Convert.ToBase64String(
            HMACSHA1.HashData(_secret!, Encoding.UTF8.GetBytes(username))
        );
#pragma warning restore CA5350
        return new IceServerDto(Urls, username, credential);
    }

    public override string ToString() => $"TurnSettings({Urls.Count} url, ttl {Ttl.TotalSeconds}s)";
}
