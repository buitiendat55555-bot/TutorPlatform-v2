using FluentValidation;
using Mediator;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.QuizBattle;

// Admin quản lý ngân hàng câu hỏi (`/api/admin/quiz-battle/questions`): danh sách, thêm, sửa, ngừng dùng. Không xoá cứng
// vì đáp án của các trận cũ trỏ về câu hỏi.

internal static class AdminQuestionMapping
{
    public static AdminQuizBattleQuestionDto ToDto(QuizBattleQuestion q) =>
        new(
            q.Id,
            q.SubjectKey,
            q.GradeLevelKey,
            q.Text,
            q.Options,
            q.CorrectIndex,
            q.Explanation,
            q.IsActive,
            q.CreatedAt
        );
}

public sealed class QuizBattleQuestionRequestValidator
    : AbstractValidator<QuizBattleQuestionRequest>
{
    public QuizBattleQuestionRequestValidator()
    {
        RuleFor(x => x.SubjectKey).NotEmpty().MaximumLength(QuizBattleQuestion.KeyMaxLength);
        RuleFor(x => x.GradeLevelKey).MaximumLength(QuizBattleQuestion.KeyMaxLength);
        RuleFor(x => x.Text).NotEmpty().MaximumLength(QuizBattleQuestion.TextMaxLength);
        RuleFor(x => x.Options)
            .NotNull()
            .Must(o => o is { Count: QuizBattleScoring.OptionCount })
            .WithMessage(Messages.QuizBattleOptionsInvalid);
        RuleForEach(x => x.Options).NotEmpty().MaximumLength(QuizBattleQuestion.OptionMaxLength);
        RuleFor(x => x.CorrectIndex)
            .NotNull()
            .InclusiveBetween(0, QuizBattleScoring.OptionCount - 1);
        RuleFor(x => x.Explanation)
            .NotEmpty()
            .MaximumLength(QuizBattleQuestion.ExplanationMaxLength);
    }
}

// ---------- Danh sách ----------

public sealed record ListAdminQuizBattleQuestionsQuery(
    string? SubjectKey = null,
    bool? IsActive = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<AdminQuizBattleQuestionDto>>>;

public sealed class ListAdminQuizBattleQuestionsQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor
)
    : IQueryHandler<
        ListAdminQuizBattleQuestionsQuery,
        Result<PagedResult<AdminQuizBattleQuestionDto>>
    >
{
    public async ValueTask<Result<PagedResult<AdminQuizBattleQuestionDto>>> Handle(
        ListAdminQuizBattleQuestionsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var questions = db.QuizBattleQuestions;
        if (QuizBattleSubjects.Normalize(query.SubjectKey) is { Key: { } key })
        {
            questions = questions.Where(q => q.SubjectKey == key);
        }

        if (query.IsActive is { } active)
        {
            questions = questions.Where(q => q.IsActive == active);
        }

        var page = await questions
            .OrderBy(q => q.SubjectKey)
            .ThenBy(q => q.CreatedAt)
            .ThenBy(q => q.Id)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
        return new PagedResult<AdminQuizBattleQuestionDto>(
            page.Items.Select(AdminQuestionMapping.ToDto).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }
}

// ---------- Tạo ----------

public sealed record CreateQuizBattleQuestionCommand(QuizBattleQuestionRequest Body)
    : ICommand<Result<AdminQuizBattleQuestionDto>>;

public sealed class CreateQuizBattleQuestionCommandValidator
    : AbstractValidator<CreateQuizBattleQuestionCommand>
{
    public CreateQuizBattleQuestionCommandValidator() =>
        RuleFor(x => x.Body).NotNull().SetValidator(new QuizBattleQuestionRequestValidator());
}

public sealed class CreateQuizBattleQuestionCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor
) : ICommandHandler<CreateQuizBattleQuestionCommand, Result<AdminQuizBattleQuestionDto>>
{
    public async ValueTask<Result<AdminQuizBattleQuestionDto>> Handle(
        CreateQuizBattleQuestionCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var body = command.Body;
        QuizBattleQuestion question;
        try
        {
            question = QuizBattleQuestion.Create(
                body.SubjectKey,
                body.GradeLevelKey,
                body.Text,
                body.Options,
                body.CorrectIndex ?? -1,
                body.Explanation
            );
            if (body.IsActive == false)
            {
                question.Deactivate();
            }
        }
        catch (DomainException ex)
        {
            return QuizBattleErrors.FromDomain(ex);
        }

        var text = question.Text;
        if (
            await executor.AnyAsync(
                db.QuizBattleQuestions.Where(q => q.Text == text),
                cancellationToken
            )
        )
        {
            return QuizBattleErrors.QuestionDuplicate;
        }

        db.Add(question);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            return QuizBattleErrors.QuestionDuplicate;
        }

        return AdminQuestionMapping.ToDto(question);
    }
}

// ---------- Sửa ----------

public sealed record UpdateQuizBattleQuestionCommand(Guid Id, QuizBattleQuestionRequest Body)
    : ICommand<Result<AdminQuizBattleQuestionDto>>;

public sealed class UpdateQuizBattleQuestionCommandValidator
    : AbstractValidator<UpdateQuizBattleQuestionCommand>
{
    public UpdateQuizBattleQuestionCommandValidator() =>
        RuleFor(x => x.Body).NotNull().SetValidator(new QuizBattleQuestionRequestValidator());
}

public sealed class UpdateQuizBattleQuestionCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor
) : ICommandHandler<UpdateQuizBattleQuestionCommand, Result<AdminQuizBattleQuestionDto>>
{
    public async ValueTask<Result<AdminQuizBattleQuestionDto>> Handle(
        UpdateQuizBattleQuestionCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var question = await executor.FirstOrDefaultAsync(
            db.QuizBattleQuestions.Where(q => q.Id == command.Id),
            cancellationToken
        );
        if (question is null)
        {
            return QuizBattleErrors.QuestionNotFound;
        }

        var body = command.Body;
        try
        {
            question.SetContent(
                body.SubjectKey,
                body.GradeLevelKey,
                body.Text,
                body.Options,
                body.CorrectIndex ?? -1,
                body.Explanation
            );
            if (body.IsActive is { } active)
            {
                if (active)
                {
                    question.Activate();
                }
                else
                {
                    question.Deactivate();
                }
            }
        }
        catch (DomainException ex)
        {
            return QuizBattleErrors.FromDomain(ex);
        }

        var text = question.Text;
        var id = question.Id;
        if (
            await executor.AnyAsync(
                db.QuizBattleQuestions.Where(q => q.Text == text && q.Id != id),
                cancellationToken
            )
        )
        {
            return QuizBattleErrors.QuestionDuplicate;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            return QuizBattleErrors.QuestionDuplicate;
        }

        return AdminQuestionMapping.ToDto(question);
    }
}

// ---------- Ngừng dùng ----------

public sealed record DeactivateQuizBattleQuestionCommand(Guid Id)
    : ICommand<Result<AdminQuizBattleQuestionDto>>;

public sealed class DeactivateQuizBattleQuestionCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor
) : ICommandHandler<DeactivateQuizBattleQuestionCommand, Result<AdminQuizBattleQuestionDto>>
{
    public async ValueTask<Result<AdminQuizBattleQuestionDto>> Handle(
        DeactivateQuizBattleQuestionCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var question = await executor.FirstOrDefaultAsync(
            db.QuizBattleQuestions.Where(q => q.Id == command.Id),
            cancellationToken
        );
        if (question is null)
        {
            return QuizBattleErrors.QuestionNotFound;
        }

        question.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return AdminQuestionMapping.ToDto(question);
    }
}
