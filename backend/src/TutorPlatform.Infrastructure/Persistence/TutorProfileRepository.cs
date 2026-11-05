using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// Nạp trọn aggregate <see cref="TutorProfile"/> (theo dõi thay đổi). Tách truy vấn (split query) để ba tập con
/// (môn ≤ 20, bằng cấp ≤ 10, khung rảnh ≤ 50) không nhân chéo số dòng.
/// </summary>
public sealed class TutorProfileRepository(AppDbContext db) : ITutorProfileRepository
{
    public Task<TutorProfile?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    ) => Aggregate().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public Task<TutorProfile?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) => Aggregate().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    /// <summary>
    /// <c>FOR NO KEY UPDATE</c> (không phải <c>FOR UPDATE</c>): INSERT vào <c>reviews</c> giữ khoá <c>KEY SHARE</c> trên
    /// dòng gia sư (khoá ngoại); <c>FOR UPDATE</c> xung đột với khoá đó nên hai giao dịch đánh giá song song có thể
    /// deadlock, còn <c>NO KEY UPDATE</c> thì không mà vẫn tuần tự hoá các lần tính lại điểm của cùng gia sư.
    /// </summary>
    public async Task<TutorProfile?> GetForRatingUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        // Không ghép thêm toán tử LINQ để câu SQL giữ nguyên mệnh đề khoá. xmin là cột hệ thống (không nằm trong *) nhưng là
        // concurrency token nên phải chọn kèm; đọc sau khi đã khoá dòng nên luôn là phiên bản mới nhất.
        var rows = await db
            .TutorProfiles.FromSql(
                $"SELECT *, xmin FROM tutor_profiles WHERE id = {id} FOR NO KEY UPDATE"
            )
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    private IQueryable<TutorProfile> Aggregate() =>
        db
            .TutorProfiles.Include(p => p.Subjects)
            .Include(p => p.Certificates)
            .Include(p => p.Availability)
            .AsSplitQuery();
}
