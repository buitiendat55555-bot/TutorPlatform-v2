using Google.Apis.Auth;
using Google.Apis.Util;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Auth.Abstractions;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Cấu hình đăng nhập Google (mục <c>Auth:Google</c>). <see cref="ClientIds"/> là các OAuth client id (web, Android,
/// iOS) được chấp nhận làm <c>aud</c> của ID token; để rỗng trong appsettings, đặt qua user-secrets/biến môi trường
/// (<c>Auth__Google__ClientIds__0</c>). Rỗng → tắt đăng nhập Google.
/// </summary>
public sealed class GoogleAuthOptions
{
    public const string SectionName = "Auth:Google";

    public string[] ClientIds { get; set; } = [];

    public bool IsConfigured => ClientIds.Any(id => !string.IsNullOrWhiteSpace(id));
}

/// <summary>
/// Xác thực Google ID token bằng <c>Google.Apis.Auth</c>: chữ ký RS256 theo khoá công khai của Google (thư viện tự tải
/// và cache), issuer <c>accounts.google.com</c>, hạn, và audience thuộc <see cref="GoogleAuthOptions.ClientIds"/>.
/// </summary>
public sealed partial class GoogleTokenVerifier(
    IOptions<GoogleAuthOptions> options,
    TimeProvider timeProvider,
    ILogger<GoogleTokenVerifier> logger
) : IGoogleTokenVerifier
{
    public bool IsEnabled => options.Value.IsConfigured;

    public async Task<GoogleUserInfo?> VerifyAsync(
        string idToken,
        CancellationToken cancellationToken = default
    )
    {
        // Bắt buộc: với Audience rỗng thư viện BỎ QUA kiểm tra aud → token cấp cho ứng dụng khác cũng lọt.
        if (!IsEnabled || string.IsNullOrWhiteSpace(idToken))
        {
            return null;
        }

        var settings = new GoogleJsonWebSignature.ValidationSettings
        {
            Audience = options
                .Value.ClientIds.Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .ToArray(),
            Clock = new TimeProviderClock(timeProvider),
        };

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
            return new GoogleUserInfo(
                payload.Subject,
                payload.Email,
                payload.EmailVerified,
                payload.Name
            );
        }
        catch (InvalidJwtException ex)
        {
            // Không ghi token; thông điệp của thư viện chỉ mô tả lý do (hết hạn, sai aud, sai chữ ký...).
            LogInvalidToken(logger, ex.Message);
            return null;
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Google ID token không hợp lệ: {Reason}"
    )]
    private static partial void LogInvalidToken(ILogger logger, string reason);

    /// <summary>Cho thư viện Google dùng cùng đồng hồ với ứng dụng.</summary>
    private sealed class TimeProviderClock(TimeProvider timeProvider) : IClock
    {
        public DateTime Now => timeProvider.GetLocalNow().DateTime;

        public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;
    }
}
