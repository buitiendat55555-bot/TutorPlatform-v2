using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth.Abstractions;

/// <summary>Cổng tới hệ thống tài khoản (ASP.NET Identity ở Infrastructure).</summary>
public interface IIdentityService
{
    /// <summary>
    /// Tạo tài khoản (email là tên đăng nhập, chưa xác nhận) và gán vai trò. Lỗi: <see cref="AuthErrors.EmailTaken"/>,
    /// lỗi validation khi mật khẩu không đạt chính sách.
    /// </summary>
    Task<Result<UserAccount>> CreateUserAsync(
        NewUserAccount user,
        CancellationToken cancellationToken = default
    );

    Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<UserAccount?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Kiểm tra email + mật khẩu có tính khoá tài khoản (5 lần sai/15 phút). Không kiểm tra xác nhận email —
    /// use case quyết định sau khi mật khẩu đúng.
    /// </summary>
    Task<PasswordCheckResult> CheckPasswordAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default
    );

    /// <summary>Sinh token xác nhận email, đã mã hoá Base64Url. <c>null</c> nếu không có người dùng.</summary>
    Task<string?> GenerateEmailConfirmationTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    /// <summary>Xác nhận email bằng token Base64Url. Lỗi: <see cref="AuthErrors.InvalidToken"/>.</summary>
    Task<Result> ConfirmEmailAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default
    );

    /// <summary>Sinh token đặt lại mật khẩu, đã mã hoá Base64Url. <c>null</c> nếu không có người dùng.</summary>
    Task<string?> GeneratePasswordResetTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Đặt lại mật khẩu bằng token Base64Url: đổi mật khẩu + security stamp, xoá số lần sai và bỏ khoá tài khoản.
    /// Lỗi: <see cref="AuthErrors.InvalidToken"/> (token sai/hết hạn/đã dùng hoặc không có người dùng — cùng một
    /// lỗi), lỗi validation khi mật khẩu không đạt chính sách.
    /// </summary>
    Task<Result> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default
    );
}
