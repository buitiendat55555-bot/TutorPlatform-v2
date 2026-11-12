using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Ai.Documents;

/// <summary>
/// Quyền đọc tài liệu: của chính mình, hoặc gắn buổi học đã thanh toán và còn hiệu lực (Pending, Confirmed, Completed) mà mình là học viên/gia sư. Truy vấn trả <see cref="IQueryable{T}"/>
/// để lọc NGAY TRONG SQL (RAG tính tập được phép trước rồi mới tìm vector — không lộ đoạn của người khác qua top-k).
/// </summary>
public sealed class DocumentAccess(IAppDbContext db, IQueryExecutor executor)
{
    public IQueryable<LearningDocument> Readable(Guid userId) =>
        db.LearningDocuments.Where(d =>
            d.OwnerId == userId
            || (
                d.BookingId != null
                && (
                    from b in db.Bookings
                    join p in db.TutorProfiles on b.TutorProfileId equals p.Id
                    where
                        b.Id == d.BookingId
                        && (b.StudentId == userId || p.UserId == userId)
                        && (
                            b.Status == BookingStatus.Pending
                            || b.Status == BookingStatus.Confirmed
                            || b.Status == BookingStatus.Completed
                        )
                    select b.Id
                ).Any()
            )
        );

    /// <summary>Tài liệu mình xoá được: do mình tải, hoặc gắn buổi học mà mình là gia sư.</summary>
    public IQueryable<LearningDocument> Deletable(Guid userId) =>
        db.LearningDocuments.Where(d =>
            d.OwnerId == userId
            || (
                d.BookingId != null
                && (
                    from b in db.Bookings
                    join p in db.TutorProfiles on b.TutorProfileId equals p.Id
                    where b.Id == d.BookingId && p.UserId == userId
                    select b.Id
                ).Any()
            )
        );

    /// <summary>Mình là học viên/gia sư của buổi học này, và buổi đã thanh toán còn hiệu lực (Pending, Confirmed, Completed; không phải AwaitingPayment, Rejected, Cancelled, Expired).</summary>
    public Task<bool> IsActiveBookingMemberAsync(
        Guid userId,
        Guid bookingId,
        CancellationToken cancellationToken
    ) =>
        executor.AnyAsync(
            from b in db.Bookings
            join p in db.TutorProfiles on b.TutorProfileId equals p.Id
            where
                b.Id == bookingId
                && (b.StudentId == userId || p.UserId == userId)
                && (
                    b.Status == BookingStatus.Pending
                    || b.Status == BookingStatus.Confirmed
                    || b.Status == BookingStatus.Completed
                )
            select b.Id,
            cancellationToken
        );

    public static LearningDocumentDto ToDto(LearningDocument d, Guid userId, bool canDelete) =>
        new(
            d.Id,
            d.Title,
            d.Kind,
            d.Status,
            d.ErrorCode,
            d.FileName,
            d.SizeBytes,
            d.PageCount,
            d.ChunkCount,
            d.BookingId,
            d.OwnerId == userId,
            canDelete,
            d.CreatedAt,
            d.ProcessedAt
        );
}
