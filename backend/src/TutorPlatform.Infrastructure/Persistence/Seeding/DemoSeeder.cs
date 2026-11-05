using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Reviews;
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
    TimeProvider timeProvider,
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

        await SeedBookingDataAsync(cancellationToken);
    }

    /// <summary>
    /// Phần giai đoạn 2 (qua Domain API, thời gian tương đối theo <see cref="TimeProvider"/>):
    /// <list type="number">
    /// <item>Gia sư demo chưa có lịch rảnh/video giới thiệu thì bổ sung (nâng cấp được CSDL seed từ giai đoạn 1).</item>
    /// <item>Lịch đặt mẫu (<see cref="SeedData.Bookings"/>) chỉ tạo khi giữa học viên và gia sư demo chưa có lịch nào.</item>
    /// <item>Điểm đánh giá của gia sư demo luôn tính lại từ bảng đánh giá (D8) — nhất quán kể cả khi lần chạy trước dừng
    /// giữa chừng.</item>
    /// </list>
    /// </summary>
    private async Task SeedBookingDataAsync(CancellationToken cancellationToken)
    {
        var emails = SeedData
            .Tutors.Select(t => t.Email)
            .Concat(SeedData.Students.Select(s => s.Email))
            .ToList();
        var userIds = await db
            .Users.Where(u => u.Email != null && emails.Contains(u.Email))
            .ToDictionaryAsync(u => u.Email!, u => u.Id, cancellationToken);

        var tutorUserIds = SeedData
            .Tutors.Where(t => userIds.ContainsKey(t.Email))
            .Select(t => userIds[t.Email])
            .ToList();
        var tutors = await db
            .TutorProfiles.Include(t => t.Subjects)
            .Include(t => t.Availability)
            .Where(t => tutorUserIds.Contains(t.UserId))
            .ToDictionaryAsync(t => t.UserId, cancellationToken);
        if (tutors.Count == 0)
        {
            return;
        }

        foreach (var seed in SeedData.Tutors)
        {
            if (
                !userIds.TryGetValue(seed.Email, out var userId)
                || !tutors.TryGetValue(userId, out var profile)
            )
            {
                continue;
            }

            if (profile.Availability.Count == 0)
            {
                profile.ReplaceAvailability(seed.Availability.Select(a => (a.Day, a.Start, a.End)));
            }

            if (profile.IntroVideoUrl is null && seed.IntroVideoUrl is not null)
            {
                profile.SetIntroVideo(seed.IntroVideoUrl);
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var studentUserIds = await db
            .StudentProfiles.Where(p => userIds.Values.Contains(p.UserId))
            .Select(p => p.UserId)
            .ToListAsync(cancellationToken);
        var tutorProfileIds = tutors.Values.Select(t => t.Id).ToList();
        var hasBookings = await db.Bookings.AnyAsync(
            b => studentUserIds.Contains(b.StudentId) && tutorProfileIds.Contains(b.TutorProfileId),
            cancellationToken
        );
        if (!hasBookings && studentUserIds.Count > 0)
        {
            await CreateBookingsAsync(userIds, studentUserIds, tutors, cancellationToken);
        }

        await RecalculateRatingsAsync(tutors.Values, cancellationToken);
    }

    private async Task CreateBookingsAsync(
        Dictionary<string, Guid> userIds,
        List<Guid> studentUserIds,
        Dictionary<Guid, TutorProfile> tutors,
        CancellationToken cancellationToken
    )
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(BookingPolicy.TimeZoneId);
        var now = timeProvider.GetUtcNow();
        var today = TimeZoneInfo.ConvertTime(now, timeZone).Date;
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

        var created = 0;
        var reviews = 0;
        foreach (var seed in SeedData.Bookings)
        {
            if (
                !userIds.TryGetValue(seed.StudentEmail, out var studentId)
                || !studentUserIds.Contains(studentId)
                || !userIds.TryGetValue(seed.TutorEmail, out var tutorUserId)
                || !tutors.TryGetValue(tutorUserId, out var tutor)
                || tutor.Status != TutorStatus.Approved
            )
            {
                continue;
            }

            var firstStart = FirstSlotStart(
                tutor,
                today.AddDays(seed.StartDayOffset),
                seed.DurationMinutes,
                timeZone
            );
            // Lịch trong quá khứ: "đặt" 3 ngày trước buổi đầu để qua được quy tắc đặt trước (D3).
            var bookedAt =
                seed.Outcome == DemoBookingOutcome.Completed ? firstStart.AddDays(-3) : now;
            var booking = Booking.Create(
                studentId,
                tutor,
                subjects[seed.Teaching.SubjectSlug],
                grades[seed.Teaching.GradeLevelSlug],
                seed.Mode,
                firstStart,
                seed.DurationMinutes,
                seed.Weeks,
                bookedAt,
                timeZone
            );

            // Từ GD3 lịch phải trả trước khi gia sư xác nhận (P1): mọi lịch mẫu coi như đã trả lúc đặt.
            // TODO(GD3 Task 7): ghi sổ Deposit/giải ngân nhất quán qua ILedgerService để integrity ok sau seed.
            booking.MarkPaid(bookedAt);
            if (seed.Outcome != DemoBookingOutcome.Pending)
            {
                booking.Confirm(bookedAt);
            }

            if (seed.Outcome == DemoBookingOutcome.Completed)
            {
                foreach (var session in booking.Sessions.ToList())
                {
                    booking.CompleteSession(session.Id, session.EndsAt.AddMinutes(30));
                }
            }

            db.Bookings.Add(booking);
            created++;

            if (seed.Outcome == DemoBookingOutcome.Completed && seed.Rating is { } rating)
            {
                db.Reviews.Add(Review.Create(booking, studentId, rating, seed.Comment));
                reviews++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        LogBookingsSeeded(created, reviews);
    }

    /// <summary>Điểm trung bình + số đánh giá tính lại bằng aggregate trên bảng đánh giá (như handler đánh giá — D8).</summary>
    private async Task RecalculateRatingsAsync(
        IEnumerable<TutorProfile> tutors,
        CancellationToken cancellationToken
    )
    {
        var list = tutors.ToList();
        var ids = list.Select(t => t.Id).ToList();
        var stats = await db
            .Reviews.Where(r => ids.Contains(r.TutorProfileId))
            .GroupBy(r => r.TutorProfileId)
            .Select(g => new
            {
                TutorProfileId = g.Key,
                Count = g.Count(),
                Average = g.Average(r => (decimal)r.Rating),
            })
            .ToDictionaryAsync(s => s.TutorProfileId, cancellationToken);

        foreach (var tutor in list)
        {
            var stat = stats.GetValueOrDefault(tutor.Id);
            tutor.ApplyRating(stat?.Average ?? 0m, stat?.Count ?? 0);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Đầu khung rảnh sớm nhất của ngày <paramref name="localDate"/> (giờ địa phương) đủ dài cho buổi học.</summary>
    private static DateTimeOffset FirstSlotStart(
        TutorProfile tutor,
        DateTime localDate,
        int durationMinutes,
        TimeZoneInfo timeZone
    )
    {
        var slot =
            tutor
                .Availability.Where(a =>
                    a.DayOfWeek == localDate.DayOfWeek
                    && (a.EndTime - a.StartTime) >= TimeSpan.FromMinutes(durationMinutes)
                )
                .OrderBy(a => a.StartTime)
                .FirstOrDefault()
            ?? throw new InvalidOperationException(
                $"Gia sư demo không có khung rảnh {durationMinutes} phút vào {localDate.DayOfWeek}."
            );
        var local = localDate.Add(slot.StartTime.ToTimeSpan());
        return new DateTimeOffset(local, timeZone.GetUtcOffset(local)).ToUniversalTime();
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

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: thêm {Bookings} lịch đặt mẫu, {Reviews} đánh giá."
    )]
    private partial void LogBookingsSeeded(int bookings, int reviews);
}
