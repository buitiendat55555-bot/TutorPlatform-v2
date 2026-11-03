using FluentValidation;

namespace TutorPlatform.Application.Auth.Common;

/// <summary>Quy tắc kiểm tra dùng chung cho các use case xác thực.</summary>
internal static class AuthValidationRules
{
    /// <summary>Giới hạn độ dài email (RFC 5321) — cũng là độ dài cột user_name/email của Identity.</summary>
    public const int EmailMaxLength = 256;

    public const int PasswordMinLength = 8;

    /// <summary>Giới hạn trên để chặn chuỗi cực dài làm chậm hàm băm.</summary>
    public const int PasswordMaxLength = 128;

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(
        this IRuleBuilderInitial<T, string> rule
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Email là bắt buộc.")
            .MaximumLength(EmailMaxLength)
            .WithMessage($"Email tối đa {EmailMaxLength} ký tự.")
            .EmailAddress()
            .WithMessage("Email không hợp lệ.");

    /// <summary>
    /// Chính sách mật khẩu: ≥ 8 ký tự, có ít nhất một chữ cái và một chữ số. Không bắt buộc chữ hoa hay ký tự
    /// đặc biệt (theo khuyến nghị NIST SP 800-63B: ưu tiên độ dài hơn quy tắc phức tạp).
    /// Identity ở Infrastructure áp cùng chính sách.
    /// </summary>
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(
        this IRuleBuilderInitial<T, string> rule
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Mật khẩu là bắt buộc.")
            .MinimumLength(PasswordMinLength)
            .WithMessage($"Mật khẩu phải có ít nhất {PasswordMinLength} ký tự.")
            .MaximumLength(PasswordMaxLength)
            .WithMessage($"Mật khẩu tối đa {PasswordMaxLength} ký tự.")
            .Must(p => p.Any(char.IsLetter))
            .WithMessage("Mật khẩu phải có ít nhất một chữ cái.")
            .Must(p => p.Any(char.IsAsciiDigit))
            .WithMessage("Mật khẩu phải có ít nhất một chữ số.");
}
