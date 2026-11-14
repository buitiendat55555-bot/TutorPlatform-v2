using Microsoft.AspNetCore.Identity;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>Tài khoản người dùng (ASP.NET Identity), bảng <c>users</c>. Thời điểm tạo/sửa gán khi lưu.</summary>
public class AppUser : IdentityUser<Guid>, IAuditable
{
    public const int FullNameMaxLength = 200;

    public AppUser()
    {
        Id = Guid.CreateVersion7();
        SecurityStamp = Guid.NewGuid().ToString();
    }

    public string FullName { get; set; } = string.Empty;

    public const int AvatarKeyMaxLength = 200;

    /// <summary>Khoá file ảnh đại diện trong <c>IFileStorage</c> (<c>null</c> = chưa có ảnh).</summary>
    public string? AvatarKey { get; set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }
}
