using FluentValidation;
using Mediator;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Tutors.Public;

/// <summary>
/// Hồ sơ công khai = <c>Approved</c> và tài khoản không bị admin khoá. Mọi truy vấn công khai theo id đi qua đây; hồ sơ
/// khác trả 404 <c>tutor.not_found</c> (không lộ là hồ sơ có tồn tại nhưng chưa duyệt).
/// </summary>
internal static class PublicTutors
{
    public static IQueryable<PublicTutorRow> Query(IAppDbContext db, IUserDirectory users) =>
        from p in db.TutorProfiles
        where p.Status == TutorStatus.Approved
        join u in users.Users on p.UserId equals u.Id
        where !u.IsDisabled
        select new PublicTutorRow
        {
            Id = p.Id,
            FullName = u.FullName,
            Bio = p.Bio,
            HourlyRate = p.HourlyRate,
            TeachingMode = p.TeachingMode,
            Area = p.Area,
            YearsOfExperience = p.YearsOfExperience,
            IntroVideoUrl = p.IntroVideoUrl,
            RatingAverage = p.RatingAverage,
            ReviewCount = p.ReviewCount,
            AvatarKey = u.AvatarKey,
        };

    public static Task<bool> ExistsAsync(
        IAppDbContext db,
        IUserDirectory users,
        IQueryExecutor executor,
        Guid id,
        CancellationToken cancellationToken
    ) => executor.AnyAsync(Query(db, users).Where(t => t.Id == id), cancellationToken);
}

/// <summary>Dòng chiếu dạng member-init (không qua constructor) để EF lọc tiếp được theo thuộc tính.</summary>
internal sealed class PublicTutorRow
{
    public Guid Id { get; init; }

    public string FullName { get; init; } = string.Empty;

    public string? Bio { get; init; }

    public decimal HourlyRate { get; init; }

    public TeachingMode TeachingMode { get; init; }

    public string? Area { get; init; }

    public int YearsOfExperience { get; init; }

    public string? IntroVideoUrl { get; init; }

    public decimal RatingAverage { get; init; }

    public int ReviewCount { get; init; }

    public string? AvatarKey { get; init; }
}

/// <summary>Hồ sơ gia sư công khai: không có email, userId, bằng cấp hay trạng thái duyệt.</summary>
public sealed record PublicTutorProfileDto(
    Guid Id,
    string FullName,
    string? Bio,
    decimal HourlyRate,
    TeachingMode TeachingMode,
    string? Area,
    int YearsOfExperience,
    string? IntroVideoUrl,
    decimal RatingAverage,
    int ReviewCount,
    IReadOnlyList<TutorSubjectDto> Subjects,
    IReadOnlyList<AvailabilitySlotDto> Availability,
    string? AvatarUrl = null,
    DateTimeOffset? NextAvailableAt = null
);

/// <summary>Chi tiết công khai của một gia sư đã duyệt.</summary>
public sealed record GetPublicTutorProfileQuery(Guid TutorProfileId)
    : IQuery<Result<PublicTutorProfileDto>>;

public sealed class GetPublicTutorProfileQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    TimeProvider time,
    BookingSettings settings
) : IQueryHandler<GetPublicTutorProfileQuery, Result<PublicTutorProfileDto>>
{
    public async ValueTask<Result<PublicTutorProfileDto>> Handle(
        GetPublicTutorProfileQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var id = query.TutorProfileId;
        var row = await executor.FirstOrDefaultAsync(
            PublicTutors.Query(db, users).Where(t => t.Id == id),
            cancellationToken
        );
        if (row is null)
        {
            return TutorErrors.NotFound;
        }

        var subjects = await TutorSubjectLookup.LoadAsync(db, executor, [id], cancellationToken);
        var availability = await executor.ToListAsync(
            db.TutorAvailabilities.Where(a => a.TutorProfileId == id)
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new AvailabilitySlotDto(a.DayOfWeek, a.StartTime, a.EndTime)),
            cancellationToken
        );

        var next = await TutorNextAvailabilityLoader.LoadAsync(
            db,
            executor,
            [id],
            time.GetUtcNow(),
            settings,
            cancellationToken
        );

        return new PublicTutorProfileDto(
            row.Id,
            row.FullName,
            row.Bio,
            row.HourlyRate,
            row.TeachingMode,
            row.Area,
            row.YearsOfExperience,
            row.IntroVideoUrl,
            row.RatingAverage,
            row.ReviewCount,
            subjects.GetValueOrDefault(id) ?? [],
            availability,
            AvatarUrls.ForTutor(row.Id, row.AvatarKey),
            next.TryGetValue(id, out var nextAt) ? nextAt : null
        );
    }
}

