using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Tạo tài khoản Admin đầu tiên, ĐỘC LẬP với <c>Seed:Demo</c> (production đặt <c>Seed:Demo=false</c> nhưng vẫn cần
/// một admin). Chỉ chạy khi cả <c>Seed:AdminEmail</c> và <c>Seed:AdminPassword</c> có giá trị. Idempotent theo email:
/// tài khoản đã có thì giữ nguyên (không đổi mật khẩu, không cấp thêm vai trò Admin cho tài khoản người khác đã đăng
/// ký). Không bao giờ ghi mật khẩu vào log. Phải chạy SAU <see cref="ReferenceDataSeeder"/> (cần vai trò Admin).
/// </summary>
public sealed partial class AdminBootstrapSeeder(
    UserManager<AppUser> userManager,
    IOptions<SeedOptions> options,
    ILogger<AdminBootstrapSeeder> logger
)
{
    public async Task SeedAsync()
    {
        var settings = options.Value;
        if (
            string.IsNullOrWhiteSpace(settings.AdminEmail)
            || string.IsNullOrWhiteSpace(settings.AdminPassword)
        )
        {
            return;
        }

        var email = settings.AdminEmail.Trim();
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, Roles.Admin))
            {
                LogRoleMismatch(email);
            }

            return;
        }

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FullName = SeedData.AdminFullName,
            EmailConfirmed = true,
        };

        var created = await userManager.CreateAsync(user, settings.AdminPassword);
        if (created.Succeeded)
        {
            created = await userManager.AddToRoleAsync(user, Roles.Admin);
        }

        if (!created.Succeeded)
        {
            // Chỉ ghi mã lỗi Identity (vd. PasswordTooShort), không ghi mật khẩu.
            throw new InvalidOperationException(
                $"Không tạo được admin {email}: "
                    + string.Join("; ", created.Errors.Select(e => e.Code))
                    + ". Kiểm tra Seed:AdminPassword có đạt chính sách mật khẩu."
            );
        }

        LogCreated(email);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Bootstrap admin: đã tạo tài khoản {Email}."
    )]
    private partial void LogCreated(string email);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Bootstrap admin: email {Email} đã thuộc tài khoản không phải Admin nên bỏ qua, không đổi vai trò."
    )]
    private partial void LogRoleMismatch(string email);
}
