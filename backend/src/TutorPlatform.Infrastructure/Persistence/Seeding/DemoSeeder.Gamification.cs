using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Domain.Assignments;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Gamification;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Phần gamification của seed demo: XP/huy hiệu suy ra từ chính dữ liệu demo đã có (buổi <c>Completed</c> của học viên và
/// gia sư demo, đánh giá của học viên demo) qua <see cref="IGamificationService"/> — cùng quy tắc với luồng thật nên nhất
/// quán, idempotent theo <c>(user, kind, ref)</c>, không gửi thông báo huy hiệu.
/// </summary>
public sealed partial class DemoSeeder
{
    private async Task SeedGamificationAsync(
        Dictionary<string, Guid> userIds,
        CancellationToken cancellationToken
    )
    {
        var demoUsers = userIds.Values.ToHashSet();
        var silent = new XpContext(Notify: false);
        var silentTutor = new XpContext(IsTutor: true, Notify: false);

        var sessions = await (
            from s in db.BookingSessions
            join b in db.Bookings on s.BookingId equals b.Id
            join t in db.TutorProfiles on b.TutorProfileId equals t.Id
            where
                s.Status == SessionStatus.Completed
                && demoUsers.Contains(b.StudentId)
                && demoUsers.Contains(t.UserId)
            select new
            {
                SessionId = s.Id,
                b.StudentId,
                TutorUserId = t.UserId,
            }
        ).ToListAsync(cancellationToken);
        var reviews = await db
            .Reviews.Where(r => demoUsers.Contains(r.StudentId))
            .Select(r => new { r.Id, r.StudentId })
            .ToListAsync(cancellationToken);

        var assignments = await db
            .Assignments.Where(a =>
                a.Status != AssignmentStatus.Open
                && demoUsers.Contains(a.StudentId)
                && demoUsers.Contains(a.TutorUserId)
            )
            .Select(a => new
            {
                a.Id,
                a.StudentId,
                a.TutorUserId,
                a.Status,
                a.FinalScore,
            })
            .ToListAsync(cancellationToken);

        var awarded = 0;
        foreach (var s in sessions)
        {
            awarded += await AwardAsync(s.StudentId, XpKind.SessionCompleted, s.SessionId, silent);
            awarded += await AwardAsync(
                s.TutorUserId,
                XpKind.SessionCompleted,
                s.SessionId,
                silentTutor
            );
        }

        foreach (var r in reviews)
        {
            awarded += await AwardAsync(r.StudentId, XpKind.ReviewGiven, r.Id, silent);
        }

        foreach (var a in assignments)
        {
            awarded += await AwardAsync(a.StudentId, XpKind.AssignmentSubmitted, a.Id, silent);
            if (a.Status == AssignmentStatus.Graded)
            {
                awarded += await AwardAsync(
                    a.StudentId,
                    XpKind.AssignmentGraded,
                    a.Id,
                    new XpContext(Score: a.FinalScore, Notify: false)
                );
                awarded += await AwardAsync(
                    a.TutorUserId,
                    XpKind.AssignmentGraded,
                    a.Id,
                    silentTutor
                );
            }
        }

        LogGamificationSeeded(awarded);

        async Task<int> AwardAsync(Guid userId, XpKind kind, Guid refId, XpContext context) =>
            await gamification.AwardAsync(userId, kind, refId, context, cancellationToken) ? 1 : 0;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: cộng {Awards} lần XP cho buổi học/đánh giá/bài tập demo."
    )]
    private partial void LogGamificationSeeded(int awards);
}
