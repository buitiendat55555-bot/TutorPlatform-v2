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

    /// <summary>
    /// Xác nhận email bằng token Base64Url KÈM mật khẩu hiện tại của tài khoản. Sai mật khẩu tính vào số lần sai
    /// (khoá như đăng nhập). Lỗi: <see cref="AuthErrors.InvalidToken"/> (token sai/hết hạn, sai mật khẩu, không có
    /// người dùng hoặc tài khoản không có mật khẩu — cùng một lỗi), <see cref="AuthErrors.LockedOut"/>.
    /// </summary>
    Task<Result> ConfirmEmailAsync(
        Guid userId,
        string token,
        string password,
        CancellationToken cancellationToken = default
    );

    /// <summary>Người dùng đã liên kết đăng nhập ngoài này, hoặc <c>null</c>.</summary>
    Task<UserAccount?> FindByLoginAsync(
        string provider,
        string providerKey,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Tạo tài khoản từ đăng nhập ngoài: email đã xác nhận, không mật khẩu, gán vai trò và liên kết login.
    /// Lỗi: <see cref="AuthErrors.EmailTaken"/> (vd. hai request song song).
    /// </summary>
    Task<Result<UserAccount>> CreateExternalUserAsync(
        NewExternalUserAccount user,
        CancellationToken cancellationToken = default
    );

    /// <summary>Liên kết đăng nhập ngoài vào tài khoản. Lỗi: <see cref="AuthErrors.ExternalLoginConflict"/>.</summary>
    Task<Result> AddLoginAsync(
        Guid userId,
        ExternalLogin login,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Đánh dấu email đã xác nhận (do nhà cung cấp ngoài đã xác minh), XOÁ mật khẩu hiện có và đổi security stamp.
    /// Chỉ dùng cho tài khoản chưa xác nhận email — xem lý do ở use case đăng nhập Google.
    /// </summary>
    Task<UserAccount> ConfirmEmailAndRemovePasswordAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    /// <summary>Sinh token đặt lại mật khẩu, đã mã hoá Base64Url. <c>null</c> nếu không có người dùng.</summary>
    Task<string?> GeneratePasswordResetTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Admin khoá tài khoản vô thời hạn (tới khi <see cref="UnlockAsync"/>) và đổi security stamp. Khoá này không bị
    /// gỡ bởi "đặt lại mật khẩu". Không có người dùng → <see cref="InvalidOperationException"/>.
    /// </summary>
    Task LockUntilUnlockedAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Bỏ khoá (do admin hoặc do nhập sai mật khẩu) và xoá số lần đăng nhập sai.</summary>
    Task UnlockAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Đặt lại mật khẩu bằng token Base64Url: đổi mật khẩu + security stamp, xoá số lần sai, bỏ khoá do nhập sai
    /// (khoá của admin giữ nguyên) và đánh dấu email đã xác nhận (người dùng vừa chứng minh sở hữu hộp thư).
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
