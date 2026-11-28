using Mediator;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Ai.Study;

/// <summary>
/// Tóm tắt buổi học tự động (Đợt 2 T5), job nền gọi định kỳ: buổi đã đóng phòng (quá <c>endsAt + JoinAfter</c>) trong 1 ngày
/// gần nhất, có lời giảng đã chép, mà học viên chưa có tóm tắt tạo sau giờ kết thúc ⇒ sinh tóm tắt (lời giảng + tài liệu +
/// bảng trắng, đúng luồng "Tóm tắt buổi học" sẵn có, tính vào hạn mức của học viên) và thông báo cho học viên. Tối đa
/// <see cref="MaxPerRun"/> buổi mỗi lượt (model cục bộ chạy tuần tự). Lỗi (AI ngoại tuyến, hết hạn mức) ⇒ bỏ qua, lượt sau
/// thử lại tới khi quá 1 ngày. Trả số tóm tắt đã tạo.
/// </summary>
public sealed record AutoSummarizeLecturesCommand : ICommand<int>;

public sealed class AutoSummarizeLecturesCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ClassroomSettings classroom,
    SessionSourceCollector collector,
    StudyContentService service,
    INotificationService notifications,
    TimeProvider time
) : ICommandHandler<AutoSummarizeLecturesCommand, int>
{
    public const int MaxPerRun = 2;

    public static readonly TimeSpan Lookback = TimeSpan.FromDays(1);

    public async ValueTask<int> Handle(
        AutoSummarizeLecturesCommand command,
        CancellationToken cancellationToken
    )
    {
        var now = time.GetUtcNow();
        var closedBefore = now - classroom.JoinAfter;
        var since = now - Lookback;
        var due = await executor.ToListAsync(
            (
                from s in db.BookingSessions
                join b in db.Bookings on s.BookingId equals b.Id
                join subject in db.Subjects on b.SubjectId equals subject.Id
                where
                    s.EndsAt <= closedBefore
                    && s.EndsAt >= since
                    && db.LectureSegments.Any(l => l.BookingSessionId == s.Id)
                    && !db.StudyItems.Any(i =>
                        i.OwnerId == b.StudentId
                        && i.BookingId == b.Id
                        && i.Kind == StudyItemKind.Summary
                        && i.CreatedAt >= s.EndsAt
                    )
                orderby s.EndsAt
                select new
                {
                    SessionId = s.Id,
                    BookingId = b.Id,
                    b.StudentId,
                    Subject = subject.Name,
                }
            ).Take(MaxPerRun),
            cancellationToken
        );

        var created = 0;
        foreach (var session in due)
        {
            var sources = await collector.CollectAsync(
                session.StudentId,
                session.BookingId,
                null,
                session.SessionId,
                includeWhiteboard: true,
                topic: null,
                cancellationToken
            );
            if (sources.IsFailure || sources.Value.Count == 0)
            {
                continue;
            }

            var result = await service.GenerateAsync(
                session.StudentId,
                new GenerationPlan<SummaryDto>(
                    StudyItemKind.Summary,
                    session.BookingId,
                    sources.Value.DocumentIds,
                    StudyContentService.Title(Messages.AiStudyTitleSummary, session.Subject),
                    PromptIds.Summary,
                    StudyJobs.SummaryMessage(sources.Value, session.Subject),
                    StudyJobs.SummarySpec(sources.Value.Count)
                ),
                cancellationToken
            );
            if (result.IsFailure)
            {
                continue;
            }

            notifications.Notify(
                session.StudentId,
                NotificationType.LectureSummaryReady,
                new NotificationArgs
                {
                    SubjectName = session.Subject,
                    BookingId = session.BookingId,
                    SessionId = session.SessionId,
                }
            );
            await db.SaveChangesAsync(cancellationToken);
            created++;
        }

        return created;
    }
}
