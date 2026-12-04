using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorPlatform.Domain.GroupClasses;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Lớp học nhóm demo (Đợt 3, ADR 0023): gia sư Lan (Toán) + 2 học viên Gia Bảo và Khánh Linh, bắt đầu khoảng 60 phút
/// sau lúc seed (làm tròn lên mốc 30 phút, cùng mốc với buổi 1-1 "sắp diễn ra" nhưng khác người) để thử ngay kịch bản
/// 1 gia sư + 2 học viên. Idempotent: bỏ qua nếu gia sư đã có lớp nhóm cùng tên chưa kết thúc.
/// </summary>
public sealed partial class DemoSeeder
{
    public const string DemoGroupClassTitle = "Ôn tập phương trình bậc hai (lớp nhóm)";

    private async Task SeedGroupClassesAsync(
        Dictionary<string, Guid> userIds,
        CancellationToken cancellationToken
    )
    {
        var tutorEmail = $"lan.nguyen@{SeedData.DemoEmailDomain}";
        string[] studentEmails =
        [
            $"giabao.tran@{SeedData.DemoEmailDomain}",
            $"khanhlinh.le@{SeedData.DemoEmailDomain}",
        ];
        if (!userIds.TryGetValue(tutorEmail, out var tutorUserId))
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var tutor = await db.TutorProfiles.FirstOrDefaultAsync(
            t => t.UserId == tutorUserId && t.Status == TutorStatus.Approved,
            cancellationToken
        );
        var math = await db.Subjects.FirstOrDefaultAsync(s => s.Slug == "toan", cancellationToken);
        if (
            tutor is null
            || math is null
            || await db.GroupClasses.AnyAsync(
                g =>
                    g.TutorProfileId == tutor.Id
                    && g.Title == DemoGroupClassTitle
                    && g.EndsAt > now,
                cancellationToken
            )
        )
        {
            return;
        }

        var start = DemoGroupClassStart(now, options.Value.SoonStartInMinutes);
        var groupClass = GroupClass.Create(
            tutor.Id,
            tutorUserId,
            math.Id,
            DemoGroupClassTitle,
            "Lớp nhỏ tối đa 4 bạn: ôn công thức nghiệm, giải đề cùng nhau, hỏi đáp trực tiếp.",
            start,
            60,
            GroupClass.MaxCapacity,
            100_000m,
            now
        );
        foreach (var email in studentEmails)
        {
            if (userIds.TryGetValue(email, out var studentId))
            {
                groupClass.Enroll(studentId, now);
            }
        }

        db.GroupClasses.Add(groupClass);
        await db.SaveChangesAsync(cancellationToken);
        LogGroupClassSeeded(groupClass.ActiveCount);
    }

    /// <summary>
    /// Giờ bắt đầu lớp nhóm demo: mặc định 60 phút sau lúc seed, làm tròn lên mốc 30 phút (cùng mốc với buổi 1-1);
    /// có <paramref name="overrideMinutes"/> (<c>Seed:SoonStartInMinutes</c>) thì đúng ngần ấy phút, làm tròn lên phút.
    /// </summary>
    public static DateTimeOffset DemoGroupClassStart(DateTimeOffset now, int? overrideMinutes)
    {
        var step = TimeSpan.FromMinutes(overrideMinutes is null ? 30 : 1).Ticks;
        var raw = now.AddMinutes(overrideMinutes ?? 60).UtcTicks;
        return new DateTimeOffset((raw + step - 1) / step * step, TimeSpan.Zero);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: tạo 1 lớp học nhóm sắp diễn ra với {Students} học viên."
    )]
    private partial void LogGroupClassSeeded(int students);
}
