using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>Tuỳ chọn riêng cho token đặt lại mật khẩu: hiệu lực ngắn hơn token xác nhận email (24 giờ).</summary>
public sealed class PasswordResetTokenProviderOptions : DataProtectionTokenProviderOptions
{
    /// <summary>Khớp câu "hiệu lực trong 1 giờ" trong mẫu email <c>PasswordReset.*</c>.</summary>
    public static readonly TimeSpan Lifespan = TimeSpan.FromHours(1);

    public PasswordResetTokenProviderOptions()
    {
        Name = PasswordResetTokenProvider.ProviderName;
        TokenLifespan = Lifespan;
    }
}

/// <summary>
/// Token đặt lại mật khẩu (Data Protection, gắn security stamp — dùng xong là hết hiệu lực vì stamp đổi). Tách khỏi
/// provider mặc định chỉ để có thời hạn 1 giờ: link đặt lại mật khẩu là "chìa khoá" tài khoản, nằm trong hộp thư
/// càng lâu càng rủi ro.
/// </summary>
public sealed class PasswordResetTokenProvider(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<PasswordResetTokenProviderOptions> options,
    ILogger<DataProtectorTokenProvider<AppUser>> logger
) : DataProtectorTokenProvider<AppUser>(dataProtectionProvider, options, logger)
{
    public const string ProviderName = "PasswordResetDataProtector";
}
