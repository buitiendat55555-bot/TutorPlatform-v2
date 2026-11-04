using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Tài khoản demo (chỉ khi <c>Seed:Demo=true</c>): 1 admin, học viên và gia sư mẫu trong <see cref="SeedData"/>, tất
/// cả đã xác nhận email. Idempotent theo email; tài khoản đã có thì chỉ bổ sung hồ sơ còn thiếu, không đổi mật khẩu
/// hay vai trò (email trùng nhưng khác vai trò → bỏ qua, tránh cấp quyền Admin cho tài khoản người khác đã đăng ký).
/// Thiếu mật khẩu → cảnh báo và bỏ qua phần tương ứng. Không bao giờ ghi mật khẩu vào log.
/// </summary>
public sealed partial class DemoSeeder(
    AppDbContext db,
    UserManager<AppUser> userManager,
    IOptions<SeedOptions> options,
    ILogger<DemoSeeder> logger
)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.AdminPassword))
        {
            LogMissingPassword("Seed:AdminPassword", "admin demo");
        }
        else
        {
            await EnsureUserAsync(
                settings.AdminEmail,
                SeedData.AdminFullName,
                Roles.Admin,
                settings.AdminPassword
            );
        }

        if (string.IsNullOrWhiteSpace(settings.DemoPassword))
        {
            LogMissingPassword("Seed:DemoPassword", "học viên và gia sư demo");
            return;
        }

        var subjects = await db.Subjects.ToDictionaryAsync(
            s => s.Slug,
            s => s.Id,
            cancellationToken
        );
        var grades = await db.GradeLevels.ToDictionaryAsync(
            g => g.Slug,
            g => g.Id,
            cancellationToken
        );

        var students = 0;
        foreach (var seed in SeedData.Students)
        {
            var user = await EnsureUserAsync(
                seed.Email,
                seed.FullName,
                Roles.Student,
                settings.DemoPassword
            );
            if (
                user is not null
                && !await db.StudentProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken)
            )
            {
                db.StudentProfiles.Add(StudentProfile.Create(user.Id));
                students++;
            }
        }

        var tutors = 0;
        foreach (var seed in SeedData.Tutors)
        {
            var user = await EnsureUserAsync(
                seed.Email,
                seed.FullName,
                Roles.Tutor,
                settings.DemoPassword
            );
            if (
                user is null
                || await db.TutorProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken)
            )
            {
                continue;
            }

            db.TutorProfiles.Add(CreateTutorProfile(user.Id, seed, subjects, grades));
            tutors++;
        }

        await db.SaveChangesAsync(cancellationToken);
        LogSeeded(students, tutors);
    }

    private static TutorProfile CreateTutorProfile(
        Guid userId,
        DemoTutorSeed seed,
        Dictionary<string, Guid> subjects,
        Dictionary<string, Guid> grades
    )
    {
        var profile = TutorProfile.Create(
            userId,
            seed.HourlyRate,
            seed.TeachingMode,
            seed.Bio,
            seed.YearsOfExperience,
            seed.Area
        );

        foreach (var teaching in seed.Teaches)
        {
            if (
                !subjects.TryGetValue(teaching.SubjectSlug, out var subjectId)
                || !grades.TryGetValue(teaching.GradeLevelSlug, out var gradeId)
            )
            {
                throw new InvalidOperationException(
                    $"Thiếu môn \"{teaching.SubjectSlug}\" hoặc cấp học \"{teaching.GradeLevelSlug}\" cho dữ liệu "
                        + "demo. Bật Seed:ReferenceData để seed danh mục trước."
                );
            }

            profile.AddSubject(subjectId, gradeId);
        }

        if (seed.Approved)
        {
            profile.Approve();
        }

        return profile;
    }

    /// <summary>Tài khoản theo email (tạo mới nếu chưa có); <c>null</c> nếu email đã thuộc tài khoản khác vai trò.</summary>
    private async Task<AppUser?> EnsureUserAsync(
        string email,
        string fullName,
        string role,
        string password
    )
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (await userManager.IsInRoleAsync(existing, role))
            {
                return existing;
            }

            LogRoleMismatch(email, role);
            return null;
        }

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
        };

        // Chỉ ghi mã lỗi Identity (vd. PasswordTooShort), không ghi mật khẩu.
        EnsureSucceeded(await userManager.CreateAsync(user, password), email);
        EnsureSucceeded(await userManager.AddToRoleAsync(user, role), email);
        LogUserCreated(email, role);
        return user;
    }

    private static void EnsureSucceeded(IdentityResult result, string email)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Không tạo được tài khoản seed {email}: "
                    + string.Join("; ", result.Errors.Select(e => e.Code))
                    + ". Kiểm tra mật khẩu seed có đạt chính sách (>= 8 ký tự, có chữ và số)."
            );
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Seed demo: chưa đặt {Setting} nên bỏ qua {Part}. Đặt bằng dotnet user-secrets (không có mật khẩu mặc định)."
    )]
    private partial void LogMissingPassword(string setting, string part);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Seed demo: email {Email} đã thuộc tài khoản không có vai trò {Role} nên bỏ qua, không đổi vai trò."
    )]
    private partial void LogRoleMismatch(string email, string role);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: tạo tài khoản {Email} ({Role})."
    )]
    private partial void LogUserCreated(string email, string role);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: thêm {Students} hồ sơ học viên, {Tutors} hồ sơ gia sư."
    )]
    private partial void LogSeeded(int students, int tutors);
}
