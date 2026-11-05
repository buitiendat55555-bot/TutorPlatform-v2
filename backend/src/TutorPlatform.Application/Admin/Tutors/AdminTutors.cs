using FluentValidation;
using Mediator;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Admin.Tutors;

/// <summary>
/// Danh sách hồ sơ gia sư cho admin, lọc theo trạng thái (vd. <c>Pending</c> = hàng chờ duyệt), cũ nhất trước để
/// duyệt theo thứ tự nộp.
/// </summary>
public sealed record ListTutorProfilesQuery(
    TutorStatus? Status = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<AdminTutorSummaryDto>>>;

public sealed record AdminTutorSummaryDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    TutorStatus Status,
    decimal HourlyRate,
    TeachingMode TeachingMode,
    int SubjectCount,
    int CertificateCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public sealed class ListTutorProfilesQueryValidator : AbstractValidator<ListTutorProfilesQuery>
{
    public ListTutorProfilesQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum().WithMessage(Messages.TutorStatusInvalid);
    }
}

public sealed class ListTutorProfilesQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<ListTutorProfilesQuery, Result<PagedResult<AdminTutorSummaryDto>>>
{
    public async ValueTask<Result<PagedResult<AdminTutorSummaryDto>>> Handle(
        ListTutorProfilesQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);

        var profiles = db.TutorProfiles;
        if (query.Status is { } status)
        {
            profiles = profiles.Where(p => p.Status == status);
        }

        var rows =
            from p in profiles
            join u in users.Users on p.UserId equals u.Id
            orderby p.CreatedAt, p.Id
            select new AdminTutorSummaryDto(
                p.Id,
                p.UserId,
                u.FullName,
                u.Email,
                p.Status,
                p.HourlyRate,
                p.TeachingMode,
                db.TutorSubjects.Count(s => s.TutorProfileId == p.Id),
                db.TutorCertificates.Count(c => c.TutorProfileId == p.Id),
                p.CreatedAt,
                p.UpdatedAt
            );

        return await rows.ToPagedResultAsync(
            new PageRequest(query.Page, query.PageSize),
            executor,
            cancellationToken
        );
    }
}

/// <summary>Chi tiết hồ sơ gia sư cho admin duyệt (kèm bằng cấp, môn, lịch rảnh, họ tên/email).</summary>
public sealed record GetTutorProfileDetailQuery(Guid TutorProfileId)
    : IQuery<Result<AdminTutorDetailDto>>;

public sealed class GetTutorProfileDetailQueryHandler(
    ITutorProfileRepository profiles,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<GetTutorProfileDetailQuery, Result<AdminTutorDetailDto>>
{
    public async ValueTask<Result<AdminTutorDetailDto>> Handle(
        GetTutorProfileDetailQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var p = await profiles.GetByIdAsync(query.TutorProfileId, cancellationToken);
        if (p is null)
        {
            return TutorErrors.NotFound;
        }

        var account = (await users.GetByIdsAsync([p.UserId], cancellationToken)).GetValueOrDefault(
            p.UserId
        );

        return new AdminTutorDetailDto(
            p.Id,
            p.UserId,
            account?.FullName ?? string.Empty,
            account?.Email ?? string.Empty,
            p.Status,
            p.RejectionReason,
            p.HourlyRate,
            p.TeachingMode,
            p.Bio,
            p.YearsOfExperience,
            p.Area,
            p.IntroVideoUrl,
            p.RatingAverage,
            p.ReviewCount,
            await TutorProfileMapper.SubjectsAsync(p, db, executor, cancellationToken),
            TutorProfileMapper.Certificates(p),
            TutorProfileMapper.Availability(p),
            p.CreatedAt,
            p.UpdatedAt
        );
    }
}

/// <summary>Admin duyệt hồ sơ đang chờ (<c>Pending</c> → <c>Approved</c>); trạng thái khác → 409.</summary>
public sealed record ApproveTutorProfileCommand(Guid TutorProfileId) : ICommand<Result>;

public sealed class ApproveTutorProfileCommandHandler(
    ITutorProfileRepository profiles,
    IAppDbContext db,
    INotificationService notifications
) : ICommandHandler<ApproveTutorProfileCommand, Result>
{
    public async ValueTask<Result> Handle(
        ApproveTutorProfileCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var profile = await profiles.GetByIdAsync(command.TutorProfileId, cancellationToken);
        if (profile is null)
        {
            return TutorErrors.NotFound;
        }

        if (profile.Status != TutorStatus.Pending)
        {
            return TutorErrors.InvalidStatusForReview;
        }

        profile.Approve();
        notifications.Notify(
            profile.UserId,
            NotificationType.TutorProfileApproved,
            new NotificationArgs { TutorProfileId = profile.Id }
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Gia sư vừa sửa hồ sơ (hoặc admin khác vừa duyệt) trong lúc xem: tải lại rồi duyệt.
            return TutorErrors.ConcurrencyConflict;
        }

        return Result.Success();
    }
}

/// <summary>Admin từ chối hồ sơ đang chờ, bắt buộc lý do (gia sư sửa hồ sơ để nộp lại).</summary>
public sealed record RejectTutorProfileCommand(Guid TutorProfileId, string? Reason)
    : ICommand<Result>;

/// <summary>Body của <c>POST /api/admin/tutors/{id}/reject</c>.</summary>
public sealed record RejectTutorProfileRequest(string? Reason);

public sealed class RejectTutorProfileCommandValidator
    : AbstractValidator<RejectTutorProfileCommand>
{
    public RejectTutorProfileCommandValidator()
    {
        RuleFor(x => x.Reason)
            .Must(r =>
                !string.IsNullOrWhiteSpace(r)
                && r.Trim().Length <= TutorProfile.RejectionReasonMaxLength
            )
            .WithMessage(
                TutorValidation.Format(
                    Messages.RejectionReasonRequired,
                    TutorProfile.RejectionReasonMaxLength
                )
            );
    }
}

public sealed class RejectTutorProfileCommandHandler(
    ITutorProfileRepository profiles,
    IAppDbContext db,
    INotificationService notifications
) : ICommandHandler<RejectTutorProfileCommand, Result>
{
    public async ValueTask<Result> Handle(
        RejectTutorProfileCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var profile = await profiles.GetByIdAsync(command.TutorProfileId, cancellationToken);
        if (profile is null)
        {
            return TutorErrors.NotFound;
        }

        if (profile.Status != TutorStatus.Pending)
        {
            return TutorErrors.InvalidStatusForReview;
        }

        try
        {
            profile.Reject(command.Reason!);
        }
        catch (DomainException ex)
        {
            return TutorErrors.FromDomain(ex);
        }

        notifications.Notify(
            profile.UserId,
            NotificationType.TutorProfileRejected,
            new NotificationArgs { Reason = command.Reason, TutorProfileId = profile.Id }
        );

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Gia sư vừa sửa hồ sơ (hoặc admin khác vừa duyệt) trong lúc xem: tải lại rồi duyệt.
            return TutorErrors.ConcurrencyConflict;
        }

        return Result.Success();
    }
}
