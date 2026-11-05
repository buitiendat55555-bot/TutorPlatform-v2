using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.Withdrawals;

/// <summary>Lỗi nghiệp vụ của rút tiền (<c>withdrawal.*</c>).</summary>
public static class WithdrawalErrors
{
    /// <summary>Không tồn tại HOẶC không thuộc người gọi — cùng 404 (chống IDOR).</summary>
    public static Error NotFound { get; } =
        Error.NotFound("withdrawal.not_found", Messages.WithdrawalNotFound);

    /// <summary>Người dùng đã có một yêu cầu <c>Requested</c> (P11) → 409.</summary>
    public static Error AlreadyPending { get; } =
        Error.Conflict("withdrawal.already_pending", Messages.WithdrawalAlreadyPending);

    /// <summary>Cổng giả lập bật ngoài Development/Testing: không duyệt chi tiền giả lập → 409.</summary>
    public static Error SimulatedFunds { get; } =
        Error.Conflict("withdrawal.simulated_funds", Messages.WithdrawalSimulatedFunds);

    /// <summary>Yêu cầu vừa bị thao tác song song khác sửa → 409, thử lại.</summary>
    public static Error ConcurrencyConflict { get; } =
        Error.Conflict("withdrawal.concurrency_conflict", Messages.WithdrawalConcurrencyConflict);

    /// <summary>Vi phạm bất biến miền: đã xử lý → 409; còn lại (số tiền, ngân hàng, lý do...) → 400.</summary>
    public static Error FromDomain(DomainException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception.Code == "withdrawal.invalid_status"
            ? Error.Conflict(exception.Code, exception.Message)
            : Error.Validation(exception.Code, exception.Message);
    }
}
