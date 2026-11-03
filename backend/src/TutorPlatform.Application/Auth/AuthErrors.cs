using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth;

/// <summary>Lỗi nghiệp vụ của xác thực. <c>code</c> ổn định cho client; mô tả tiếng Việt mặc định.</summary>
public static class AuthErrors
{
    public static Error EmailTaken { get; } =
        Error.Conflict(
            "auth.email_taken",
            "Email này đã được đăng ký. Nếu đây là email của bạn, hãy dùng chức năng \"Quên mật khẩu\" để lấy "
                + "lại quyền truy cập."
        );

    public static Error InvalidToken { get; } =
        Error.Validation("auth.invalid_token", "Liên kết không hợp lệ hoặc đã hết hạn.");

    /// <summary>Dùng chung cho sai email và sai mật khẩu để không lộ email nào đã đăng ký.</summary>
    public static Error InvalidCredentials { get; } =
        Error.Unauthorized("auth.invalid_credentials", "Email hoặc mật khẩu không đúng.");

    public static Error LockedOut { get; } =
        Error.Forbidden(
            "auth.locked_out",
            "Tài khoản đang bị khoá (do đăng nhập sai nhiều lần hoặc bởi quản trị viên). Vui lòng thử lại sau "
                + "hoặc liên hệ quản trị viên."
        );

    public static Error EmailNotConfirmed { get; } =
        Error.Forbidden(
            "auth.email_not_confirmed",
            "Email chưa được xác nhận. Vui lòng kiểm tra hộp thư hoặc yêu cầu gửi lại email xác nhận."
        );

    public static Error InvalidRefreshToken { get; } =
        Error.Unauthorized(
            "auth.invalid_refresh_token",
            "Phiên đăng nhập không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập lại."
        );

    /// <summary>
    /// Chưa cấu hình <c>Auth:Google:ClientIds</c>. Chọn 404 (không phải 501): đây là trạng thái cấu hình bình thường
    /// của một bản triển khai, không phải lỗi máy chủ — 5xx sẽ bị giám sát (Sentry/Render) tính là sự cố và client
    /// có thể tự thử lại; với 404 + <c>code</c> riêng, client chỉ cần ẩn nút "Đăng nhập bằng Google".
    /// </summary>
    public static Error GoogleDisabled { get; } =
        Error.NotFound("auth.google_disabled", "Đăng nhập bằng Google chưa được bật.");

    /// <summary>Token sai/hết hạn/sai audience hoặc email chưa được Google xác minh (không phân biệt).</summary>
    public static Error InvalidGoogleToken { get; } =
        Error.Unauthorized(
            "auth.invalid_google_token",
            "Không xác thực được tài khoản Google. Vui lòng thử đăng nhập lại."
        );

    public static Error ExternalLoginConflict { get; } =
        Error.Conflict(
            "auth.external_login_conflict",
            "Tài khoản Google này đã được liên kết với một tài khoản khác."
        );

    public static Error Unauthenticated { get; } =
        Error.Unauthorized("auth.unauthenticated", "Bạn cần đăng nhập.");
}
