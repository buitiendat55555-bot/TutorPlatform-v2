using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorPlatform.Domain.Assignments;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Phần bài tập của seed demo (qua Domain API như luồng thật, hạn nộp tính từ lúc seed): bài mẫu
/// <see cref="SeedData.Assignments"/> ở ba trạng thái Open/Submitted/Graded trên lịch demo đã có. Idempotent theo
/// (lịch, tiêu đề); XP của bài đã nộp/đã chấm do <see cref="SeedGamificationAsync"/> cộng từ chính dữ liệu này.
/// </summary>
public sealed partial class DemoSeeder
{
    private static readonly BookingStatus[] AssignableStatuses =
    [
        BookingStatus.Pending,
        BookingStatus.Confirmed,
        BookingStatus.Completed,
    ];

    private async Task SeedAssignmentsAsync(
        Dictionary<string, Guid> userIds,
        CancellationToken cancellationToken
    )
    {
        var now = timeProvider.GetUtcNow();
        var created = 0;
        foreach (var seed in SeedData.Assignments)
        {
            if (
                !userIds.TryGetValue(seed.StudentEmail, out var studentId)
                || !userIds.TryGetValue(seed.TutorEmail, out var tutorUserId)
            )
            {
                continue;
            }

            var booking = await (
                from b in db.Bookings
                join t in db.TutorProfiles on b.TutorProfileId equals t.Id
                where
                    b.StudentId == studentId
                    && t.UserId == tutorUserId
                    && AssignableStatuses.Contains(b.Status)
                orderby b.CreatedAt
                select b
            ).FirstOrDefaultAsync(cancellationToken);
            if (
                booking is null
                || await db.Assignments.AnyAsync(
                    a => a.BookingId == booking.Id && a.Title == seed.Title,
                    cancellationToken
                )
            )
            {
                continue;
            }

            var assignment = Assignment.Create(
                booking,
                tutorUserId,
                seed.Title,
                seed.Instructions,
                now.AddDays(seed.DueInDays),
                now
            );
            if (seed.Outcome != DemoAssignmentOutcome.Open)
            {
                assignment.Submit(studentId, seed.SubmissionText, now);
                if (seed.AiScore is { } aiScore)
                {
                    assignment.RecordAiGrade(aiScore, seed.AiFeedback, now);
                }
            }

            if (seed.Outcome == DemoAssignmentOutcome.Graded)
            {
                assignment.Grade(tutorUserId, seed.FinalScore ?? 0m, seed.TutorFeedback, now);
            }

            db.Assignments.Add(assignment);
            created++;
        }

        await db.SaveChangesAsync(cancellationToken);
        LogAssignmentsSeeded(created);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: tạo {Assignments} bài tập mẫu."
    )]
    private partial void LogAssignmentsSeeded(int assignments);
}
