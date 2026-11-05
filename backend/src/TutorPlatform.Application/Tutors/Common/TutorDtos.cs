using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Tutors.Common;

/// <summary>Một cặp môn – cấp học gia sư dạy (kèm tên để hiển thị).</summary>
public sealed record TutorSubjectDto(
    Guid SubjectId,
    string SubjectName,
    Guid GradeLevelId,
    string GradeLevelName
);

/// <summary>Thông tin bằng cấp (không có khoá lưu trữ; file tải qua endpoint có phân quyền).</summary>
public sealed record TutorCertificateDto(
    Guid Id,
    string Title,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset UploadedAt
);

/// <summary>Khung rảnh hằng tuần theo giờ Việt Nam.</summary>
public sealed record AvailabilitySlotDto(DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime);

/// <summary>Hồ sơ gia sư của chính người dùng (kèm trạng thái duyệt, lý do từ chối, bằng cấp).</summary>
public sealed record MyTutorProfileDto(
    Guid Id,
    TutorStatus Status,
    string? RejectionReason,
    decimal HourlyRate,
    TeachingMode TeachingMode,
    string? Bio,
    int YearsOfExperience,
    string? Area,
    string? IntroVideoUrl,
    decimal RatingAverage,
    int ReviewCount,
    IReadOnlyList<TutorSubjectDto> Subjects,
    IReadOnlyList<TutorCertificateDto> Certificates,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

/// <summary>Hồ sơ gia sư cho admin duyệt: thêm họ tên/email tài khoản và lịch rảnh.</summary>
public sealed record AdminTutorDetailDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    TutorStatus Status,
    string? RejectionReason,
    decimal HourlyRate,
    TeachingMode TeachingMode,
    string? Bio,
    int YearsOfExperience,
    string? Area,
    string? IntroVideoUrl,
    decimal RatingAverage,
    int ReviewCount,
    IReadOnlyList<TutorSubjectDto> Subjects,
    IReadOnlyList<TutorCertificateDto> Certificates,
    IReadOnlyList<AvailabilitySlotDto> Availability,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

/// <summary>Ánh xạ aggregate <see cref="TutorProfile"/> sang DTO (thủ công, không AutoMapper).</summary>
internal static class TutorProfileMapper
{
    public static async Task<IReadOnlyList<TutorSubjectDto>> SubjectsAsync(
        TutorProfile profile,
        IAppDbContext db,
        IQueryExecutor executor,
        CancellationToken cancellationToken
    )
    {
        if (profile.Subjects.Count == 0)
        {
            return [];
        }

        var subjectIds = profile.Subjects.Select(s => s.SubjectId).Distinct().ToList();
        var gradeIds = profile.Subjects.Select(s => s.GradeLevelId).Distinct().ToList();
        var subjects = await executor.ToListAsync(
            db.Subjects.Where(s => subjectIds.Contains(s.Id)).Select(s => new { s.Id, s.Name }),
            cancellationToken
        );
        var grades = await executor.ToListAsync(
            db.GradeLevels.Where(g => gradeIds.Contains(g.Id))
                .Select(g => new
                {
                    g.Id,
                    g.Name,
                    g.SortOrder,
                }),
            cancellationToken
        );
        var subjectNames = subjects.ToDictionary(s => s.Id, s => s.Name);
        var gradeById = grades.ToDictionary(g => g.Id);

        return profile
            .Subjects.Select(s => new
            {
                Dto = new TutorSubjectDto(
                    s.SubjectId,
                    subjectNames.GetValueOrDefault(s.SubjectId, string.Empty),
                    s.GradeLevelId,
                    gradeById.TryGetValue(s.GradeLevelId, out var g) ? g.Name : string.Empty
                ),
                GradeOrder = gradeById.TryGetValue(s.GradeLevelId, out var go)
                    ? go.SortOrder
                    : int.MaxValue,
            })
            .OrderBy(x => x.Dto.SubjectName, StringComparer.Ordinal)
            .ThenBy(x => x.GradeOrder)
            .Select(x => x.Dto)
            .ToList();
    }

    public static IReadOnlyList<TutorCertificateDto> Certificates(TutorProfile profile) =>
        profile.Certificates.OrderBy(c => c.UploadedAt).ThenBy(c => c.Id).Select(ToDto).ToList();

    public static TutorCertificateDto ToDto(TutorCertificate c) =>
        new(c.Id, c.Title, c.FileName, c.ContentType, c.SizeBytes, c.UploadedAt);

    public static IReadOnlyList<AvailabilitySlotDto> Availability(TutorProfile profile) =>
        profile
            .Availability.OrderBy(a => a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .Select(a => new AvailabilitySlotDto(a.DayOfWeek, a.StartTime, a.EndTime))
            .ToList();

    public static async Task<MyTutorProfileDto> ToMyDtoAsync(
        TutorProfile p,
        IAppDbContext db,
        IQueryExecutor executor,
        CancellationToken cancellationToken
    ) =>
        new(
            p.Id,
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
            await SubjectsAsync(p, db, executor, cancellationToken),
            Certificates(p),
            p.CreatedAt,
            p.UpdatedAt
        );
}
