using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Disputes;

/// <summary>Lỗi nghiệp vụ của khiếu nại (<c>dispute.*</c>).</summary>
public static class DisputeErrors
{
    /// <summary>Mã lỗi miền là xung đột trạng thái → 409.</summary>
    private static readonly HashSet<string> ConflictCodes = new(StringComparer.Ordinal)
    {
        "dispute.window_closed",
        "dispute.already_resolved",
        "payout.invalid_status",
    };

    public static Error NotFound { get; } =
        Error.NotFound("dispute.not_found", Messages.DisputeNotFound);

    /// <summary>Hành động chốt không phải <c>release</c>/<c>refund</c> → 400 (validator chặn trước; handler không tự đoán).</summary>
    public static Error InvalidAction { get; } =
        Error.Validation("dispute.invalid_action", Messages.DisputeActionInvalid);

    /// <summary>Buổi đã có khiếu nại (mỗi buổi tối đa một) → 409.</summary>
    public static Error AlreadyExists { get; } =
        Error.Conflict("dispute.already_exists", Messages.DisputeAlreadyExists);

    /// <summary>
    /// Vi phạm bất biến miền: ngoài cửa sổ khiếu nại/buổi không chờ giải ngân, đã xử lý → 409; buổi không thuộc lịch,
    /// không phải chủ → 404; còn lại → 400.
    /// </summary>
    public static Error FromDomain(DomainException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (ConflictCodes.Contains(exception.Code))
        {
            return Error.Conflict(exception.Code, exception.Message);
        }

        return exception.Code switch
        {
            "dispute.not_owner" => BookingErrors.NotFound,
            "booking.session_not_found" => Error.NotFound(exception.Code, exception.Message),
            _ => Error.Validation(exception.Code, exception.Message),
        };
    }
}
