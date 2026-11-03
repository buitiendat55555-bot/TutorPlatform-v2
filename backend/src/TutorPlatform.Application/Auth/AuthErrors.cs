using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Auth;

/// <summary>Lỗi nghiệp vụ của xác thực. <c>code</c> ổn định cho client; mô tả tiếng Việt mặc định.</summary>
public static class AuthErrors
{
    public static Error EmailTaken { get; } =
        Error.Conflict("auth.email_taken", "Email này đã được đăng ký.");

    public static Error InvalidToken { get; } =
        Error.Validation("auth.invalid_token", "Liên kết xác nhận không hợp lệ hoặc đã hết hạn.");

    /// <summary>Dùng chung cho sai email và sai mật khẩu để không lộ email nào đã đăng ký.</summary>
    public static Error InvalidCredentials { get; } =
        Error.Unauthorized("auth.invalid_credentials", "Email hoặc mật khẩu không đúng.");

    public static Error LockedOut { get; } =
        Error.Forbidden(
            "auth.locked_out",
            "Tài khoản tạm thời bị khoá do đăng nhập sai nhiều lần. Vui lòng thử lại sau."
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

    public static Error Unauthenticated { get; } =
        Error.Unauthorized("auth.unauthenticated", "Bạn cần đăng nhập.");
}
