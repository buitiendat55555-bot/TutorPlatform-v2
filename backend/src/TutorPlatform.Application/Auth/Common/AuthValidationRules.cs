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

    public const int FullNameMinLength = 2;

    /// <summary>Tên hiển thị (cột cho phép 200; giới hạn nghiệp vụ chặt hơn).</summary>
    public const int FullNameMaxLength = 100;

    /// <summary>Refresh token thật là 43 ký tự Base64Url; dư cho đổi định dạng.</summary>
    public const int RefreshTokenMaxLength = 128;

    /// <summary>Token xác nhận email/đặt lại mật khẩu (Base64Url của token Identity, vài trăm ký tự).</summary>
    public const int EmailTokenMaxLength = 2048;

    /// <summary>Google ID token thường ~1–1,5 KB.</summary>
    public const int GoogleIdTokenMaxLength = 4096;

    /// <summary>Email khi đăng nhập: chỉ bắt buộc + giới hạn độ dài (không kiểm định dạng để không lộ quy tắc).</summary>
    public static IRuleBuilderOptions<T, string> RequiredEmail<T>(
        this IRuleBuilderInitial<T, string> rule
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Email là bắt buộc.")
            .MaximumLength(EmailMaxLength)
            .WithMessage($"Email tối đa {EmailMaxLength} ký tự.");

    /// <summary>Mật khẩu hiện có (đăng nhập, xác nhận email): chỉ bắt buộc + giới hạn độ dài, không áp chính sách.</summary>
    public static IRuleBuilderOptions<T, string> RequiredPassword<T>(
        this IRuleBuilderInitial<T, string> rule
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Mật khẩu là bắt buộc.")
            .MaximumLength(PasswordMaxLength)
            .WithMessage($"Mật khẩu tối đa {PasswordMaxLength} ký tự.");

    public static IRuleBuilderOptions<T, string> ValidRefreshToken<T>(
        this IRuleBuilderInitial<T, string> rule
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Thiếu refresh token.")
            .MaximumLength(RefreshTokenMaxLength)
            .WithMessage("Refresh token không hợp lệ.");

    /// <summary>Token trong link email (xác nhận / đặt lại mật khẩu).</summary>
    public static IRuleBuilderOptions<T, string> ValidEmailToken<T>(
        this IRuleBuilderInitial<T, string> rule,
        string missingMessage
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(missingMessage)
            .MaximumLength(EmailTokenMaxLength)
            .WithMessage("Liên kết không hợp lệ hoặc đã hết hạn.");

    /// <summary>
    /// Họ tên hiển thị: 2–100 ký tự (sau khi bỏ khoảng trắng đầu/cuối), không có ký tự điều khiển, không chứa link
    /// (<c>://</c>, <c>www.</c>) — tên hiện trong thông báo, chat, email của người khác nên không được thành kênh lừa
    /// đảo.
    /// </summary>
    public static IRuleBuilderOptions<T, string> ValidFullName<T>(
        this IRuleBuilderInitial<T, string> rule
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .Must(n => !string.IsNullOrWhiteSpace(n))
            .WithMessage("Họ tên là bắt buộc.")
            .Must(n => n.Trim().Length is >= FullNameMinLength and <= FullNameMaxLength)
            .WithMessage($"Họ tên phải từ {FullNameMinLength} đến {FullNameMaxLength} ký tự.")
            .Must(n => !n.Any(char.IsControl))
            .WithMessage("Họ tên chứa ký tự không hợp lệ.")
            .Must(n => !ContainsLink(n))
            .WithMessage("Họ tên không được chứa đường dẫn website.");

    public static bool IsValidFullName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Trim().Length is >= FullNameMinLength and <= FullNameMaxLength
        && !name.Any(char.IsControl)
        && !ContainsLink(name);

    private static bool ContainsLink(string value) =>
        value.Contains("://", StringComparison.Ordinal)
        || value.Contains("www.", StringComparison.OrdinalIgnoreCase);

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
