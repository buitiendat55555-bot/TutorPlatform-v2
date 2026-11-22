namespace TutorPlatform.Application.Auth.Abstractions;

/// <summary>Thông tin tài khoản người dùng mà use case cần (không lộ kiểu Identity ra Application).</summary>
/// <param name="IsLockedOut">Đang bị khoá vì bất kỳ lý do nào (nhập sai mật khẩu hoặc admin khoá).</param>
/// <param name="IsLockedByAdmin">
/// Bị admin khoá (vô thời hạn). Khoá tạm do nhập sai mật khẩu thì <c>false</c>: ai biết email cũng gây ra được, nên chỉ
/// chặn đăng nhập bằng mật khẩu, không chặn Google hay phiên đang có.
/// </param>
/// <param name="SecurityStamp">
/// Security stamp của Identity (bí mật, không bao giờ ra khỏi server). Chỉ để tạo claim "dấu vân tay" không đảo ngược
/// cho access token; <c>null</c> → token không có claim (xem ADR 0017).
/// </param>
public sealed record UserAccount(
    Guid Id,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    bool EmailConfirmed,
    bool IsLockedOut,
    DateTimeOffset CreatedAt,
    bool IsLockedByAdmin = false,
    string? SecurityStamp = null
);

/// <summary>Dữ liệu tạo tài khoản mới (mật khẩu thô chỉ đi qua đây để Identity băm).</summary>
public sealed record NewUserAccount(string Email, string Password, string FullName, string Role);

/// <summary>Đăng nhập ngoài (bảng <c>user_logins</c>): nhà cung cấp + khoá của người dùng ở nhà cung cấp đó.</summary>
public sealed record ExternalLogin(string Provider, string ProviderKey, string DisplayName)
{
    public const string GoogleProvider = "Google";

    public static ExternalLogin Google(string subject) =>
        new(GoogleProvider, subject, GoogleProvider);
}

/// <summary>Tài khoản tạo từ đăng nhập ngoài: email đã được nhà cung cấp xác minh, không có mật khẩu.</summary>
public sealed record NewExternalUserAccount(
    string Email,
    string FullName,
    string Role,
    ExternalLogin Login
);

public enum PasswordCheckStatus
{
    Success,

    /// <summary>Email không tồn tại hoặc sai mật khẩu (không phân biệt để không lộ email).</summary>
    InvalidCredentials,

    /// <summary>Tài khoản đang bị khoá do nhập sai quá nhiều lần.</summary>
    LockedOut,
}

/// <summary>Kết quả kiểm tra mật khẩu; <see cref="User"/> chỉ có khi <see cref="PasswordCheckStatus.Success"/>.</summary>
public sealed record PasswordCheckResult(PasswordCheckStatus Status, UserAccount? User)
{
    public static PasswordCheckResult Invalid { get; } =
        new(PasswordCheckStatus.InvalidCredentials, null);

    public static PasswordCheckResult LockedOut { get; } = new(PasswordCheckStatus.LockedOut, null);

    public static PasswordCheckResult Success(UserAccount user) =>
        new(PasswordCheckStatus.Success, user);
}
