using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// Cổng truy cập dữ liệu cho use case. Chỉ lộ <see cref="IQueryable{T}"/> theo từng tập entity (bổ sung khi
/// có entity mới), thêm/xoá và lưu — không lộ kiểu của EF Core. Truy vấn async đi qua <see cref="IQueryExecutor"/>.
/// </summary>
public interface IAppDbContext
{
    IQueryable<Subject> Subjects { get; }

    IQueryable<GradeLevel> GradeLevels { get; }

    IQueryable<StudentProfile> StudentProfiles { get; }

    IQueryable<TutorProfile> TutorProfiles { get; }

    /// <summary>Chỉ để truy vấn/lọc; thêm/xoá đi qua <see cref="TutorProfile.AddSubject"/>.</summary>
    IQueryable<TutorSubject> TutorSubjects { get; }

    void Add<TEntity>(TEntity entity)
        where TEntity : class;

    void Remove<TEntity>(TEntity entity)
        where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
