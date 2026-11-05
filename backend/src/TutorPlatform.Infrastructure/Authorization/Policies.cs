using TutorPlatform.Domain.Users;

namespace TutorPlatform.Infrastructure.Authorization;

/// <summary>Tên policy phân quyền theo vai trò (claim <c>role</c> trong JWT).</summary>
public static class Policies
{
    public const string Student = Roles.Student;
    public const string Tutor = Roles.Tutor;
    public const string Admin = Roles.Admin;

    /// <summary>Người dùng có ví (học viên hoặc gia sư): xem ví, lịch sử giao dịch, rút tiền.</summary>
    public const string WalletUser = "WalletUser";
}
