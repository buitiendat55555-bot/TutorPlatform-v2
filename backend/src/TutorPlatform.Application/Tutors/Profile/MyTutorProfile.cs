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

namespace TutorPlatform.Application.Tutors.Profile;

/// <summary>Hồ sơ gia sư của người dùng hiện tại; chưa tạo → 404 <c>tutor.profile_not_found</c>.</summary>
public sealed record GetMyTutorProfileQuery : IQuery<Result<MyTutorProfileDto>>;

public sealed class GetMyTutorProfileQueryHandler(
    ITutorProfileRepository profiles,
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<GetMyTutorProfileQuery, Result<MyTutorProfileDto>>
{
    public async ValueTask<Result<MyTutorProfileDto>> Handle(
        GetMyTutorProfileQuery query,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            return TutorErrors.ProfileNotFound;
        }

        return await TutorProfileMapper.ToMyDtoAsync(profile, db, executor, cancellationToken);
    }
}

/// <summary>
/// Tạo hoặc cập nhật hồ sơ gia sư của chính mình (D12). Tạo mới ở trạng thái <c>Pending</c>; hồ sơ <c>Rejected</c>
/// được sửa ⇒ nộp lại (<c>Pending</c>); hồ sơ <c>Approved</c> giữ nguyên trạng thái.
/// </summary>
public sealed record UpsertMyTutorProfileCommand(
    decimal HourlyRate,
    TeachingMode TeachingMode,
    string? Bio,
    int YearsOfExperience,
    string? Area,
    string? IntroVideoUrl
) : ICommand<Result<UpsertTutorProfileResult>>;

/// <summary>Kết quả upsert: hồ sơ sau khi lưu và cờ cho biết vừa tạo mới (201) hay cập nhật (200).</summary>
public sealed record UpsertTutorProfileResult(MyTutorProfileDto Profile, bool Created);

public sealed class UpsertMyTutorProfileCommandValidator
    : AbstractValidator<UpsertMyTutorProfileCommand>
{
    public UpsertMyTutorProfileCommandValidator()
    {
        RuleFor(x => x.HourlyRate)
            .Must(r => r > 0 && r <= TutorProfile.MaxHourlyRate && decimal.Truncate(r) == r)
            .WithMessage(
                TutorValidation.Format(
                    Messages.TutorHourlyRateInvalid,
                    TutorValidation.Vnd(TutorProfile.MaxHourlyRate)
                )
            );
        RuleFor(x => x.TeachingMode).IsInEnum().WithMessage(Messages.TutorTeachingModeInvalid);
        RuleFor(x => x.Bio)
            .Must(b => b is null || b.Trim().Length <= TutorProfile.BioMaxLength)
            .WithMessage(
                TutorValidation.Format(Messages.TutorBioMaxLength, TutorProfile.BioMaxLength)
            );
        RuleFor(x => x.YearsOfExperience)
            .InclusiveBetween(0, TutorProfile.MaxYearsOfExperience)
            .WithMessage(
                TutorValidation.Format(
                    Messages.TutorExperienceRange,
                    TutorProfile.MaxYearsOfExperience
                )
            );
        RuleFor(x => x.Area)
            .Must(a => a is null || a.Trim().Length <= TutorProfile.AreaMaxLength)
            .WithMessage(
                TutorValidation.Format(Messages.TutorAreaMaxLength, TutorProfile.AreaMaxLength)
            );
        RuleFor(x => x.Area)
            .Must(a => !string.IsNullOrWhiteSpace(a))
            .When(x => x.TeachingMode is TeachingMode.Offline or TeachingMode.Both)
            .WithMessage(Messages.TutorAreaRequired);
        RuleFor(x => x.IntroVideoUrl)
            .Must(u =>
                string.IsNullOrWhiteSpace(u) || TutorProfile.IsAllowedIntroVideoUrl(u.Trim())
            )
            .WithMessage(
                TutorValidation.Format(
                    Messages.TutorIntroVideoInvalid,
                    TutorProfile.IntroVideoUrlMaxLength
                )
            );
    }
}

public sealed class UpsertMyTutorProfileCommandHandler(
    ITutorProfileRepository profiles,
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : ICommandHandler<UpsertMyTutorProfileCommand, Result<UpsertTutorProfileResult>>
{
    public async ValueTask<Result<UpsertTutorProfileResult>> Handle(
        UpsertMyTutorProfileCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        var created = profile is null;
        try
        {
            if (profile is null)
            {
                profile = TutorProfile.Create(
                    userId,
                    command.HourlyRate,
                    command.TeachingMode,
                    command.Bio,
                    command.YearsOfExperience,
                    command.Area
                );
                profile.SetIntroVideo(command.IntroVideoUrl);
                db.Add(profile);
            }
            else
            {
                profile.ChangeHourlyRate(command.HourlyRate);
                profile.UpdateDetails(
                    command.Bio,
                    command.YearsOfExperience,
                    command.TeachingMode,
                    command.Area
                );
                profile.SetIntroVideo(command.IntroVideoUrl);
                TutorValidation.ResubmitIfRejected(profile);
            }
        }
        catch (DomainException ex)
        {
            return TutorErrors.FromDomain(ex);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException) when (created)
        {
            // Hai PUT tạo hồ sơ song song: cả hai không thấy hồ sơ, index unique user_id chặn request đến sau.
            return TutorErrors.ProfileConflict;
        }
        catch (ConcurrencyConflictException)
        {
            // Hồ sơ vừa bị sửa song song (vd. admin duyệt, request PUT khác) — không ghi đè.
            return TutorErrors.ConcurrencyConflict;
        }

        var dto = await TutorProfileMapper.ToMyDtoAsync(profile, db, executor, cancellationToken);
        return new UpsertTutorProfileResult(dto, created);
    }
}
