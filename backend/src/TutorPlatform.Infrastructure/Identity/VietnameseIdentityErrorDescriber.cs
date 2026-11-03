using Microsoft.AspNetCore.Identity;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Thông báo lỗi Identity bằng tiếng Việt (các lỗi có thể tới tay người dùng qua ProblemDetails). Mã lỗi
/// (<see cref="IdentityError.Code"/>) giữ nguyên để code ánh xạ.
/// </summary>
public sealed class VietnameseIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError PasswordTooShort(int length) =>
        new()
        {
            Code = nameof(PasswordTooShort),
            Description = $"Mật khẩu phải có ít nhất {length} ký tự.",
        };

    public override IdentityError PasswordRequiresDigit() =>
        new()
        {
            Code = nameof(PasswordRequiresDigit),
            Description = "Mật khẩu phải có ít nhất một chữ số.",
        };

    public override IdentityError DuplicateEmail(string email) =>
        new() { Code = nameof(DuplicateEmail), Description = "Email này đã được đăng ký." };

    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = "Email này đã được đăng ký." };

    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = "Email không hợp lệ." };

    public override IdentityError InvalidUserName(string? userName) =>
        new() { Code = nameof(InvalidUserName), Description = "Email không hợp lệ." };

    public override IdentityError InvalidToken() =>
        new()
        {
            Code = nameof(InvalidToken),
            Description = "Mã xác nhận không hợp lệ hoặc đã hết hạn.",
        };
}

/// <summary>Identity không có tuỳ chọn "bắt buộc chữ cái" (chỉ có chữ hoa/thường riêng) → bổ sung validator.</summary>
public sealed class LetterRequiredPasswordValidator : IPasswordValidator<AppUser>
{
    public const string ErrorCode = "PasswordRequiresLetter";

    public Task<IdentityResult> ValidateAsync(
        UserManager<AppUser> manager,
        AppUser user,
        string? password
    ) =>
        Task.FromResult(
            password is not null && password.Any(char.IsLetter)
                ? IdentityResult.Success
                : IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = ErrorCode,
                        Description = "Mật khẩu phải có ít nhất một chữ cái.",
                    }
                )
        );
}
