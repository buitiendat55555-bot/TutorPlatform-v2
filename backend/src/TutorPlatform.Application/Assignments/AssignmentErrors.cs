using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Assignments;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Assignments;

/// <summary>Lỗi nghiệp vụ của bài tập (<c>assignment.*</c>).</summary>
public static class AssignmentErrors
{
    /// <summary>Mã lỗi miền là xung đột trạng thái/thời hạn → 409.</summary>
    private static readonly HashSet<string> ConflictCodes = new(StringComparer.Ordinal)
    {
        "assignment.past_due",
        "assignment.already_graded",
        "assignment.not_submitted",
        "assignment.booking_not_active",
    };

    /// <summary>Bài tập không tồn tại HOẶC người gọi không phải học viên/gia sư của nó — cùng 404 (chống IDOR).</summary>
    public static Error NotFound { get; } =
        Error.NotFound("assignment.not_found", Messages.AssignmentNotFound);

    /// <summary>Bài tập vừa bị thao tác song song khác sửa (xmin lệch).</summary>
    public static Error ConcurrencyConflict { get; } =
        Error.Conflict("assignment.concurrency_conflict", Messages.AssignmentConcurrencyConflict);

    /// <summary>Học viên chưa nộp bài (chấm AI/chấm cuối cần bài nộp).</summary>
    public static Error NotSubmitted { get; } =
        Error.Conflict("assignment.not_submitted", Messages.AssignmentNotSubmitted);

    /// <summary>Bài đã được gia sư chốt điểm cuối.</summary>
    public static Error AlreadyGraded { get; } =
        Error.Conflict("assignment.already_graded", Messages.AssignmentAlreadyGraded);

    /// <summary>Lịch đặt đã có đủ số bài chưa chấm xong.</summary>
    public static Error TooManyUnfinished { get; } =
        Error.Conflict(
            "assignment.too_many_open",
            TutorValidation.Format(
                Messages.AssignmentTooManyUnfinished,
                Assignment.MaxUnfinishedPerBooking
            )
        );

    /// <summary>
    /// Vi phạm bất biến miền: không phải chủ → 404; trạng thái/quá hạn → 409; còn lại (dữ liệu) → 400.
    /// </summary>
    public static Error FromDomain(DomainException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (exception.Code == "assignment.not_owner")
        {
            return NotFound;
        }

        return ConflictCodes.Contains(exception.Code)
            ? Error.Conflict(exception.Code, exception.Message)
            : Error.Validation(exception.Code, exception.Message);
    }
}
