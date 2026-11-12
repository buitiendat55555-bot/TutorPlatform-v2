using System.Text.Json;
using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Study;

// ------------------------------------------------------------------ List

/// <summary>Nội dung học tập tôi xem được (của tôi + được gia sư chia sẻ), mới nhất trước.</summary>
public sealed record ListStudyItemsQuery(
    StudyItemKind? Kind,
    Guid? BookingId,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<StudyItemSummaryDto>>>;

public sealed class ListStudyItemsQueryValidator : AbstractValidator<ListStudyItemsQuery>
{
    public ListStudyItemsQueryValidator() =>
        RuleFor(x => x.Kind)
            .Must(k => k is null || Enum.IsDefined(k.Value))
            .WithMessage(Messages.AiStudyKindInvalid);
}

public sealed class ListStudyItemsQueryHandler(
    ICurrentUser currentUser,
    IQueryExecutor executor,
    StudyAccess access
) : IQueryHandler<ListStudyItemsQuery, Result<PagedResult<StudyItemSummaryDto>>>
{
    public async ValueTask<Result<PagedResult<StudyItemSummaryDto>>> Handle(
        ListStudyItemsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var items = access.Visible(userId);
        if (query.Kind is { } kind)
        {
            items = items.Where(i => i.Kind == kind);
        }

        if (query.BookingId is { } bookingId)
        {
            items = items.Where(i => i.BookingId == bookingId);
        }

        var page = await items
            .OrderByDescending(i => i.CreatedAt)
            .ThenByDescending(i => i.Id)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
        return new PagedResult<StudyItemSummaryDto>(
            [.. page.Items.Select(i => StudyItemMapper.ToSummary(i, userId))],
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }
}

// ------------------------------------------------------------------- Get

/// <summary>Một nội dung tôi xem được; không có quyền ⇒ 404 <c>ai.study_item_not_found</c>.</summary>
public sealed record GetStudyItemQuery(Guid Id) : IQuery<Result<StudyItemDto>>;

public sealed class GetStudyItemQueryHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    StudyAccess access
) : IQueryHandler<GetStudyItemQuery, Result<StudyItemDto>>
{
    public async ValueTask<Result<StudyItemDto>> Handle(
        GetStudyItemQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var item = await executor.FirstOrDefaultAsync(
            access.Visible(userId).Where(i => i.Id == query.Id),
            cancellationToken
        );
        if (item is null)
        {
            return AiErrors.StudyItemNotFound;
        }

        QuizAttemptDto? last = null;
        if (item.Kind == StudyItemKind.Quiz)
        {
            var attempt = await executor.FirstOrDefaultAsync(
                db.QuizAttempts.Where(a => a.StudyItemId == item.Id && a.UserId == userId)
                    .OrderByDescending(a => a.CreatedAt)
                    .ThenByDescending(a => a.Id),
                cancellationToken
            );
            if (attempt is not null)
            {
                last = QuizGrading.ToDto(item, attempt);
            }
        }

        return StudyItemMapper.ToDto(item, userId, last);
    }
}

/// <summary>Dựng lại kết quả một lần làm từ đáp án đã lưu và quiz hiện tại.</summary>
internal static class QuizGrading
{
    public static QuizAttemptDto? ToDto(StudyItem item, QuizAttempt attempt)
    {
        var quiz = StudyItemMapper.ReadQuiz(item);
        var answers = JsonSerializer.Deserialize<List<int>>(attempt.Answers, StudyItemMapper.Json);
        if (quiz is null || answers is null || answers.Count != quiz.Questions.Count)
        {
            return null;
        }

        return StudyItemMapper.Grade(attempt.Id, item.Id, quiz, answers, attempt.CreatedAt);
    }
}

// ---------------------------------------------------------------- Delete

/// <summary>Xoá nội dung của chính mình (kéo theo các lần làm quiz); của người khác ⇒ 404 kể cả khi được chia sẻ.</summary>
public sealed record DeleteStudyItemCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteStudyItemCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    StudyAccess access
) : ICommandHandler<DeleteStudyItemCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteStudyItemCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var item = await executor.FirstOrDefaultAsync(
            access.Owned(userId).Where(i => i.Id == command.Id),
            cancellationToken
        );
        if (item is null)
        {
            return AiErrors.StudyItemNotFound;
        }

        db.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

