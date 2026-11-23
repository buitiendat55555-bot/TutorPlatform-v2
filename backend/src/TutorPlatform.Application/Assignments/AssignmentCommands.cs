using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Assignments;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Assignments;

// ---------- Gia sư giao bài ----------

/// <summary>
/// Gia sư (chủ lịch đặt) giao bài cho học viên của lịch: lịch không phải của gia sư → 404 <c>booking.not_found</c>; lịch đã
/// huỷ/từ chối/hết hạn/chưa thanh toán → 409 <c>assignment.booking_not_active</c>; đã có 20 bài chưa chấm xong → 409
/// <c>assignment.too_many_open</c>. Thông báo <see cref="NotificationType.AssignmentAssigned"/> cho học viên.
/// </summary>
public sealed record CreateAssignmentCommand(
    Guid BookingId,
    string? Title,
    string? Instructions,
    DateTimeOffset DueAt
) : ICommand<Result<AssignmentDto>>;

public sealed class CreateAssignmentCommandValidator : AbstractValidator<CreateAssignmentCommand>
{
    public CreateAssignmentCommandValidator(TimeProvider time)
    {
        RuleFor(x => x.Title)
            .Must(t =>
                !string.IsNullOrWhiteSpace(t) && t.Trim().Length <= Assignment.TitleMaxLength
            )
            .WithMessage(
                TutorValidation.Format(Messages.AssignmentTitleInvalid, Assignment.TitleMaxLength)
            );
        RuleFor(x => x.Instructions)
            .Must(i =>
                !string.IsNullOrWhiteSpace(i) && i.Trim().Length <= Assignment.InstructionsMaxLength
            )
            .WithMessage(
                TutorValidation.Format(
                    Messages.AssignmentInstructionsInvalid,
                    Assignment.InstructionsMaxLength
                )
            );
        RuleFor(x => x.DueAt)
            .Must(d => d.ToUniversalTime() > time.GetUtcNow())
            .WithMessage(Messages.AssignmentDueAtInvalid);
    }
}

