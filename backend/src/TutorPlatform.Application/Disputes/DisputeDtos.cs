using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Disputes;

namespace TutorPlatform.Application.Disputes;

/// <summary>
/// Khiếu nại kèm buổi học, lịch đặt, hai bên và số tiền buổi (VND) — cho học viên vừa mở và cho admin xử lý.
/// </summary>
public sealed record DisputeDto(
    Guid Id,
    Guid BookingId,
    Guid SessionId,
    DateTimeOffset SessionStartsAt,
    DateTimeOffset SessionEndsAt,
    decimal Amount,
    PayoutStatus PayoutStatus,
    Guid StudentId,
    string StudentName,
    Guid TutorId,
    string TutorName,
    string Reason,
    DisputeStatus Status,
    string? ResolutionNote,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset CreatedAt
);

/// <summary>Body của <c>POST /api/bookings/{id}/sessions/{sessionId}/dispute</c>.</summary>
public sealed record OpenDisputeRequest(string? Reason);

/// <summary>Body của <c>POST /api/admin/disputes/{id}/resolve</c>: <c>action</c> = <c>release</c> | <c>refund</c>.</summary>
public sealed record ResolveDisputeRequest(string? Action, string? Note);

internal static class DisputeReader
{
    /// <summary>
    /// Chiếu <paramref name="disputes"/> (đã lọc) thành DTO, mới nhất trước. Lọc/sắp xếp trước khi chiếu vì DTO dựng
    /// bằng constructor (EF không dịch truy cập thuộc tính của nó).
    /// </summary>
    public static IQueryable<DisputeDto> Rows(
        IQueryable<SessionDispute> disputes,
        IAppDbContext db,
        IUserDirectory users
    ) =>
        from d in disputes
        join s in db.BookingSessions on d.SessionId equals s.Id
        join b in db.Bookings on d.BookingId equals b.Id
        join t in db.TutorProfiles on b.TutorProfileId equals t.Id
        join tu in users.Users on t.UserId equals tu.Id
        join su in users.Users on b.StudentId equals su.Id
        orderby d.CreatedAt descending, d.Id
        select new DisputeDto(
            d.Id,
            d.BookingId,
            d.SessionId,
            s.StartsAt,
            s.EndsAt,
            s.Amount,
            s.PayoutStatus,
            b.StudentId,
            su.FullName,
            b.TutorProfileId,
            tu.FullName,
            d.Reason,
            d.Status,
            d.ResolutionNote,
            d.ResolvedAt,
            d.CreatedAt
        );
}
