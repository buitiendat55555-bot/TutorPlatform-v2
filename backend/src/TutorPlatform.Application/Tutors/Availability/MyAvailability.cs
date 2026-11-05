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

namespace TutorPlatform.Application.Tutors.Availability;

/// <summary>Lịch rảnh hằng tuần của gia sư hiện tại (giờ Việt Nam), sắp theo ngày rồi giờ bắt đầu.</summary>
public sealed record GetMyAvailabilityQuery : IQuery<Result<IReadOnlyList<AvailabilitySlotDto>>>;

public sealed class GetMyAvailabilityQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<GetMyAvailabilityQuery, Result<IReadOnlyList<AvailabilitySlotDto>>>
{
    public async ValueTask<Result<IReadOnlyList<AvailabilitySlotDto>>> Handle(
        GetMyAvailabilityQuery query,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var profileId = await executor.FirstOrDefaultAsync(
            db.TutorProfiles.Where(p => p.UserId == userId).Select(p => (Guid?)p.Id),
            cancellationToken
        );
        if (profileId is null)
        {
            return TutorErrors.ProfileNotFound;
        }

        var slots = await executor.ToListAsync(
            db.TutorAvailabilities.Where(a => a.TutorProfileId == profileId)
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new AvailabilitySlotDto(a.DayOfWeek, a.StartTime, a.EndTime)),
            cancellationToken
        );
        return slots;
    }
}

/// <summary>
/// Thay toàn bộ lịch rảnh hằng tuần (D2). Tập rỗng = tạm ngưng nhận lịch. Không đổi trạng thái duyệt.
/// </summary>
public sealed record ReplaceMyAvailabilityCommand(IReadOnlyList<AvailabilitySlotDto>? Slots)
    : ICommand<Result<IReadOnlyList<AvailabilitySlotDto>>>;

public sealed class ReplaceMyAvailabilityCommandValidator
    : AbstractValidator<ReplaceMyAvailabilityCommand>
{
    public ReplaceMyAvailabilityCommandValidator()
    {
        RuleFor(x => x.Slots)
            .NotNull()
            .WithMessage(Messages.AvailabilitySlotsRequired)
            .Must(s => s is null || s.Count <= TutorProfile.MaxAvailabilitySlots)
            .WithMessage(
                TutorValidation.Format(
                    Messages.AvailabilityTooMany,
                    TutorProfile.MaxAvailabilitySlots
                )
            )
            .Must(s => s is null || !HasOverlap(s))
            .WithMessage(Messages.AvailabilityOverlap);
        RuleForEach(x => x.Slots)
            .ChildRules(slot =>
            {
                slot.RuleFor(s => s.DayOfWeek)
                    .IsInEnum()
                    .WithMessage(Messages.AvailabilityDayInvalid);
                slot.RuleFor(s => s)
                    .Must(s => s.StartTime < s.EndTime && OnStep(s.StartTime) && OnStep(s.EndTime))
                    .OverridePropertyName("startTime")
                    .WithMessage(
                        TutorValidation.Format(
                            Messages.AvailabilitySlotInvalid,
                            TutorProfile.SlotStepMinutes
                        )
                    );
            })
            .When(x => x.Slots is not null);
    }

    private static bool OnStep(TimeOnly t) =>
        t.Second == 0
        && t.Millisecond == 0
        && t.Microsecond == 0
        && t.Nanosecond == 0
        && t.Minute % TutorProfile.SlotStepMinutes == 0;

    /// <summary>Hai khung cùng ngày giao nhau (chạm mép thì không tính).</summary>
    private static bool HasOverlap(IReadOnlyList<AvailabilitySlotDto> slots) =>
        slots
            .Where(s => s.StartTime < s.EndTime)
            .GroupBy(s => s.DayOfWeek)
            .Any(g =>
            {
                var ordered = g.OrderBy(s => s.StartTime).ToList();
                return ordered.Zip(ordered.Skip(1)).Any(p => p.Second.StartTime < p.First.EndTime);
            });
}

public sealed class ReplaceMyAvailabilityCommandHandler(
    ITutorProfileRepository profiles,
    IAppDbContext db,
    ICurrentUser currentUser
) : ICommandHandler<ReplaceMyAvailabilityCommand, Result<IReadOnlyList<AvailabilitySlotDto>>>
{
    public async ValueTask<Result<IReadOnlyList<AvailabilitySlotDto>>> Handle(
        ReplaceMyAvailabilityCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            return TutorErrors.ProfileNotFound;
        }

        try
        {
            profile.ReplaceAvailability(
                (command.Slots ?? []).Select(s => (s.DayOfWeek, s.StartTime, s.EndTime))
            );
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
            // PUT song song: bên đến sau không trộn khung rảnh với bên trước.
            return TutorErrors.ConcurrencyConflict;
        }

        return Result<IReadOnlyList<AvailabilitySlotDto>>.Success(
            TutorProfileMapper.Availability(profile)
        );
    }
}
