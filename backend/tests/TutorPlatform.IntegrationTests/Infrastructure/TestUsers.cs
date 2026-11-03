using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Tạo tài khoản thẳng bằng <see cref="UserManager{TUser}"/> trong scope của host test (không qua API) — dùng cho
/// tài khoản Admin (không có endpoint production nào tạo được Admin) và dữ liệu nền của test danh sách.
/// </summary>
public static class TestUsers
{
    public static async Task<Guid> CreateUserAsync(
        this ApiFactory factory,
        string email,
        string role,
        string fullName = "Người dùng test",
        string password = AuthApi.DefaultPassword,
        bool emailConfirmed = true
    )
    {
        ArgumentNullException.ThrowIfNull(factory);

        await using var scope = factory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = emailConfirmed,
        };

        var created = await users.CreateAsync(user, password);
        created.Succeeded.ShouldBeTrue(string.Join("; ", created.Errors.Select(e => e.Code)));
        (await users.AddToRoleAsync(user, role)).Succeeded.ShouldBeTrue();
        return user.Id;
    }

    /// <summary>Tạo Admin đã xác nhận email rồi đăng nhập qua API; trả access token.</summary>
    public static async Task<string> CreateAdminAndLoginAsync(
        this ApiFactory factory,
        AuthApi api,
        string email = "admin@example.com"
    )
    {
        ArgumentNullException.ThrowIfNull(api);

        await factory.CreateUserAsync(email, "Admin", "Quản trị viên");
        using var login = await api.LoginAsync(email);
        login.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
        using var json = await AuthApi.ReadJsonAsync(login);
        return json.RootElement.GetProperty("accessToken").GetString()!;
    }
}
