using Microsoft.AspNetCore.Identity;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Ánh xạ lỗi của Identity (tạo tài khoản, đặt lại mật khẩu) sang <see cref="Error"/>. Trùng email/tên đăng nhập →
/// <see cref="AuthErrors.EmailTaken"/>; còn lại → lỗi 400 theo trường camelCase như body request: lỗi email/tên đăng
/// nhập vào <c>email</c>, mọi lỗi khác (chính sách mật khẩu, kể cả validator tự thêm) vào trường mật khẩu — không bao
/// giờ sinh khoá rỗng.
/// </summary>
public static class IdentityErrorMapper
{
    public const string PasswordField = "password";
    public const string NewPasswordField = "newPassword";
    public const string EmailField = "email";

    public static Error ToError(IEnumerable<IdentityError> errors, string passwordField)
    {
        ArgumentNullException.ThrowIfNull(errors);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordField);

        var list = errors.ToList();
        if (
            list.Exists(e =>
                e.Code
                    is nameof(IdentityErrorDescriber.DuplicateEmail)
                        or nameof(IdentityErrorDescriber.DuplicateUserName)
            )
        )
        {
            return AuthErrors.EmailTaken;
        }

        var fields = list.GroupBy(e => IsEmailError(e) ? EmailField : passwordField)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.Description).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal
            );
        return Error.Validation(fields);
    }

    private static bool IsEmailError(IdentityError error) =>
        error.Code.Contains("Email", StringComparison.Ordinal)
        || error.Code.Contains("UserName", StringComparison.Ordinal);
}
