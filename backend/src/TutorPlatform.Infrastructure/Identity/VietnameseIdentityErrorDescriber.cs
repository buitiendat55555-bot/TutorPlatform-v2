using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Identity;
using TutorPlatform.Infrastructure.Resources;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Thông báo lỗi Identity bằng tiếng Việt, lấy từ <c>Resources/InfrastructureMessages.resx</c> (các lỗi có thể tới
/// tay người dùng qua ProblemDetails). Mã lỗi (<see cref="IdentityError.Code"/>) giữ nguyên để code ánh xạ.
/// </summary>
public sealed class VietnameseIdentityErrorDescriber : IdentityErrorDescriber
{
    private static readonly CompositeFormat PasswordTooShortFormat = CompositeFormat.Parse(
        InfrastructureMessages.IdentityPasswordTooShort
    );

    public override IdentityError PasswordTooShort(int length) =>
        new()
        {
            Code = nameof(PasswordTooShort),
            Description = string.Format(
                CultureInfo.InvariantCulture,
                PasswordTooShortFormat,
                length
            ),
        };

    public override IdentityError PasswordRequiresDigit() =>
        new()
        {
            Code = nameof(PasswordRequiresDigit),
            Description = InfrastructureMessages.IdentityPasswordRequiresDigit,
        };

    public override IdentityError DuplicateEmail(string email) =>
        new()
        {
            Code = nameof(DuplicateEmail),
            Description = InfrastructureMessages.IdentityDuplicateEmail,
        };

    public override IdentityError DuplicateUserName(string userName) =>
        new()
        {
            Code = nameof(DuplicateUserName),
            Description = InfrastructureMessages.IdentityDuplicateEmail,
        };

    public override IdentityError InvalidEmail(string? email) =>
        new()
        {
            Code = nameof(InvalidEmail),
            Description = InfrastructureMessages.IdentityInvalidEmail,
        };

    public override IdentityError InvalidUserName(string? userName) =>
        new()
        {
            Code = nameof(InvalidUserName),
            Description = InfrastructureMessages.IdentityInvalidEmail,
        };

    public override IdentityError InvalidToken() =>
        new()
        {
            Code = nameof(InvalidToken),
            Description = InfrastructureMessages.IdentityInvalidToken,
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
                        Description = InfrastructureMessages.IdentityPasswordRequiresLetter,
                    }
                )
        );
}
