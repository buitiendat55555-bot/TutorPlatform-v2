using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Withdrawals;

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

    /// <summary>Chỉ để truy vấn; thêm/xoá qua <see cref="TutorProfile.AddCertificate"/>.</summary>
    IQueryable<TutorCertificate> TutorCertificates { get; }

    /// <summary>Chỉ để truy vấn; thay qua <see cref="TutorProfile.ReplaceAvailability"/>.</summary>
    IQueryable<TutorAvailability> TutorAvailabilities { get; }

    IQueryable<Booking> Bookings { get; }

    /// <summary>Chỉ để truy vấn (vd. kiểm trùng lịch); đổi trạng thái qua <see cref="Booking"/>.</summary>
    IQueryable<BookingSession> BookingSessions { get; }

    IQueryable<Review> Reviews { get; }

    /// <summary>Chỉ để truy vấn; số dư chỉ đổi qua <c>ILedgerService</c>.</summary>
    IQueryable<LedgerAccount> LedgerAccounts { get; }

    /// <summary>Chỉ để truy vấn; ghi qua <c>ILedgerService</c>.</summary>
    IQueryable<Journal> Journals { get; }

    /// <summary>Chỉ để truy vấn (bất biến).</summary>
    IQueryable<LedgerEntry> LedgerEntries { get; }

    IQueryable<Payment> Payments { get; }

    IQueryable<Withdrawal> Withdrawals { get; }

    IQueryable<SessionDispute> SessionDisputes { get; }

    void Add<TEntity>(TEntity entity)
        where TEntity : class;

    void Remove<TEntity>(TEntity entity)
        where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
