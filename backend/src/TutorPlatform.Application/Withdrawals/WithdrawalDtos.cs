using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Withdrawals;

namespace TutorPlatform.Application.Withdrawals;

/// <summary>Yêu cầu rút của chính người dùng; số tài khoản luôn che (chỉ giữ 4 số cuối).</summary>
public sealed record WithdrawalDto(
    Guid Id,
    decimal Amount,
    string BankName,
    string MaskedBankAccount,
    string AccountHolder,
    WithdrawalStatus Status,
    string? RejectionReason,
    string? PayoutReference,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ProcessedAt
);

/// <summary>Yêu cầu rút trong danh sách của admin: kèm họ tên/email người rút; số tài khoản che.</summary>
public sealed record AdminWithdrawalDto(
    Guid Id,
    Guid UserId,
    string UserName,
    string UserEmail,
    decimal Amount,
    string BankName,
    string MaskedBankAccount,
    string AccountHolder,
    WithdrawalStatus Status,
    string? RejectionReason,
    string? PayoutReference,
    Guid? ProcessedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ProcessedAt
);

/// <summary>
/// Chi tiết một yêu cầu rút cho admin (<c>GET /api/admin/withdrawals/{id}</c>): duy nhất nơi trả số tài khoản đầy đủ
/// <see cref="BankAccount"/> — admin cần để chuyển khoản thủ công.
/// </summary>
public sealed record AdminWithdrawalDetailDto(AdminWithdrawalDto Withdrawal, string BankAccount);

/// <summary>Body của <c>POST /api/withdrawals</c>.</summary>
public sealed record CreateWithdrawalRequest(
    decimal Amount,
    string? BankName,
    string? BankAccount,
    string? AccountHolder
);

/// <summary>Body (tuỳ chọn) của <c>POST /api/admin/withdrawals/{id}/approve</c>: mã giao dịch chuyển khoản.</summary>
public sealed record ApproveWithdrawalRequest(string? Reference);

/// <summary>Body của <c>POST /api/admin/withdrawals/{id}/reject</c>.</summary>
public sealed record RejectWithdrawalRequest(string? Reason);

internal static class WithdrawalReader
{
    /// <summary>Hàng thô (chưa che) — chỉ dùng nội bộ để dựng DTO; che số tài khoản ngoài SQL.</summary>
    internal sealed record Row(
        Guid Id,
        Guid UserId,
        string UserName,
        string UserEmail,
        decimal Amount,
        string BankName,
        string BankAccount,
        string AccountHolder,
        WithdrawalStatus Status,
        string? RejectionReason,
        string? PayoutReference,
        Guid? ProcessedBy,
        DateTimeOffset CreatedAt,
        DateTimeOffset? ProcessedAt
    );

    /// <summary>Chiếu <paramref name="withdrawals"/> (đã lọc) kèm người rút, mới nhất trước.</summary>
    public static IQueryable<Row> Rows(IQueryable<Withdrawal> withdrawals, IUserDirectory users) =>
        from w in withdrawals
        join u in users.Users on w.UserId equals u.Id
        orderby w.CreatedAt descending, w.Id descending
        select new Row(
            w.Id,
            w.UserId,
            u.FullName,
            u.Email,
            w.Amount,
            w.BankName,
            w.BankAccount,
            w.AccountHolder,
            w.Status,
            w.RejectionReason,
            w.PayoutReference,
            w.ProcessedBy,
            w.CreatedAt,
            w.ProcessedAt
        );

    public static WithdrawalDto ToDto(Row r) =>
        new(
            r.Id,
            r.Amount,
            r.BankName,
            Withdrawal.Mask(r.BankAccount),
            r.AccountHolder,
            r.Status,
            r.RejectionReason,
            r.PayoutReference,
            r.CreatedAt,
            r.ProcessedAt
        );

    public static AdminWithdrawalDto ToAdminDto(Row r) =>
        new(
            r.Id,
            r.UserId,
            r.UserName,
            r.UserEmail,
            r.Amount,
            r.BankName,
            Withdrawal.Mask(r.BankAccount),
            r.AccountHolder,
            r.Status,
            r.RejectionReason,
            r.PayoutReference,
            r.ProcessedBy,
            r.CreatedAt,
            r.ProcessedAt
        );
}
