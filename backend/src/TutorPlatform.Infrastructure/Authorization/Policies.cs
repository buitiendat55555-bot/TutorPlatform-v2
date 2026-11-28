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

    /// <summary>Người dùng chat được (học viên hoặc gia sư) — admin không đọc chat (R1).</summary>
    public const string ChatUser = "ChatUser";

    /// <summary>Dùng trợ giảng AI (học viên hoặc gia sư) — admin không đọc nội dung học tập của người dùng.</summary>
    public const string AiUser = "AiUser";

    /// <summary>Xem bài tập của mình (học viên hoặc gia sư); admin không xem bài tập của người dùng.</summary>
    public const string AssignmentUser = "AssignmentUser";

    /// <summary>Xem/tham gia lớp học nhóm (học viên hoặc gia sư, Đợt 3).</summary>
    public const string GroupClassUser = "GroupClassUser";
}
