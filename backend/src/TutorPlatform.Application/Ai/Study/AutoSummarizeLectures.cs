using Mediator;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Ai.Text;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.GroupClasses;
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
    AutoSummaryBackoff backoff,
    TimeProvider time
) : ICommandHandler<AutoSummarizeLecturesCommand, int>
{
    public const int MaxPerRun = 2;

    /// <summary>
    /// Số lần thử tối đa mỗi lượt (thành công hay lỗi): ca lỗi không được chiếm hết lượt; cùng <see cref="AutoSummaryBackoff"/>
    /// (ca vừa lỗi lùi lại một lúc) để ca lỗi mãi không chặn các buổi khác (Đợt 9).
    /// </summary>
    public const int MaxAttemptsPerRun = 4;

    public static readonly TimeSpan Lookback = TimeSpan.FromDays(1);

    public async ValueTask<int> Handle(
        AutoSummarizeLecturesCommand command,
        CancellationToken cancellationToken
    )
    {
        var now = time.GetUtcNow();
        var attempts = 0;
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
            ),
            cancellationToken
        );

        var created = 0;
        foreach (var session in due)
        {
            if (created >= MaxPerRun || attempts >= MaxAttemptsPerRun)
            {
                break;
            }

            if (backoff.IsCoolingDown(session.StudentId, session.SessionId, now))
            {
                continue;
            }

            attempts++;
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
                backoff.Failed(session.StudentId, session.SessionId, now);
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
                    StudyJobs.SummarySpec(sources.Value.Count),
                    MathTerms.Normalize
                ),
                cancellationToken
            );
            if (result.IsFailure)
            {
                backoff.Failed(session.StudentId, session.SessionId, now);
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

        return created
            + await SummarizeGroupClassesAsync(
                MaxPerRun - created,
                MaxAttemptsPerRun - attempts,
                now,
                closedBefore,
                since,
                cancellationToken
            );
    }

    /// <summary>
    /// Lớp học nhóm (Đợt 3): mỗi học viên đang giữ chỗ một bản tóm tắt riêng (hội thoại/hạn mức của chính họ), không gắn
    /// booking. Đã có ⇒ nhận ra bằng tiêu đề "Tóm tắt: &lt;tên lớp&gt;" tạo sau giờ kết thúc lớp. Nguồn (bảng trắng + lời giảng)
    /// gom một lần cho cả lớp.
    /// </summary>
    private async Task<int> SummarizeGroupClassesAsync(
        int budget,
        int attemptBudget,
        DateTimeOffset now,
        DateTimeOffset closedBefore,
        DateTimeOffset since,
        CancellationToken cancellationToken
    )
    {
        if (budget <= 0)
        {
            return 0;
        }

        var classes = await executor.ToListAsync(
            (
                from g in db.GroupClasses
                join subject in db.Subjects on g.SubjectId equals subject.Id
                where
                    g.Status == GroupClassStatus.Open
                    && g.EndsAt <= closedBefore
                    && g.EndsAt >= since
                    && db.LectureSegments.Any(l => l.GroupClassId == g.Id)
                orderby g.EndsAt
                select new
                {
                    g.Id,
                    g.Title,
                    g.EndsAt,
                    Subject = subject.Name,
                    Students = g
                        .Enrollments.Where(e => e.Status == GroupEnrollmentStatus.Active)
                        .Select(e => e.StudentId)
                        .ToList(),
                }
            ),
            cancellationToken
        );

        var created = 0;
        var attempts = 0;
        foreach (var groupClass in classes)
        {
            var title = StudyContentService.Title(Messages.AiStudyTitleSummary, groupClass.Title);
            var done = await executor.ToListAsync(
                db.StudyItems.Where(i =>
                        groupClass.Students.Contains(i.OwnerId)
                        && i.BookingId == null
                        && i.Kind == StudyItemKind.Summary
                        && i.CreatedAt >= groupClass.EndsAt
                        && i.Title == title
                    )
                    .Select(i => i.OwnerId),
                cancellationToken
            );
            var pending = groupClass
                .Students.Except(done)
                .Where(student => !backoff.IsCoolingDown(student, groupClass.Id, now))
                .ToList();
            if (pending.Count == 0)
            {
                continue;
            }

            var sources = await collector.CollectGroupClassAsync(groupClass.Id, cancellationToken);
            if (sources.Count == 0)
            {
                continue;
            }

            foreach (var student in pending)
            {
                if (created >= budget || attempts >= attemptBudget)
                {
                    return created;
                }

                attempts++;

                var result = await service.GenerateAsync(
                    student,
                    new GenerationPlan<SummaryDto>(
                        StudyItemKind.Summary,
                        null,
                        [],
                        title,
                        PromptIds.Summary,
                        StudyJobs.SummaryMessage(sources, groupClass.Subject),
                        StudyJobs.SummarySpec(sources.Count),
                        MathTerms.Normalize
                    ),
                    cancellationToken
                );
                if (result.IsFailure)
                {
                    backoff.Failed(student, groupClass.Id, now);
                    continue;
                }

                notifications.Notify(
                    student,
                    NotificationType.LectureSummaryReady,
                    new NotificationArgs
                    {
                        SubjectName = groupClass.Subject,
                        SessionId = groupClass.Id,
                    }
                );
                await db.SaveChangesAsync(cancellationToken);
                created++;
            }
        }

        return created;
    }
}

/// <summary>
/// Ghi nhớ (trong bộ nhớ, singleton) các ca tự tóm tắt vừa lỗi (hết hạn mức, model trả sai, không có nguồn…) để lượt sau
/// thử ca khác trước — không thì ca cũ nhất lỗi mãi chiếm hết lượt tới khi rời cửa sổ 1 ngày (Đợt 9, code-review).
/// </summary>
public sealed class AutoSummaryBackoff
{
    public static readonly TimeSpan CoolDown = TimeSpan.FromMinutes(30);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<
        (Guid Student, Guid Room),
        DateTimeOffset
    > _retryAt = new();

    public bool IsCoolingDown(Guid student, Guid room, DateTimeOffset now) =>
        _retryAt.TryGetValue((student, room), out var at) && at > now;

    public void Failed(Guid student, Guid room, DateTimeOffset now)
    {
        _retryAt[(student, room)] = now + CoolDown;
        // Dọn mục quá hạn để bộ nhớ không lớn dần.
        foreach (var (key, at) in _retryAt)
        {
            if (at <= now)
            {
                _retryAt.TryRemove(key, out _);
            }
        }
    }
}
