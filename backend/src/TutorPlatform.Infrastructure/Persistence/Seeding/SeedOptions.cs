namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Cấu hình seed (mục <c>Seed</c>). Mật khẩu để trống trong <c>appsettings.json</c>; đặt bằng
/// <c>dotnet user-secrets</c> hoặc biến môi trường <c>Seed__AdminPassword</c>, <c>Seed__DemoPassword</c>.
/// </summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";
    public const string DefaultAdminEmail = "admin@tutorplatform.local";

    /// <summary>Seed vai trò + danh mục môn/cấp học (idempotent). Mặc định bật, kể cả production.</summary>
    public bool ReferenceData { get; set; } = true;

    /// <summary>Seed tài khoản demo (admin, học viên, gia sư). Mặc định tắt; bật ở profile <c>http</c>.</summary>
    public bool Demo { get; set; }

    public string AdminEmail { get; set; } = DefaultAdminEmail;

    /// <summary>Bắt buộc để tạo admin demo; trống → bỏ qua admin (không có mật khẩu mặc định).</summary>
    public string? AdminPassword { get; set; }

    /// <summary>Mật khẩu chung của học viên/gia sư demo; trống → bỏ qua phần này.</summary>
    public string? DemoPassword { get; set; }

    /// <summary>
    /// Ghi đè "bắt đầu sau bao nhiêu phút" của buổi 1-1 "sắp diễn ra" và lớp nhóm demo (mặc định 60). Dùng cho
    /// <c>demo-local.sh --start-in &lt;phút&gt;</c> khi thử thật: lớp nhóm bắt đầu đúng sau ngần ấy phút (làm tròn lên phút);
    /// buổi 1-1 vẫn theo quy tắc đặt lịch bội 30 phút nên bắt đầu ở mốc :00/:30 đầu tiên không sớm hơn ngần ấy phút.
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(1, 1440)]
    public int? SoonStartInMinutes { get; set; }
}
