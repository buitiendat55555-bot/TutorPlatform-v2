using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.Extensions.Options;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Cấu hình JWT (mục <c>Jwt</c>). <see cref="SigningKey"/> là bí mật: đặt bằng <c>dotnet user-secrets</c> hoặc biến
/// môi trường <c>Jwt__SigningKey</c>, không ghi vào appsettings. Thiếu/ngắn → app không khởi động.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC-SHA256 cần khoá ≥ 256 bit.</summary>
    public const int MinSigningKeyBytes = 32;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    [Required]
    public string SigningKey { get; set; } = string.Empty;

    [Range(1, 60)]
    public int AccessTokenMinutes { get; set; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; set; } = 7;
}

/// <summary>Kiểm tra độ dài khoá ký (DataAnnotations không diễn đạt được "≥ 32 byte UTF-8").</summary>
public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (
            Encoding.UTF8.GetByteCount(options.SigningKey ?? string.Empty)
            < JwtOptions.MinSigningKeyBytes
        )
        {
            return ValidateOptionsResult.Fail(
                $"Jwt:SigningKey phải dài ít nhất {JwtOptions.MinSigningKeyBytes} byte. Đặt bằng "
                    + "`dotnet user-secrets set \"Jwt:SigningKey\" \"...\"` hoặc biến môi trường Jwt__SigningKey."
            );
        }

        return ValidateOptionsResult.Success;
    }
}