public sealed class CreateAssignmentCommandHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider time,
    BookingNotifier notifier
) : ICommandHandler<CreateAssignmentCommand, Result<AssignmentDto>>
{
    public async ValueTask<Result<AssignmentDto>> Handle(
        CreateAssignmentCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        // Chỉ lịch thuộc hồ sơ gia sư của chính người gọi (khác ⇒ 404, không lộ lịch của người khác).
        var booking = await executor.FirstOrDefaultAsync(
            from b in db.Bookings
            join t in db.TutorProfiles on b.TutorProfileId equals t.Id
            where b.Id == command.BookingId && t.UserId == userId
            select b,
            cancellationToken
        );
        if (booking is null)
        {
            return BookingErrors.NotFound;
        }

        var unfinished = await executor.CountAsync(
            db.Assignments.Where(a =>
                a.BookingId == booking.Id && a.Status != AssignmentStatus.Graded
            ),
            cancellationToken
        );
        if (unfinished >= Assignment.MaxUnfinishedPerBooking)
        {
            return AssignmentErrors.TooManyUnfinished;
        }

        Assignment assignment;
        try
        {
            assignment = Assignment.Create(
                booking,
                userId,
                command.Title,
                command.Instructions,
                command.DueAt,
                time.GetUtcNow()
            );
        }
        catch (DomainException ex)
        {
            return AssignmentErrors.FromDomain(ex);
        }

        db.Add(assignment);
        await notifier.NotifyAsync(
            booking,
            NotificationType.AssignmentAssigned,
            BookingRecipients.Student,
            new NotificationArgs
            {
                AssignmentId = assignment.Id,
                AssignmentTitle = assignment.Title,
                DueAt = assignment.DueAt,
            },
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        return await AssignmentQueries.LoadAsync(
            db,
            users,
            executor,
            assignment.Id,
            cancellationToken
        );
    }
}

// ---------- Học viên nộp bài ----------

/// <summary>
/// Học viên của bài nộp (hoặc nộp lại) bài làm trước hạn: không phải bài của mình → 404; sau hạn → 409
/// <c>assignment.past_due</c>; đã chấm cuối → 409 <c>assignment.already_graded</c>. Cộng XP
/// <see cref="XpKind.AssignmentSubmitted"/> (một lần cho mỗi bài) và báo gia sư, cùng một giao dịch.
/// </summary>
public sealed record SubmitAssignmentCommand(Guid AssignmentId, string? Text)
    : ICommand<Result<AssignmentDto>>;

public sealed class SubmitAssignmentCommandValidator : AbstractValidator<SubmitAssignmentCommand>
{
    public SubmitAssignmentCommandValidator() =>
        RuleFor(x => x.Text)
            .Must(t =>
                !string.IsNullOrWhiteSpace(t) && t.Trim().Length <= Assignment.SubmissionMaxLength
            )
            .WithMessage(
                TutorValidation.Format(
                    Messages.AssignmentSubmissionInvalid,
                    Assignment.SubmissionMaxLength
                )
            );
}

public sealed class SubmitAssignmentCommandHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider time,
    IGamificationService gamification,
    BookingNotifier notifier
) : ICommandHandler<SubmitAssignmentCommand, Result<AssignmentDto>>
{
    public async ValueTask<Result<AssignmentDto>> Handle(
        SubmitAssignmentCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        Result submitted;
        try
        {
            submitted = await unitOfWork.ExecuteInTransactionAsync(
                ct => SubmitAsync(command, userId, ct),
                cancellationToken
            );
        }
        catch (ConcurrencyConflictException)
        {
            return AssignmentErrors.ConcurrencyConflict;
        }

        if (submitted.IsFailure)
        {
            return submitted.Error!;
        }

        return await AssignmentQueries.LoadAsync(
            db,
            users,
            executor,
            command.AssignmentId,
            cancellationToken
        );
    }

    private async Task<Result> SubmitAsync(
        SubmitAssignmentCommand command,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var assignment = await executor.FirstOrDefaultAsync(
            db.Assignments.Where(a => a.Id == command.AssignmentId && a.StudentId == userId),
            cancellationToken
        );
        var booking = assignment is null
            ? null
            : await executor.FirstOrDefaultAsync(
                db.Bookings.Where(b => b.Id == assignment.BookingId),
                cancellationToken
            );
        if (assignment is null || booking is null)
        {
            return AssignmentErrors.NotFound;
        }

        try
        {
            assignment.Submit(userId, command.Text, time.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return AssignmentErrors.FromDomain(ex);
        }

        // Cùng giao dịch: XP/huy hiệu rollback cùng bài nộp; lần lưu dưới đây ghi cả thông báo.
        await gamification.AwardAsync(
            userId,
            XpKind.AssignmentSubmitted,
            assignment.Id,
            cancellationToken
        );
        await notifier.NotifyAsync(
            booking,
            NotificationType.AssignmentSubmitted,
            BookingRecipients.Tutor,
            new NotificationArgs
            {
                AssignmentId = assignment.Id,
                AssignmentTitle = assignment.Title,
            },
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

// ---------- Gia sư chấm cuối ----------

/// <summary>
/// Gia sư giao bài chốt điểm cuối (0–10, bước 0,5; nhận xét tuỳ chọn) cho bài đã nộp: chưa nộp → 409
/// <c>assignment.not_submitted</c>; đã chốt → 409 <c>assignment.already_graded</c>; không phải bài mình giao → 404. Cộng XP
/// <see cref="XpKind.AssignmentGraded"/> cho học viên (kèm điểm) và gia sư, báo học viên, cùng một giao dịch.
/// </summary>
public sealed record GradeAssignmentCommand(Guid AssignmentId, decimal Score, string? Feedback)
    : ICommand<Result<AssignmentDto>>;

public sealed class GradeAssignmentCommandValidator : AbstractValidator<GradeAssignmentCommand>
{
    public GradeAssignmentCommandValidator()
    {
        RuleFor(x => x.Score)
            .Must(s => s is >= 0m and <= Assignment.MaxScore && s % Assignment.ScoreStep == 0m)
            .WithMessage(
                TutorValidation.Format(
                    Messages.AssignmentScoreInvalid,
                    Assignment.MaxScore,
                    Assignment.ScoreStep
                )
            );
        RuleFor(x => x.Feedback)
            .Must(f => f is null || f.Trim().Length <= Assignment.FeedbackMaxLength)
            .WithMessage(
                TutorValidation.Format(
                    Messages.AssignmentFeedbackInvalid,
                    Assignment.FeedbackMaxLength
                )
            );
    }
}

public sealed class GradeAssignmentCommandHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider time,
    IGamificationService gamification,
    BookingNotifier notifier
) : ICommandHandler<GradeAssignmentCommand, Result<AssignmentDto>>
{
    public async ValueTask<Result<AssignmentDto>> Handle(
        GradeAssignmentCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        Result graded;
        try
        {
            graded = await unitOfWork.ExecuteInTransactionAsync(
                ct => GradeAsync(command, userId, ct),
                cancellationToken
            );
        }
        catch (ConcurrencyConflictException)
        {
            return AssignmentErrors.ConcurrencyConflict;
        }

        if (graded.IsFailure)
        {
            return graded.Error!;
        }

        return await AssignmentQueries.LoadAsync(
            db,
            users,
            executor,
            command.AssignmentId,
            cancellationToken
        );
    }

    private async Task<Result> GradeAsync(
        GradeAssignmentCommand command,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var assignment = await executor.FirstOrDefaultAsync(
            db.Assignments.Where(a => a.Id == command.AssignmentId && a.TutorUserId == userId),
            cancellationToken
        );
        var booking = assignment is null
            ? null
            : await executor.FirstOrDefaultAsync(
                db.Bookings.Where(b => b.Id == assignment.BookingId),
                cancellationToken
            );
        if (assignment is null || booking is null)
        {
            return AssignmentErrors.NotFound;
        }

        try
        {
            assignment.Grade(userId, command.Score, command.Feedback, time.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return AssignmentErrors.FromDomain(ex);
        }

        await gamification.AwardAsync(
            assignment.StudentId,
            XpKind.AssignmentGraded,
            assignment.Id,
            new XpContext(Score: command.Score),
            cancellationToken
        );
        await gamification.AwardAsync(
            userId,
            XpKind.AssignmentGraded,
            assignment.Id,
            new XpContext(IsTutor: true),
            cancellationToken
        );
        await notifier.NotifyAsync(
            booking,
            NotificationType.AssignmentGraded,
            BookingRecipients.Student,
            new NotificationArgs
            {
                AssignmentId = assignment.Id,
                AssignmentTitle = assignment.Title,
                Score = command.Score,
            },
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

// ---------- Truy vấn ----------

/// <summary>
/// Danh sách bài tập của tôi, mới nhất trước: gia sư thấy bài mình giao, học viên thấy bài của mình; lọc theo trạng thái.
/// </summary>
public sealed record ListAssignmentsQuery(
    AssignmentStatus? Status = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<AssignmentSummaryDto>>>;

public sealed class ListAssignmentsQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<ListAssignmentsQuery, Result<PagedResult<AssignmentSummaryDto>>>
{
    public async ValueTask<Result<PagedResult<AssignmentSummaryDto>>> Handle(
        ListAssignmentsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var mine = currentUser.IsInRole(Roles.Tutor)
            ? db.Assignments.Where(a => a.TutorUserId == userId)
            : db.Assignments.Where(a => a.StudentId == userId);
        if (query.Status is { } status)
        {
            mine = mine.Where(a => a.Status == status);
        }

        return await AssignmentReader
            .SummaryRows(mine, db, users)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
    }
}

/// <summary>Chi tiết một bài tập; chỉ học viên hoặc gia sư của bài xem được, người khác → 404 (chống IDOR).</summary>
public sealed record GetAssignmentQuery(Guid AssignmentId) : IQuery<Result<AssignmentDto>>;

public sealed class GetAssignmentQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<GetAssignmentQuery, Result<AssignmentDto>>
{
    public async ValueTask<Result<AssignmentDto>> Handle(
        GetAssignmentQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var dto = await executor.FirstOrDefaultAsync(
            AssignmentReader.Rows(
                db.Assignments.Where(a =>
                    a.Id == query.AssignmentId && (a.StudentId == userId || a.TutorUserId == userId)
                ),
                db,
                users
            ),
            cancellationToken
        );
        return dto is null ? AssignmentErrors.NotFound : dto;
    }
}

internal static class AssignmentQueries
{
    /// <summary>Nạp DTO sau khi ghi (người gọi đã được kiểm quyền).</summary>
    public static async Task<Result<AssignmentDto>> LoadAsync(
        IAppDbContext db,
        IUserDirectory users,
        IQueryExecutor executor,
        Guid assignmentId,
        CancellationToken cancellationToken
    )
    {
        var dto = await executor.FirstOrDefaultAsync(
            AssignmentReader.Rows(db.Assignments.Where(a => a.Id == assignmentId), db, users),
            cancellationToken
        );
        return dto is null ? AssignmentErrors.NotFound : dto;
    }
}
