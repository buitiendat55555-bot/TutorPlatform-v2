using System.Globalization;
using FluentValidation;
using TutorPlatform.Application.Resources;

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
            .WithMessage(Messages.EmailRequired)
            .MaximumLength(EmailMaxLength)
            .WithMessage(Format(Messages.EmailMaxLength, EmailMaxLength));

    /// <summary>Mật khẩu hiện có (đăng nhập, xác nhận email): chỉ bắt buộc + giới hạn độ dài, không áp chính sách.</summary>
    public static IRuleBuilderOptions<T, string> RequiredPassword<T>(
        this IRuleBuilderInitial<T, string> rule
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(Messages.PasswordRequired)
            .MaximumLength(PasswordMaxLength)
            .WithMessage(Format(Messages.PasswordMaxLength, PasswordMaxLength));

    public static IRuleBuilderOptions<T, string> ValidRefreshToken<T>(
        this IRuleBuilderInitial<T, string> rule
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(Messages.RefreshTokenRequired)
            .MaximumLength(RefreshTokenMaxLength)
            .WithMessage(Messages.RefreshTokenInvalid);

    /// <summary>Token trong link email (xác nhận / đặt lại mật khẩu).</summary>
    public static IRuleBuilderOptions<T, string> ValidEmailToken<T>(
        this IRuleBuilderInitial<T, string> rule,
        string missingMessage
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(missingMessage)
            .MaximumLength(EmailTokenMaxLength)
            .WithMessage(Messages.AuthInvalidToken);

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
            .WithMessage(Messages.FullNameRequired)
            .Must(n => n.Trim().Length is >= FullNameMinLength and <= FullNameMaxLength)
            .WithMessage(Format(Messages.FullNameLength, FullNameMinLength, FullNameMaxLength))
            .Must(n => !n.Any(char.IsControl))
            .WithMessage(Messages.FullNameInvalidCharacters)
            .Must(n => !ContainsLink(n))
            .WithMessage(Messages.FullNameContainsLink);

    public static bool IsValidFullName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Trim().Length is >= FullNameMinLength and <= FullNameMaxLength
        && !name.Any(char.IsControl)
        && !ContainsLink(name);

    /// <summary>Điền tham số vào mẫu thông điệp (số nguyên, không phụ thuộc culture máy chủ).</summary>
    internal static string Format(string template, params object[] args) =>
        string.Format(CultureInfo.InvariantCulture, template, args);

    private static bool ContainsLink(string value) =>
        value.Contains("://", StringComparison.Ordinal)
        || value.Contains("www.", StringComparison.OrdinalIgnoreCase);

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(
        this IRuleBuilderInitial<T, string> rule
    ) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(Messages.EmailRequired)
            .MaximumLength(EmailMaxLength)
            .WithMessage(Format(Messages.EmailMaxLength, EmailMaxLength))
            .EmailAddress()
            .WithMessage(Messages.EmailInvalid);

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
            .WithMessage(Messages.PasswordRequired)
            .MinimumLength(PasswordMinLength)
            .WithMessage(Format(Messages.PasswordMinLength, PasswordMinLength))
            .MaximumLength(PasswordMaxLength)
            .WithMessage(Format(Messages.PasswordMaxLength, PasswordMaxLength))
            .Must(p => p.Any(char.IsLetter))
            .WithMessage(Messages.PasswordRequiresLetter)
            .Must(p => p.Any(char.IsAsciiDigit))
            .WithMessage(Messages.PasswordRequiresDigit);
}
