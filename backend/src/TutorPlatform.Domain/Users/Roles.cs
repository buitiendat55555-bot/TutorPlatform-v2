namespace TutorPlatform.Domain.Users;

/// <summary>Tên vai trò (khớp bảng roles của Identity và claim <c>role</c> trong JWT).</summary>
public static class Roles
{
    public const string Student = "Student";
    public const string Tutor = "Tutor";
    public const string Admin = "Admin";

    public static IReadOnlyList<string> All { get; } = [Student, Tutor, Admin];

    /// <summary>Vai trò người dùng được tự chọn khi đăng ký; <see cref="Admin"/> chỉ tạo bằng seed.</summary>
    public static IReadOnlyList<string> SelfRegistrable { get; } = [Student, Tutor];
}