/// <summary>
/// Một đánh giá trên trang công khai. Tên học viên đã che bớt (<see cref="DisplayName.Abbreviate"/>), không có id
/// học viên hay booking.
/// </summary>
public sealed record TutorReviewDto(
    Guid Id,
    string StudentName,
    int Rating,
    string? Comment,
    DateTimeOffset CreatedAt
);

/// <summary>Đánh giá của một gia sư đã duyệt, mới nhất trước.</summary>
public sealed record ListTutorReviewsQuery(
    Guid TutorProfileId,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<TutorReviewDto>>>;

public sealed class ListTutorReviewsQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<ListTutorReviewsQuery, Result<PagedResult<TutorReviewDto>>>
{
    public async ValueTask<Result<PagedResult<TutorReviewDto>>> Handle(
        ListTutorReviewsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var id = query.TutorProfileId;
        if (!await PublicTutors.ExistsAsync(db, users, executor, id, cancellationToken))
        {
            return TutorErrors.NotFound;
        }

        var rows =
            from r in db.Reviews
            where r.TutorProfileId == id
            // FK reviews.student_id → users (Restrict) nên luôn ghép được.
            join u in users.Users on r.StudentId equals u.Id
            orderby r.CreatedAt descending, r.Id descending
            select new ReviewRow(r.Id, u.FullName, r.Rating, r.Comment, r.CreatedAt);

        var page = await rows.ToPagedResultAsync(
            new PageRequest(query.Page, query.PageSize),
            executor,
            cancellationToken
        );

        // Họ tên đầy đủ chỉ nằm trong bộ nhớ máy chủ; ra API là tên đã che.
        var items = page
            .Items.Select(r => new TutorReviewDto(
                r.Id,
                DisplayName.Abbreviate(r.StudentName),
                r.Rating,
                r.Comment,
                r.CreatedAt
            ))
            .ToList();
        return new PagedResult<TutorReviewDto>(items, page.Page, page.PageSize, page.TotalCount);
    }

    private sealed record ReviewRow(
        Guid Id,
        string? StudentName,
        int Rating,
        string? Comment,
        DateTimeOffset CreatedAt
    );
}

/// <summary>Một khoảng gia sư đã có buổi học (chỉ thời gian, UTC).</summary>
public sealed record BusySlotDto(DateTimeOffset StartsAt, DateTimeOffset EndsAt);

/// <summary>
/// Các khoảng bận (buổi <c>Scheduled</c>, gồm cả lịch đang chờ gia sư xác nhận) giao với <c>[from, to)</c>; khoảng
/// truy vấn tối đa <see cref="MaxRangeDays"/> ngày. Không lộ học viên hay booking.
/// </summary>
public sealed record GetTutorBusySlotsQuery(
    Guid TutorProfileId,
    DateTimeOffset? From,
    DateTimeOffset? To
) : IQuery<Result<IReadOnlyList<BusySlotDto>>>
{
    public const int MaxRangeDays = 31;
}

public sealed class GetTutorBusySlotsQueryValidator : AbstractValidator<GetTutorBusySlotsQuery>
{
    public GetTutorBusySlotsQueryValidator()
    {
        RuleFor(x => x.From).NotNull().WithMessage(Messages.TutorBusyRangeRequired);
        RuleFor(x => x.To).NotNull().WithMessage(Messages.TutorBusyRangeRequired);
        RuleFor(x => x.To)
            .Must(
                (x, to) =>
                    to > x.From
                    && to - x.From <= TimeSpan.FromDays(GetTutorBusySlotsQuery.MaxRangeDays)
            )
            .When(x => x.From is not null && x.To is not null)
            .WithMessage(
                TutorValidation.Format(
                    Messages.TutorBusyRangeInvalid,
                    GetTutorBusySlotsQuery.MaxRangeDays
                )
            );
    }
}

public sealed class GetTutorBusySlotsQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<GetTutorBusySlotsQuery, Result<IReadOnlyList<BusySlotDto>>>
{
    public async ValueTask<Result<IReadOnlyList<BusySlotDto>>> Handle(
        GetTutorBusySlotsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var id = query.TutorProfileId;
        if (!await PublicTutors.ExistsAsync(db, users, executor, id, cancellationToken))
        {
            return TutorErrors.NotFound;
        }

        var from = query.From!.Value.ToUniversalTime();
        var to = query.To!.Value.ToUniversalTime();
        var slots = await executor.ToListAsync(
            db.BookingSessions.Where(s =>
                    s.TutorProfileId == id
                    && s.Status == SessionStatus.Scheduled
                    && s.StartsAt < to
                    && s.EndsAt > from
                )
                .OrderBy(s => s.StartsAt)
                .Select(s => new BusySlotDto(s.StartsAt, s.EndsAt)),
            cancellationToken
        );
        return slots;
    }
}
