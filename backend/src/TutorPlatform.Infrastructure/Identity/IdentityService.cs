using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>Cài <see cref="IIdentityService"/> bằng ASP.NET Core Identity (<see cref="UserManager{TUser}"/>).</summary>
public sealed partial class IdentityService(
    UserManager<AppUser> userManager,
    IPasswordHasher<AppUser> passwordHasher,
    AppDbContext dbContext,
    ILogger<IdentityService> logger
) : IIdentityService
{
    /// <summary>Số lần thử lại khi ghi số lần sai bị xung đột concurrency stamp (nhiều request sai song song).</summary>
    public const int MaxConcurrencyRetries = 3;

    private const string PasswordField = "Password";
    private const string NewPasswordField = "NewPassword";
    private const string EmailField = "Email";

    /// <summary>
    /// Hash giả để khi email không tồn tại vẫn tốn thời gian băm như khi sai mật khẩu (giảm lộ email qua thời gian
    /// phản hồi).
    /// </summary>
    private static readonly Lazy<string> DummyPasswordHash = new(() =>
        new PasswordHasher<AppUser>().HashPassword(new AppUser(), Guid.NewGuid().ToString())
    );

    public async Task<Result<UserAccount>> CreateUserAsync(
        NewUserAccount user,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(user);

        var entity = new AppUser
        {
            UserName = user.Email,
            Email = user.Email,
            FullName = user.FullName,
        };

        IdentityResult created;
        try
        {
            created = await userManager.CreateAsync(entity, user.Password);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            // Hai request đăng ký cùng email song song: kiểm tra trùng của Identity đều qua, index unique chặn lại.
            return AuthErrors.EmailTaken;
        }

        if (!created.Succeeded)
        {
            return MapCreateErrors(created.Errors);
        }

        var roleAdded = await userManager.AddToRoleAsync(entity, user.Role);
        if (!roleAdded.Succeeded)
        {
            throw new InvalidOperationException(
                $"Không gán được vai trò '{user.Role}': "
                    + string.Join("; ", roleAdded.Errors.Select(e => e.Code))
            );
        }

        return await ToAccountAsync(entity);
    }

    public async Task<UserAccount?> FindByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is null ? null : await ToAccountAsync(user);
    }

    public async Task<UserAccount?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default
    )
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is null ? null : await ToAccountAsync(user);
    }

    public async Task<PasswordCheckResult> CheckPasswordAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            passwordHasher.VerifyHashedPassword(new AppUser(), DummyPasswordHash.Value, password);
            return PasswordCheckResult.Invalid;
        }

        // Đang khoá thì từ chối ngay, không kiểm tra mật khẩu: nếu kiểm tra, phản hồi khác nhau sẽ cho kẻ dò
        // mật khẩu biết mật khẩu đúng ngay cả khi tài khoản đang khoá.
        if (await userManager.IsLockedOutAsync(user))
        {
            return PasswordCheckResult.LockedOut;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await RecordAccessFailedAsync(user);
            return PasswordCheckResult.Invalid;
        }

        await ResetAccessFailedIfAnyAsync(user);
        return PasswordCheckResult.Success(await ToAccountAsync(user));
    }

    public async Task<string?> GenerateEmailConfirmationTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return null;
        }

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        return Base64Url.EncodeToString(Encoding.UTF8.GetBytes(token));
    }

    public async Task<Result> ConfirmEmailAsync(
        Guid userId,
        string token,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            passwordHasher.VerifyHashedPassword(new AppUser(), DummyPasswordHash.Value, password);
            return AuthErrors.InvalidToken;
        }

        // Tài khoản không mật khẩu (Google) đã xác nhận sẵn lúc tạo; không có gì để xác nhận bằng mật khẩu.
        if (!await userManager.HasPasswordAsync(user))
        {
            return AuthErrors.InvalidToken;
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return AuthErrors.LockedOut;
        }

        // Mật khẩu trước, token sau: sai mật khẩu luôn bị đếm (kể cả khi token cũng sai) → không dò mật khẩu được
        // qua endpoint này nhanh hơn qua đăng nhập. Sai mật khẩu và sai token trả cùng một lỗi.
        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await RecordAccessFailedAsync(user);
            return AuthErrors.InvalidToken;
        }

        if (!TryDecodeToken(token, out var decoded))
        {
            return AuthErrors.InvalidToken;
        }

        var result = await userManager.ConfirmEmailAsync(user, decoded);
        if (!result.Succeeded)
        {
            return AuthErrors.InvalidToken;
        }

        await ResetAccessFailedIfAnyAsync(user);
        return Result.Success();
    }

    public async Task<UserAccount?> FindByLoginAsync(
        string provider,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        var user = await userManager.FindByLoginAsync(provider, providerKey);
        return user is null ? null : await ToAccountAsync(user);
    }

    public async Task<Result<UserAccount>> CreateExternalUserAsync(
        NewExternalUserAccount user,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(user);

        // Không mật khẩu (password_hash NULL): chỉ đăng nhập qua nhà cung cấp, hoặc tự đặt qua "quên mật khẩu".
        var entity = new AppUser
        {
            UserName = user.Email,
            Email = user.Email,
            FullName = user.FullName,
            EmailConfirmed = true,
        };

        IdentityResult created;
        try
        {
            created = await userManager.CreateAsync(entity);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return AuthErrors.EmailTaken;
        }

        if (!created.Succeeded)
        {
            return MapCreateErrors(created.Errors);
        }

        var roleAdded = await userManager.AddToRoleAsync(entity, user.Role);
        if (!roleAdded.Succeeded)
        {
            throw new InvalidOperationException(
                $"Không gán được vai trò '{user.Role}': "
                    + string.Join("; ", roleAdded.Errors.Select(e => e.Code))
            );
        }

        var linked = await AddLoginAsync(entity, user.Login);
        return linked.IsSuccess ? await ToAccountAsync(entity) : linked.Error;
    }

    public async Task<Result> AddLoginAsync(
        Guid userId,
        ExternalLogin login,
        CancellationToken cancellationToken = default
    )
    {
        var user =
            await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException($"Không có người dùng {userId}.");
        return await AddLoginAsync(user, login);
    }

    public async Task<UserAccount> ConfirmEmailAndRemovePasswordAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var user =
            await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException($"Không có người dùng {userId}.");

        user.EmailConfirmed = true;

        // RemovePasswordAsync / UpdateSecurityStampAsync đều đổi security stamp rồi lưu (kèm EmailConfirmed):
        // token xác nhận/đặt lại mật khẩu phát trước đó hết hiệu lực.
        var updated = await userManager.HasPasswordAsync(user)
            ? await userManager.RemovePasswordAsync(user)
            : await userManager.UpdateSecurityStampAsync(user);
        if (!updated.Succeeded)
        {
            throw new InvalidOperationException(
                "Không cập nhật được tài khoản: "
                    + string.Join("; ", updated.Errors.Select(e => e.Code))
            );
        }

        return await ToAccountAsync(user);
    }

    public async Task<string?> GeneratePasswordResetTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return null;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        return Base64Url.EncodeToString(Encoding.UTF8.GetBytes(token));
    }

    public async Task<Result> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default
    )
    {
        // Không có người dùng và token sai trả cùng một lỗi: không dò được userId nào tồn tại.
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || !TryDecodeToken(token, out var decoded))
        {
            return AuthErrors.InvalidToken;
        }

        // Identity kiểm tra token (gắn với security stamp → token đã dùng hết hiệu lực vì stamp đổi sau lần đặt
        // lại đầu), kiểm tra chính sách mật khẩu, rồi đổi hash + security stamp.
        var reset = await userManager.ResetPasswordAsync(user, decoded, newPassword);
        if (!reset.Succeeded)
        {
            return reset.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))
                ? AuthErrors.InvalidToken
                : MapCreateErrors(reset.Errors, NewPasswordField);
        }

        // Người dùng vừa chứng minh sở hữu hộp thư (token chỉ gửi tới hộp thư) và thay mật khẩu bằng mật khẩu của
        // chính mình → email coi như đã xác nhận. Đây là đường lấy lại tài khoản bị người khác đăng ký trước.
        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            EnsureSucceeded(await userManager.UpdateAsync(user));
        }

        // Mở khoá do nhập sai mật khẩu. Khoá của admin thì giữ nguyên — nếu không, người bị khoá chỉ cần "quên mật
        // khẩu" là tự mở được.
        await userManager.ResetAccessFailedCountAsync(user);
        if (
            await userManager.GetLockoutEndDateAsync(user) is { } lockoutEnd
            && !IsAdminLock(lockoutEnd)
        )
        {
            await userManager.SetLockoutEndDateAsync(user, null);
        }

        return Result.Success();
    }

    public async Task LockUntilUnlockedAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var user = await FindRequiredAsync(userId);

        // SetLockoutEndDate chỉ hoạt động khi LockoutEnabled; bật trước cho chắc (tài khoản cũ có thể đã tắt).
        EnsureSucceeded(await userManager.SetLockoutEnabledAsync(user, true));
        EnsureSucceeded(await userManager.SetLockoutEndDateAsync(user, AdminLockoutEnd));
        EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));
    }

    public async Task UnlockAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await FindRequiredAsync(userId);

        EnsureSucceeded(await userManager.SetLockoutEndDateAsync(user, null));
        EnsureSucceeded(await userManager.ResetAccessFailedCountAsync(user));
    }

    /// <summary>Hạn khoá admin đặt: vô thời hạn (Npgsql lưu <see cref="DateTimeOffset.MaxValue"/> thành <c>infinity</c>).</summary>
    public static readonly DateTimeOffset AdminLockoutEnd = DateTimeOffset.MaxValue;

    /// <summary>
    /// Khoá do admin đặt (so theo năm thay vì bằng tuyệt đối để không phụ thuộc độ chính xác micro giây khi đọc lại
    /// từ CSDL). Khoá do nhập sai chỉ kéo dài 15 phút nên không thể nhầm.
    /// </summary>
    public static bool IsAdminLock(DateTimeOffset lockoutEnd) =>
        lockoutEnd.Year >= AdminLockoutEnd.Year;

    /// <summary>
    /// Tăng số lần sai; đến ngưỡng (5) Identity đặt lockout_end = now + 15 phút. Nhiều request sai song song cùng sửa
    /// một dòng → UserStore trả <c>ConcurrencyFailure</c> (concurrency stamp đã đổi); nếu bỏ qua, lần sai bị mất và kẻ
    /// dò mật khẩu song song không bao giờ bị khoá. Vì vậy tải lại người dùng và thử lại (tối đa
    /// <see cref="MaxConcurrencyRetries"/> lần, chờ ngẫu nhiên ngắn để các request lệch nhau).
    /// </summary>
    private async Task RecordAccessFailedAsync(AppUser user)
    {
        for (var attempt = 0; ; attempt++)
        {
            var result = await userManager.AccessFailedAsync(user);
            if (result.Succeeded)
            {
                return;
            }

            var concurrency = result.Errors.Any(e =>
                e.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)
            );
            if (!concurrency)
            {
                EnsureSucceeded(result);
            }

            if (attempt >= MaxConcurrencyRetries)
            {
                LogAccessFailedLost(logger, user.Id);
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(RandomNumberGenerator.GetInt32(5, 50)));
            await dbContext.Entry(user).ReloadAsync();
            if (await userManager.IsLockedOutAsync(user))
            {
                // Request song song khác đã đẩy tới ngưỡng và khoá: không cần đếm thêm.
                return;
            }
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không ghi được lần đăng nhập sai cho người dùng {UserId} sau nhiều lần xung đột"
    )]
    private static partial void LogAccessFailedLost(ILogger logger, Guid userId);

    private async Task ResetAccessFailedIfAnyAsync(AppUser user)
    {
        if (await userManager.GetAccessFailedCountAsync(user) > 0)
        {
            await userManager.ResetAccessFailedCountAsync(user);
        }
    }

    private async Task<AppUser> FindRequiredAsync(Guid userId) =>
        await userManager.FindByIdAsync(userId.ToString())
        ?? throw new InvalidOperationException($"Không có người dùng {userId}.");

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Không cập nhật được tài khoản: "
                    + string.Join("; ", result.Errors.Select(e => e.Code))
            );
        }
    }

    private async Task<Result> AddLoginAsync(AppUser user, ExternalLogin login)
    {
        ArgumentNullException.ThrowIfNull(login);

        IdentityResult added;
        try
        {
            added = await userManager.AddLoginAsync(
                user,
                new UserLoginInfo(login.Provider, login.ProviderKey, login.DisplayName)
            );
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Hai request song song cùng liên kết một login: khoá chính (provider, key) chặn lại.
            return AuthErrors.ExternalLoginConflict;
        }

        return added.Succeeded ? Result.Success() : AuthErrors.ExternalLoginConflict;
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static bool TryDecodeToken(string token, out string decoded)
    {
        decoded = string.Empty;
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        try
        {
            decoded = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(token));
            return decoded.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static Error MapCreateErrors(
        IEnumerable<IdentityError> errors,
        string passwordField = PasswordField
    )
    {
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

        var fields = list.GroupBy(e =>
                e.Code.StartsWith("Password", StringComparison.Ordinal) ? passwordField
                : e.Code.Contains("Email", StringComparison.Ordinal)
                || e.Code.Contains("UserName", StringComparison.Ordinal)
                    ? EmailField
                : string.Empty
            )
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.Description).ToArray(),
                StringComparer.Ordinal
            );
        return Error.Validation(fields);
    }

    private async Task<UserAccount> ToAccountAsync(AppUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var lockedOut = await userManager.IsLockedOutAsync(user);
        return new UserAccount(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            roles.Order(StringComparer.Ordinal).ToList(),
            user.EmailConfirmed,
            lockedOut,
            user.CreatedAt,
            IsLockedByAdmin: lockedOut && user.LockoutEnd is { } end && IsAdminLock(end)
        );
    }
}
