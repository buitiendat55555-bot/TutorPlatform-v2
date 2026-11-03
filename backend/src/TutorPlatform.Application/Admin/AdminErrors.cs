using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Admin;

/// <summary>Lỗi nghiệp vụ của module quản trị.</summary>
public static class AdminErrors
{
    public static Error UserNotFound { get; } =
        Error.NotFound("admin.user_not_found", "Không tìm thấy người dùng.");

    public static Error CannotLockSelf { get; } =
        Error.Validation("admin.cannot_lock_self", "Không thể tự khoá tài khoản của chính mình.");

    /// <summary>
    /// Admin không khoá được Admin khác: tránh một tài khoản quản trị bị chiếm khoá hết các quản trị viên còn lại
    /// (không còn ai mở khoá được qua API). Gỡ quyền/khoá Admin là thao tác vận hành trực tiếp trên CSDL.
    /// </summary>
    public static Error CannotLockAdmin { get; } =
        Error.Validation("admin.cannot_lock_admin", "Không thể khoá tài khoản quản trị viên khác.");
}
