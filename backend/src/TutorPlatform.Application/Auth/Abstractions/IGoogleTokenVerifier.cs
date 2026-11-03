namespace TutorPlatform.Application.Auth.Abstractions;

/// <summary>Thông tin người dùng lấy từ Google ID token đã xác thực chữ ký, issuer, audience và hạn.</summary>
/// <param name="Subject">Claim <c>sub</c>: id ổn định của tài khoản Google (email có thể đổi, sub thì không).</param>
/// <param name="Email">Claim <c>email</c>.</param>
/// <param name="EmailVerified">Claim <c>email_verified</c>: Google đã xác minh người dùng sở hữu email.</param>
/// <param name="Name">Claim <c>name</c> (có thể không có).</param>
public sealed record GoogleUserInfo(string Subject, string Email, bool EmailVerified, string? Name);

/// <summary>Xác thực Google ID token gửi từ web/mobile (cài ở Infrastructure bằng <c>Google.Apis.Auth</c>).</summary>
public interface IGoogleTokenVerifier
{
    /// <summary>Đăng nhập Google chỉ bật khi đã cấu hình ít nhất một client id (<c>Auth:Google:ClientIds</c>).</summary>
    bool IsEnabled { get; }

    /// <summary>Thông tin người dùng nếu token hợp lệ; <c>null</c> nếu token sai/hết hạn/sai audience hoặc chưa bật.</summary>
    Task<GoogleUserInfo?> VerifyAsync(
        string idToken,
        CancellationToken cancellationToken = default
    );
}
