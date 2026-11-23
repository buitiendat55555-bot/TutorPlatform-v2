using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Bookings.Queries;

/// <summary>
/// Chi tiết lịch đặt: chỉ học viên, gia sư của booking hoặc Admin; người khác nhận 404 <c>booking.not_found</c>
/// (không lộ sự tồn tại).
/// </summary>
public sealed record GetBookingQuery(Guid BookingId) : IQuery<Result<BookingDto>>;

public sealed class GetBookingQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    BookingSettings settings
) : IQueryHandler<GetBookingQuery, Result<BookingDto>>
{
    public async ValueTask<Result<BookingDto>> Handle(
        GetBookingQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var loaded = await BookingReader.LoadAsync(
            db,
            users,
            executor,
            query.BookingId,
            timeProvider.GetUtcNow(),
            settings.Policy,
            cancellationToken
        );
        if (loaded is not { } found)
        {
            return BookingErrors.NotFound;
        }

        var isParty = found.Row.StudentId == userId || found.Row.TutorUserId == userId;
        return isParty || currentUser.IsInRole(Roles.Admin) ? found.Dto : BookingErrors.NotFound;
    }
}

/// <summary>
/// Lịch đặt của tôi, mới nhất trước. <see cref="As"/> = <c>student</c> | <c>tutor</c>; bỏ trống thì theo vai trò
/// (Tutor → tutor, còn lại → student). <c>tutor</c> cần vai trò Tutor (403) và hồ sơ gia sư (404).
/// </summary>
public sealed record ListMyBookingsQuery(
    string? As,
    BookingStatus? Status,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<BookingSummaryDto>>>
{
    public const string AsStudent = "student";
    public const string AsTutor = "tutor";
}

public sealed class ListMyBookingsQueryValidator : AbstractValidator<ListMyBookingsQuery>
{
    public ListMyBookingsQueryValidator()
    {
        RuleFor(x => x.As)
            .Must(a =>
                a is null
                || string.Equals(
                    a,
                    ListMyBookingsQuery.AsStudent,
                    StringComparison.OrdinalIgnoreCase
                )
                || string.Equals(a, ListMyBookingsQuery.AsTutor, StringComparison.OrdinalIgnoreCase)
            )
            .WithMessage(Messages.BookingListAsInvalid);
        RuleFor(x => x.Status).IsInEnum().WithMessage(Messages.BookingStatusInvalid);
    }
}

public sealed class ListMyBookingsQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    BookingSettings settings
) : IQueryHandler<ListMyBookingsQuery, Result<PagedResult<BookingSummaryDto>>>
{
    public async ValueTask<Result<PagedResult<BookingSummaryDto>>> Handle(
        ListMyBookingsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var asTutor = query.As is null
            ? currentUser.IsInRole(Roles.Tutor)
            : string.Equals(
                query.As,
                ListMyBookingsQuery.AsTutor,
                StringComparison.OrdinalIgnoreCase
            );

        var now = timeProvider.GetUtcNow();
        var rows = BookingReader.Rows(db, users, now);
        if (asTutor)
        {
            if (!currentUser.IsInRole(Roles.Tutor))
            {
                return BookingErrors.TutorRoleRequired;
            }

            var profileId = await executor.FirstOrDefaultAsync(
                db.TutorProfiles.Where(p => p.UserId == userId).Select(p => (Guid?)p.Id),
                cancellationToken
            );
            if (profileId is not { } tutorId)
            {
                return TutorErrors.ProfileNotFound;
            }

            rows = rows.Where(r => r.TutorId == tutorId);
        }
        else
        {
            rows = rows.Where(r => r.StudentId == userId);
        }

        if (query.Status is { } status)
        {
            rows = rows.Where(r => r.Status == status);
        }

        var page = await rows.OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );

        var items = page
            .Items.Select(r => new BookingSummaryDto(
                r.Id,
                r.Type,
                r.Mode,
                r.Status,
                asTutor ? r.StudentName : r.TutorName,
                r.SubjectName,
                r.GradeLevelName,
                r.NextSessionStartsAt,
                r.SessionCount,
                r.TotalAmount,
                r.CreatedAt,
                r.HasReview,
                r.NextSessionId,
                r.NextSessionEndsAt,
                BookingReader.PaymentExpiresAt(r.Status, r.CreatedAt, settings.Policy),
                BookingReader.CancellableUntil(r.Status, r.NextUpcomingStartsAt, settings.Policy),
                asTutor
                    ? AvatarUrls.ForUser(r.StudentId, r.StudentAvatarKey)
                    : AvatarUrls.ForTutor(r.TutorId, r.TutorAvatarKey),
                r.DiscountAmount,
                r.CouponCode
            ))
            .ToList();
        return new PagedResult<BookingSummaryDto>(items, page.Page, page.PageSize, page.TotalCount);
    }
}
