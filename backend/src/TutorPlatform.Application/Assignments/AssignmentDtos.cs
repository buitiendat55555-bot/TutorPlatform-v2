using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Assignments;

namespace TutorPlatform.Application.Assignments;

/// <summary>
/// Bài tập đầy đủ kèm bài nộp, điểm AI sơ bộ (chỉ tham khảo) và điểm cuối của gia sư. <c>maxScore</c> cố định 10.
/// <c>tutorId</c> là id hồ sơ gia sư (như <c>BookingDto.tutorId</c>).
/// </summary>
public sealed record AssignmentDto(
    Guid Id,
    Guid BookingId,
    string SubjectName,
    Guid TutorId,
    string TutorName,
    Guid StudentId,
    string StudentName,
    string Title,
    string Instructions,
    DateTimeOffset DueAt,
    decimal MaxScore,
    AssignmentStatus Status,
    string? SubmissionText,
    DateTimeOffset? SubmittedAt,
    decimal? AiScore,
    string? AiFeedback,
    DateTimeOffset? AiGradedAt,
    decimal? FinalScore,
    string? TutorFeedback,
    DateTimeOffset? GradedAt,
    DateTimeOffset CreatedAt
);

/// <summary>Dòng trong danh sách bài tập (không kèm nội dung đề/bài nộp).</summary>
public sealed record AssignmentSummaryDto(
    Guid Id,
    Guid BookingId,
    string SubjectName,
    string TutorName,
    string StudentName,
    string Title,
    DateTimeOffset DueAt,
    AssignmentStatus Status,
    DateTimeOffset? SubmittedAt,
    decimal? AiScore,
    decimal? FinalScore,
    DateTimeOffset CreatedAt
);

/// <summary>Body của <c>POST /api/bookings/{bookingId}/assignments</c>.</summary>
public sealed record CreateAssignmentRequest(
    string? Title,
    string? Instructions,
    DateTimeOffset DueAt
);

/// <summary>Body của <c>PUT /api/assignments/{id}/submission</c>.</summary>
public sealed record SubmitAssignmentRequest(string? Text);

/// <summary>Body của <c>POST /api/assignments/{id}/grade</c>: <c>score</c> 0 đến 10, bước 0,5.</summary>
public sealed record GradeAssignmentRequest(decimal Score, string? Feedback);

internal static class AssignmentReader
{
    /// <summary>
    /// Chiếu <paramref name="assignments"/> (đã lọc quyền xem) thành DTO đầy đủ. Lọc trước khi chiếu vì DTO dựng bằng
    /// constructor (EF không dịch truy cập thuộc tính của nó).
    /// </summary>
    public static IQueryable<AssignmentDto> Rows(
        IQueryable<Assignment> assignments,
        IAppDbContext db,
        IUserDirectory users
    ) =>
        from a in assignments
        join b in db.Bookings on a.BookingId equals b.Id
        join s in db.Subjects on b.SubjectId equals s.Id
        join tu in users.Users on a.TutorUserId equals tu.Id
        join su in users.Users on a.StudentId equals su.Id
        select new AssignmentDto(
            a.Id,
            a.BookingId,
            s.Name,
            a.TutorProfileId,
            tu.FullName,
            a.StudentId,
            su.FullName,
            a.Title,
            a.Instructions,
            a.DueAt,
            Assignment.MaxScore,
            a.Status,
            a.SubmissionText,
            a.SubmittedAt,
            a.AiScore,
            a.AiFeedback,
            a.AiGradedAt,
            a.FinalScore,
            a.TutorFeedback,
            a.GradedAt,
            a.CreatedAt
        );

    /// <summary>Danh sách tóm tắt, mới nhất trước.</summary>
    public static IQueryable<AssignmentSummaryDto> SummaryRows(
        IQueryable<Assignment> assignments,
        IAppDbContext db,
        IUserDirectory users
    ) =>
        from a in assignments
        join b in db.Bookings on a.BookingId equals b.Id
        join s in db.Subjects on b.SubjectId equals s.Id
        join tu in users.Users on a.TutorUserId equals tu.Id
        join su in users.Users on a.StudentId equals su.Id
        orderby a.CreatedAt descending, a.Id descending
        select new AssignmentSummaryDto(
            a.Id,
            a.BookingId,
            s.Name,
            tu.FullName,
            su.FullName,
            a.Title,
            a.DueAt,
            a.Status,
            a.SubmittedAt,
            a.AiScore,
            a.FinalScore,
            a.CreatedAt
        );
}
