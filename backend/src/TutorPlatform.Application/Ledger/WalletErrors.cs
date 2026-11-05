using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Ledger;

/// <summary>Lỗi nghiệp vụ của ví/sổ cái (<c>wallet.*</c>).</summary>
public static class WalletErrors
{
    /// <summary>Số dư tài khoản người dùng không đủ cho thao tác (vd. trả bằng ví, rút tiền) → 400.</summary>
    public static Error InsufficientFunds { get; } =
        Error.Validation("wallet.insufficient_funds", Messages.WalletInsufficientFunds);

    /// <summary>Số dư vừa bị giao dịch song song khác sửa → 409, thử lại.</summary>
    public static Error ConcurrencyConflict { get; } =
        Error.Conflict("wallet.concurrency_conflict", Messages.WalletConcurrencyConflict);
}
