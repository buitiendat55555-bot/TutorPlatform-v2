using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Tạo 3 vai trò (Student, Tutor, Admin) nếu chưa có — idempotent, chạy lúc khởi động sau migrate. Đăng ký cần vai
/// trò tồn tại. Seed dữ liệu demo đầy đủ (admin, gia sư mẫu...) là Task 9.
/// </summary>
public static class RoleSeeder
{
    public static async Task SeedRolesAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();

        foreach (var role in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new AppRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không tạo được vai trò '{role}': "
                        + string.Join("; ", result.Errors.Select(e => e.Code))
                );
            }
        }
    }
}
