using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Auth;

/// <summary>Lỗi nghiệp vụ của xác thực. <c>code</c> ổn định cho client; mô tả tiếng Việt lấy từ <c>Resources/Messages.resx</c>.</summary>
public static class AuthErrors
{
    public static Error EmailTaken { get; } =
        Error.Conflict("auth.email_taken", Messages.AuthEmailTaken);

    public static Error InvalidToken { get; } =
        Error.Validation("auth.invalid_token", Messages.AuthInvalidToken);

    /// <summary>Dùng chung cho sai email và sai mật khẩu để không lộ email nào đã đăng ký.</summary>
    public static Error InvalidCredentials { get; } =
        Error.Unauthorized("auth.invalid_credentials", Messages.AuthInvalidCredentials);

    public static Error LockedOut { get; } =
        Error.Forbidden("auth.locked_out", Messages.AuthLockedOut);

    public static Error EmailNotConfirmed { get; } =
        Error.Forbidden("auth.email_not_confirmed", Messages.AuthEmailNotConfirmed);

    public static Error InvalidRefreshToken { get; } =
        Error.Unauthorized("auth.invalid_refresh_token", Messages.AuthInvalidRefreshToken);

    /// <summary>
    /// Chưa cấu hình <c>Auth:Google:ClientIds</c>. Chọn 404 (không phải 501): đây là trạng thái cấu hình bình thường
    /// của một bản triển khai, không phải lỗi máy chủ — 5xx sẽ bị giám sát (Sentry/Render) tính là sự cố và client
    /// có thể tự thử lại; với 404 + <c>code</c> riêng, client chỉ cần ẩn nút "Đăng nhập bằng Google".
    /// </summary>
    public static Error GoogleDisabled { get; } =
        Error.NotFound("auth.google_disabled", Messages.AuthGoogleDisabled);

    /// <summary>Token sai/hết hạn/sai audience hoặc email chưa được Google xác minh (không phân biệt).</summary>
    public static Error InvalidGoogleToken { get; } =
        Error.Unauthorized("auth.invalid_google_token", Messages.AuthInvalidGoogleToken);

    public static Error ExternalLoginConflict { get; } =
        Error.Conflict("auth.external_login_conflict", Messages.AuthExternalLoginConflict);

    /// <summary>Yêu cầu dùng cookie refresh token từ nguồn không được phép (chống CSRF, ADR 0017).</summary>
    public static Error CookieRequestRejected { get; } =
        Error.Forbidden("auth.cookie_request_rejected", Messages.AuthCookieRequestRejected);

    public static Error Unauthenticated { get; } =
        Error.Unauthorized("auth.unauthenticated", Messages.AuthUnauthenticated);
}
