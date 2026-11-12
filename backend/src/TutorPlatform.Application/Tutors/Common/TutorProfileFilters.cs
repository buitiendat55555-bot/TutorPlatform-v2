using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Querying;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Tutors.Common;

/// <summary>
/// Bộ lọc hồ sơ gia sư công khai dùng chung cho tìm kiếm và gợi ý bằng AI (D13): chỉ <c>Approved</c>; môn/cấp phải khớp
/// CÙNG một cặp; học phí, điểm tối thiểu, hình thức (<c>Online</c> khớp Online|Both, <c>Offline</c> khớp Offline|Both,
/// <c>Both</c> chỉ khớp Both) và khu vực (<c>ILIKE</c>, ký tự đại diện được thoát). Không xét tài khoản bị khoá — bên gọi ghép
/// với <see cref="IUserDirectory"/>.
/// </summary>
internal static class TutorProfileFilters
{
    public static IQueryable<TutorProfile> Apply(
        IAppDbContext db,
        Guid? subjectId,
        Guid? gradeLevelId,
        decimal? minRate,
        decimal? maxRate,
        decimal? minRating,
        TeachingMode? mode,
        string? area
    )
    {
        var profiles = db.TutorProfiles.Where(p => p.Status == TutorStatus.Approved);
        if (subjectId is not null || gradeLevelId is not null)
        {
            var subjects = db.TutorSubjects;
            if (subjectId is { } sid)
            {
                subjects = subjects.Where(s => s.SubjectId == sid);
            }

            if (gradeLevelId is { } gid)
            {
                subjects = subjects.Where(s => s.GradeLevelId == gid);
            }

            // Cùng một cặp môn–cấp phải khớp cả hai điều kiện (không ghép "môn A cấp X" với "môn B cấp Y").
            profiles = profiles.Where(p => subjects.Any(s => s.TutorProfileId == p.Id));
        }

        if (minRate is { } lo)
        {
            profiles = profiles.Where(p => p.HourlyRate >= lo);
        }

        if (maxRate is { } hi)
        {
            profiles = profiles.Where(p => p.HourlyRate <= hi);
        }

        if (minRating is { } rating)
        {
            profiles = profiles.Where(p => p.RatingAverage >= rating);
        }

        profiles = mode switch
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

        if (!string.IsNullOrWhiteSpace(area))
        {
            var areaPattern = TextSearch.ContainsPattern(area.Trim());
            profiles = profiles.Where(p => TextSearch.ILike(p.Area, areaPattern));
        }

        return profiles;
    }
}
