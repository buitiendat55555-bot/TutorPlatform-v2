using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Gamification;

namespace TutorPlatform.Application.Gamification;

/// <summary>Cộng XP cho học viên và gia sư khi một buổi học chuyển sang hoàn thành (ref = id buổi, idempotent).</summary>
public static class SessionXp
{
    public static async Task AwardSessionCompletedAsync(
        this IGamificationService gamification,
        IAppDbContext db,
        IQueryExecutor executor,
        Booking booking,
        Guid sessionId,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(gamification);
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(executor);
        ArgumentNullException.ThrowIfNull(booking);

        var tutorUserId = await executor.FirstOrDefaultAsync(
            db.TutorProfiles.Where(p => p.Id == booking.TutorProfileId)
                .Select(p => (Guid?)p.UserId),
            cancellationToken
        );
        await gamification.AwardAsync(
            booking.StudentId,
            XpKind.SessionCompleted,
            sessionId,
            cancellationToken
        );
        if (tutorUserId is { } tutorId)
        {
            await gamification.AwardAsync(
                tutorId,
                XpKind.SessionCompleted,
                sessionId,
                new XpContext(IsTutor: true),
                cancellationToken
            );
        }
    }
}