// ----------------------------------------------------------------- Share

/// <summary>
/// Chia sẻ (hoặc thu hồi) nội dung cho học viên của buổi học. Chỉ người tạo VÀ là gia sư của buổi đó mới chia sẻ được
/// (403 <c>ai.study_share_not_allowed</c>); không phải chủ ⇒ 404.
/// </summary>
public sealed record ShareStudyItemCommand(Guid Id, bool Shared = true)
    : ICommand<Result<StudyItemDto>>;

public sealed class ShareStudyItemCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    StudyAccess access
) : ICommandHandler<ShareStudyItemCommand, Result<StudyItemDto>>
{
    public async ValueTask<Result<StudyItemDto>> Handle(
        ShareStudyItemCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var item = await executor.FirstOrDefaultAsync(
            access.Owned(userId).Where(i => i.Id == command.Id),
            cancellationToken
        );
        if (item is null)
        {
            return AiErrors.StudyItemNotFound;
        }

        if (command.Shared)
        {
            var bookingId = item.BookingId;
            if (
                bookingId is null
                || item.Kind == StudyItemKind.StudyPlan
                || !await executor.AnyAsync(
                    access.TutorBookings(userId).Where(b => b == bookingId),
                    cancellationToken
                )
            )
            {
                return AiErrors.StudyShareNotAllowed;
            }
        }

        item.SetShared(command.Shared);
        await db.SaveChangesAsync(cancellationToken);
        return StudyItemMapper.ToDto(item, userId, null);
    }
}

// ----------------------------------------------------------- Quiz attempt

/// <summary>
/// Nộp bài quiz: chấm Ở SERVER (<c>answers[i]</c> là chỉ số lựa chọn 0 đến 3 của câu i, -1 = bỏ trống). Kết quả kèm đáp án đúng
/// và giải thích — từ đây người xem quiz chia sẻ được thấy đáp án.
/// </summary>
public sealed record SubmitQuizAttemptCommand(Guid Id, IReadOnlyList<int>? Answers)
    : ICommand<Result<QuizAttemptDto>>;

public sealed class SubmitQuizAttemptCommandValidator : AbstractValidator<SubmitQuizAttemptCommand>
{
    public SubmitQuizAttemptCommandValidator() =>
        RuleFor(x => x.Answers)
            .Must(a =>
                a is { Count: > 0 }
                && a.Count <= StudyLimits.QuizMax + StudyLimits.CountSlack
                && a.All(v => v is >= -1 and <= 3)
            )
            .WithName("answers")
            .WithMessage(Messages.AiQuizAnswersInvalid);
}

public sealed class SubmitQuizAttemptCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    StudyAccess access,
    TimeProvider time
) : ICommandHandler<SubmitQuizAttemptCommand, Result<QuizAttemptDto>>
{
    public async ValueTask<Result<QuizAttemptDto>> Handle(
        SubmitQuizAttemptCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var item = await executor.FirstOrDefaultAsync(
            access.Visible(userId).Where(i => i.Id == command.Id),
            cancellationToken
        );
        if (item is null)
        {
            return AiErrors.StudyItemNotFound;
        }

        var quiz = StudyItemMapper.ReadQuiz(item);
        if (quiz is null)
        {
            return AiErrors.StudyNotAQuiz;
        }

        var answers = command.Answers!;
        if (answers.Count != quiz.Questions.Count)
        {
            return AiErrors.QuizAnswersInvalid;
        }

        var graded = StudyItemMapper.Grade(
            Guid.CreateVersion7(),
            item.Id,
            quiz,
            answers,
            time.GetUtcNow()
        );
        var attempt = QuizAttempt.Create(
            item.Id,
            userId,
            StudyItemMapper.Serialize(answers),
            graded.Score,
            graded.Total,
            graded.CreatedAt
        );
        db.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);
        return graded with { Id = attempt.Id };
    }
}
