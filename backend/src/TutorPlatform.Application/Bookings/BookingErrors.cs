using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Bookings;

/// <summary>Lỗi nghiệp vụ của module đặt lịch (<c>booking.*</c>).</summary>
public static class BookingErrors
{
    /// <summary>Mã lỗi miền là xung đột trạng thái (thao tác không hợp với trạng thái hiện tại) → 409.</summary>
    private static readonly HashSet<string> ConflictCodes = new(StringComparer.Ordinal)
    {
        "booking.invalid_status",
        "booking.expired",
        "booking.session_not_scheduled",
        "booking.no_upcoming_sessions",
    };

    /// <summary>Booking không tồn tại HOẶC người gọi không phải học viên/gia sư của nó — cùng 404 (chống IDOR).</summary>
    public static Error NotFound { get; } =
        Error.NotFound("booking.not_found", Messages.BookingNotFound);

    /// <summary>Gia sư không tồn tại, chưa duyệt hoặc tài khoản bị khoá.</summary>
    public static Error TutorNotFound { get; } =
        Error.NotFound("booking.tutor_not_found", Messages.BookingTutorNotFound);

    /// <summary>Gia sư đã có buổi (kể cả đang chờ xác nhận) trùng giờ — kiểm trước hoặc exclusion constraint (D1).</summary>
    public static Error SlotTaken { get; } =
        Error.Conflict("booking.slot_taken", Messages.BookingSlotTaken);

    /// <summary>Học viên đã có buổi khác trùng giờ (D3).</summary>
    public static Error StudentConflict { get; } =
        Error.Conflict("booking.student_conflict", Messages.BookingStudentConflict);

    /// <summary>Gia sư xác nhận lịch khi hồ sơ không còn công khai (chưa duyệt/bị khoá) → 409.</summary>
    public static Error TutorNotPublic { get; } =
        Error.Conflict("booking.tutor_not_available", Messages.BookingTutorNotPublic);

    /// <summary>Học viên đã giữ đủ <paramref name="max"/> lịch chờ xác nhận (chống chiếm giữ lịch gia sư).</summary>
    public static Error TooManyPending(int max) =>
        Error.Conflict(
            "booking.too_many_pending",
            TutorValidation.Format(Messages.BookingTooManyPending, max)
        );

    /// <summary>Học viên đã có lịch chờ với chính gia sư này.</summary>
    public static Error PendingWithTutorExists { get; } =
        Error.Conflict("booking.too_many_pending", Messages.BookingPendingWithTutorExists);

    /// <summary>Booking vừa bị thao tác song song khác sửa (xmin lệch).</summary>
    public static Error ConcurrencyConflict { get; } =
        Error.Conflict("booking.concurrency_conflict", Messages.BookingConcurrencyConflict);

    /// <summary>Xem danh sách với tư cách gia sư nhưng không có vai trò Tutor.</summary>
    public static Error TutorRoleRequired { get; } =
        Error.Forbidden("booking.tutor_role_required", Messages.BookingTutorRoleRequired);

    /// <summary>
    /// Vi phạm bất biến miền: xung đột trạng thái → 409, buổi không thuộc booking → 404, còn lại (chính sách, dữ liệu)
    /// → 400; giữ nguyên mã và thông điệp của miền.
    /// </summary>
    public static Error FromDomain(DomainException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (ConflictCodes.Contains(exception.Code))
        {
            return Error.Conflict(exception.Code, exception.Message);
        }

        return exception.Code == "booking.session_not_found"
            ? Error.NotFound(exception.Code, exception.Message)
            : Error.Validation(exception.Code, exception.Message);
    }
}
