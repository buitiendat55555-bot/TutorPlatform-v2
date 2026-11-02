using Microsoft.AspNetCore.Identity;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>Vai trò (Student, Tutor, Admin — xem <c>Domain.Users.Roles</c>), bảng <c>roles</c>.</summary>
public class AppRole : IdentityRole<Guid>
{
    public AppRole()
    {
        Id = Guid.CreateVersion7();
    }

    public AppRole(string roleName)
        : this()
    {
        Name = roleName;
    }
}
