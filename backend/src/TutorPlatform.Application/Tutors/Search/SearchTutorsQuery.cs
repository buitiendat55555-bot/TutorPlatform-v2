using FluentValidation;
using Mediator;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Querying;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Tutors.Search;

/// <summary>
/// Tìm gia sư công khai (D13): chỉ hồ sơ <c>Approved</c> của tài khoản không bị admin khoá. Lọc theo môn, cấp học,
/// khoảng học phí, điểm đánh giá tối thiểu, hình thức (<c>Online</c> khớp Online|Both, <c>Offline</c> khớp Offline|Both,
/// <c>Both</c> chỉ khớp Both), khu vực và từ khoá (<c>ILIKE</c> trên họ tên/giới thiệu, ký tự đại diện được thoát).
/// Sắp xếp xem <see cref="TutorSort"/>; luôn có khoá phụ <c>id</c> nên phân trang không lặp/sót.
/// </summary>
public sealed record SearchTutorsQuery(
    Guid? SubjectId = null,
    Guid? GradeLevelId = null,
    decimal? MinRate = null,
    decimal? MaxRate = null,
    decimal? MinRating = null,
    TeachingMode? Mode = null,
    string? Area = null,
    string? Q = null,
    string? Sort = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<TutorSummaryDto>>>;

/// <summary>Một gia sư trong kết quả tìm kiếm — không có email/userId.</summary>
public sealed record TutorSummaryDto(
    Guid Id,
    string FullName,
    string? Bio,
    decimal HourlyRate,
    TeachingMode TeachingMode,
    string? Area,
    int YearsOfExperience,
    decimal RatingAverage,
    int ReviewCount,
    IReadOnlyList<TutorSubjectDto> Subjects
);

/// <summary>Các kiểu sắp xếp của tìm kiếm gia sư (giá trị tham số <c>sort</c>).</summary>
public static class TutorSort
{
    /// <summary>Mặc định: điểm đánh giá giảm dần, rồi số đánh giá giảm dần.</summary>
    public const string Rating = "rating";
    public const string PriceAsc = "price_asc";
    public const string PriceDesc = "price_desc";

    /// <summary>Số năm kinh nghiệm giảm dần.</summary>
    public const string Experience = "experience";

    /// <summary>Hồ sơ tạo gần nhất trước.</summary>
    public const string Newest = "newest";

    public static IReadOnlyList<string> All { get; } =
    [Rating, PriceAsc, PriceDesc, Experience, Newest];

    public static bool IsValid(string? sort) =>
        string.IsNullOrWhiteSpace(sort)
        || All.Contains(sort.Trim(), StringComparer.OrdinalIgnoreCase);
}

public sealed class SearchTutorsQueryValidator : AbstractValidator<SearchTutorsQuery>
{
    public const int KeywordMaxLength = 100;
    public const decimal MaxRatingFilter = 5m;

    public SearchTutorsQueryValidator()
    {
        var rateMessage = TutorValidation.Format(
            Messages.TutorSearchRateInvalid,
            TutorValidation.Vnd(TutorProfile.MaxHourlyRate)
        );
        RuleFor(x => x.MinRate)
            .InclusiveBetween(0m, TutorProfile.MaxHourlyRate)
            .When(x => x.MinRate is not null)
            .WithMessage(rateMessage);
        RuleFor(x => x.MaxRate)
            .InclusiveBetween(0m, TutorProfile.MaxHourlyRate)
            .When(x => x.MaxRate is not null)
            .WithMessage(rateMessage);
        RuleFor(x => x.MinRate)
            .Must((x, min) => min is null || x.MaxRate is null || min <= x.MaxRate)
            .WithMessage(Messages.TutorSearchRateRange);
        RuleFor(x => x.MinRating)
            .InclusiveBetween(0m, MaxRatingFilter)
            .When(x => x.MinRating is not null)
            .WithMessage(Messages.TutorSearchMinRatingRange);
        RuleFor(x => x.Mode).IsInEnum().WithMessage(Messages.TutorTeachingModeInvalid);
        RuleFor(x => x.Area)
            .Must(a => a is null || a.Trim().Length <= TutorProfile.AreaMaxLength)
            .WithMessage(
                TutorValidation.Format(Messages.TutorSearchAreaTooLong, TutorProfile.AreaMaxLength)
            );
        RuleFor(x => x.Q)
            .Must(q => q is null || q.Trim().Length <= KeywordMaxLength)
            .WithMessage(
                TutorValidation.Format(Messages.TutorSearchKeywordTooLong, KeywordMaxLength)
            );
        RuleFor(x => x.Sort)
            .Must(TutorSort.IsValid)
            .WithMessage(
                TutorValidation.Format(
                    Messages.TutorSearchSortInvalid,
                    string.Join(", ", TutorSort.All)
                )
            );
    }
}

public sealed class SearchTutorsQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<SearchTutorsQuery, Result<PagedResult<TutorSummaryDto>>>
{
    public async ValueTask<Result<PagedResult<TutorSummaryDto>>> Handle(
        SearchTutorsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);

        var profiles = FilterProfiles(query);

        var rows =
            from p in profiles
            join u in users.Users on p.UserId equals u.Id
            where !u.IsDisabled
            select new { Profile = p, u.FullName };

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var pattern = TextSearch.ContainsPattern(query.Q.Trim());
            rows = rows.Where(r =>
                TextSearch.ILike(r.FullName, pattern) || TextSearch.ILike(r.Profile.Bio, pattern)
            );
        }

        var sorted = (query.Sort?.Trim().ToLowerInvariant() ?? TutorSort.Rating) switch
        {
            TutorSort.PriceAsc => rows.OrderBy(r => r.Profile.HourlyRate),
            TutorSort.PriceDesc => rows.OrderByDescending(r => r.Profile.HourlyRate),
            TutorSort.Experience => rows.OrderByDescending(r => r.Profile.YearsOfExperience),
            TutorSort.Newest => rows.OrderByDescending(r => r.Profile.CreatedAt),
            _ => rows.OrderByDescending(r => r.Profile.RatingAverage)
                .ThenByDescending(r => r.Profile.ReviewCount),
        };

        var projected = sorted
            .ThenBy(r => r.Profile.Id)
            .Select(r => new SummaryRow(
                r.Profile.Id,
                r.FullName,
                // Chỉ đọc đủ để rút gọn, không kéo cả 4000 ký tự giới thiệu cho mỗi dòng.
                r.Profile.Bio != null
                && r.Profile.Bio.Length > TutorBio.SummaryLength + 1
                    ? r.Profile.Bio.Substring(0, TutorBio.SummaryLength + 1)
                    : r.Profile.Bio,
                r.Profile.HourlyRate,
                r.Profile.TeachingMode,
                r.Profile.Area,
                r.Profile.YearsOfExperience,
                r.Profile.RatingAverage,
                r.Profile.ReviewCount
            ));

        var page = await projected.ToPagedResultAsync(
            new PageRequest(query.Page, query.PageSize),
            executor,
            cancellationToken
        );

        // Một truy vấn cho môn/cấp của cả trang (tránh N+1).
        var subjectsByTutor = await TutorSubjectLookup.LoadAsync(
            db,
            executor,
            page.Items.Select(i => i.Id).ToList(),
            cancellationToken
        );

        var items = page
            .Items.Select(i => new TutorSummaryDto(
                i.Id,
                i.FullName,
                TutorBio.Summarize(i.Bio),
                i.HourlyRate,
                i.TeachingMode,
                i.Area,
                i.YearsOfExperience,
                i.RatingAverage,
                i.ReviewCount,
                subjectsByTutor.GetValueOrDefault(i.Id) ?? []
            ))
            .ToList();

        return new PagedResult<TutorSummaryDto>(items, page.Page, page.PageSize, page.TotalCount);
    }

    private IQueryable<TutorProfile> FilterProfiles(SearchTutorsQuery query)
    {
        var profiles = db.TutorProfiles.Where(p => p.Status == TutorStatus.Approved);
        if (query.SubjectId is not null || query.GradeLevelId is not null)
        {
            var subjects = db.TutorSubjects;
            if (query.SubjectId is { } subjectId)
            {
                subjects = subjects.Where(s => s.SubjectId == subjectId);
            }

            if (query.GradeLevelId is { } gradeLevelId)
            {
                subjects = subjects.Where(s => s.GradeLevelId == gradeLevelId);
            }

            // Cùng một cặp môn–cấp phải khớp cả hai điều kiện (không ghép "môn A cấp X" với "môn B cấp Y").
            profiles = profiles.Where(p => subjects.Any(s => s.TutorProfileId == p.Id));
        }

        if (query.MinRate is { } minRate)
        {
            profiles = profiles.Where(p => p.HourlyRate >= minRate);
        }

        if (query.MaxRate is { } maxRate)
        {
            profiles = profiles.Where(p => p.HourlyRate <= maxRate);
        }

        if (query.MinRating is { } minRating)
        {
            profiles = profiles.Where(p => p.RatingAverage >= minRating);
        }

        profiles = query.Mode switch
        {
            TeachingMode.Online => profiles.Where(p =>
                p.TeachingMode == TeachingMode.Online || p.TeachingMode == TeachingMode.Both
            ),
            TeachingMode.Offline => profiles.Where(p =>
                p.TeachingMode == TeachingMode.Offline || p.TeachingMode == TeachingMode.Both
            ),
            TeachingMode.Both => profiles.Where(p => p.TeachingMode == TeachingMode.Both),
            _ => profiles,
        };

        if (!string.IsNullOrWhiteSpace(query.Area))
        {
            var areaPattern = TextSearch.ContainsPattern(query.Area.Trim());
            profiles = profiles.Where(p => TextSearch.ILike(p.Area, areaPattern));
        }

        return profiles;
    }

    private sealed record SummaryRow(
        Guid Id,
        string FullName,
        string? Bio,
        decimal HourlyRate,
        TeachingMode TeachingMode,
        string? Area,
        int YearsOfExperience,
        decimal RatingAverage,
        int ReviewCount
    );
}
