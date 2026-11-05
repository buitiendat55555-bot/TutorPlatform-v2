using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Tutors.Subjects;

/// <summary>Một cặp môn – cấp học trong yêu cầu thay tập môn dạy.</summary>
public sealed record TutorSubjectInput(Guid SubjectId, Guid GradeLevelId);

/// <summary>
/// Thay toàn bộ tập môn – cấp học gia sư dạy (1–20 cặp, không trùng). Môn phải đang hoạt động, cấp học phải tồn tại.
/// Hồ sơ <c>Rejected</c> ⇒ nộp lại (<c>Pending</c>). Trả danh sách mới.
/// </summary>
public sealed record SetMyTutorSubjectsCommand(IReadOnlyList<TutorSubjectInput>? Items)
    : ICommand<Result<IReadOnlyList<TutorSubjectDto>>>;

public sealed class SetMyTutorSubjectsCommandValidator
    : AbstractValidator<SetMyTutorSubjectsCommand>
{
    public const int MinItems = 1;

    public SetMyTutorSubjectsCommandValidator()
    {
        var countMessage = TutorValidation.Format(
            Messages.TutorSubjectsCount,
            MinItems,
            TutorProfile.MaxSubjects
        );
        RuleFor(x => x.Items)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage(countMessage)
            .Must(items => items!.Count is >= MinItems and <= TutorProfile.MaxSubjects)
            .WithMessage(countMessage)
            .Must(items => items!.Distinct().Count() == items!.Count)
            .WithMessage(Messages.TutorSubjectsDuplicate);
        RuleForEach(x => x.Items)
            .ChildRules(item =>
            {
                item.RuleFor(i => i.SubjectId).NotEmpty().WithMessage(Messages.SubjectIdRequired);
                item.RuleFor(i => i.GradeLevelId)
                    .NotEmpty()
                    .WithMessage(Messages.GradeLevelIdRequired);
            })
            .When(x => x.Items is not null);
    }
}

public sealed class SetMyTutorSubjectsCommandHandler(
    ITutorProfileRepository profiles,
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : ICommandHandler<SetMyTutorSubjectsCommand, Result<IReadOnlyList<TutorSubjectDto>>>
{
    public async ValueTask<Result<IReadOnlyList<TutorSubjectDto>>> Handle(
        SetMyTutorSubjectsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var items = command.Items ?? [];
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            return TutorErrors.ProfileNotFound;
        }

        var subjectIds = items.Select(i => i.SubjectId).Distinct().ToList();
        var activeSubjects = await executor.CountAsync(
            db.Subjects.Where(s => subjectIds.Contains(s.Id) && s.IsActive),
            cancellationToken
        );
        if (activeSubjects != subjectIds.Count)
        {
            return TutorErrors.SubjectNotFound;
        }

        var gradeIds = items.Select(i => i.GradeLevelId).Distinct().ToList();
        var grades = await executor.CountAsync(
            db.GradeLevels.Where(g => gradeIds.Contains(g.Id)),
            cancellationToken
        );
        if (grades != gradeIds.Count)
        {
            return TutorErrors.GradeLevelNotFound;
        }

        try
        {
            profile.ReplaceSubjects(items.Select(i => (i.SubjectId, i.GradeLevelId)));
            TutorValidation.ResubmitIfRejected(profile);
        }
        catch (DomainException ex)
        {
            return TutorErrors.FromDomain(ex);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return TutorErrors.ConcurrencyConflict;
        }

        return Result<IReadOnlyList<TutorSubjectDto>>.Success(
            await TutorProfileMapper.SubjectsAsync(profile, db, executor, cancellationToken)
        );
    }
}
