using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Ledger;

namespace TutorPlatform.Application.Ledger;

/// <summary>
/// Khoá logic của một tài khoản sổ cái: tài khoản người dùng (chủ + loại) hoặc tài khoản hệ thống (không chủ). Tài
/// khoản được tạo lười lần đầu dùng tới.
/// </summary>
public sealed record LedgerAccountKey
{
    private LedgerAccountKey(Guid? ownerUserId, LedgerAccountType type)
    {
        OwnerUserId = ownerUserId;
        Type = type;
    }

    public Guid? OwnerUserId { get; }

    public LedgerAccountType Type { get; }

    public static LedgerAccountKey PlatformRevenue { get; } =
        new(null, LedgerAccountType.PlatformRevenue);

    public static LedgerAccountKey GatewayClearing { get; } =
        new(null, LedgerAccountType.GatewayClearing);

    public static LedgerAccountKey PayoutClearing { get; } =
        new(null, LedgerAccountType.PayoutClearing);

    public static LedgerAccountKey PromotionExpense { get; } =
        new(null, LedgerAccountType.PromotionExpense);

    public static LedgerAccountKey Available(Guid userId) =>
        User(userId, LedgerAccountType.Available);

    public static LedgerAccountKey Escrow(Guid userId) => User(userId, LedgerAccountType.Escrow);

    public static LedgerAccountKey WithdrawalHold(Guid userId) =>
        User(userId, LedgerAccountType.WithdrawalHold);

    /// <summary>Tài khoản loại người dùng <paramref name="type"/> của <paramref name="userId"/>.</summary>
    public static LedgerAccountKey User(Guid userId, LedgerAccountType type)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Thiếu id người dùng.", nameof(userId));
        }

        if (!type.IsUserAccount())
        {
            throw new ArgumentOutOfRangeException(
                nameof(type),
                type,
                "Không phải loại tài khoản người dùng."
            );
        }

        return new LedgerAccountKey(userId, type);
    }
}

/// <summary>Một dòng ghi sổ: cộng <paramref name="Amount"/> (âm = trừ, VND nguyên) vào <paramref name="Account"/>.</summary>
public sealed record LedgerLine(LedgerAccountKey Account, decimal Amount);

/// <summary>
/// Dịch vụ sổ cái ghi sổ kép (P2, P12). Mọi thao tác ghi phải chạy trong giao dịch hiện tại
/// (<c>IUnitOfWork.ExecuteInTransactionAsync</c>) để tiền và trạng thái nghiệp vụ (booking, payment, rút tiền) cùng
/// commit hoặc cùng rollback.
/// </summary>
public interface ILedgerService
{
    /// <summary>
    /// Ghi một journal cân bằng: tạo lười các tài khoản còn thiếu, khoá các tài khoản liên quan theo thứ tự id (chống
    /// deadlock), cập nhật số dư, thêm bút toán và lưu (flush cả thay đổi đang chờ khác của DbContext trong giao dịch).
    /// Tài khoản người dùng sẽ âm ⇒ lỗi <c>wallet.insufficient_funds</c> (400), không ghi gì. Trả về id journal.
    /// Journal không cân bằng/dòng sai là lỗi lập trình ⇒ <c>DomainException</c>.
    /// </summary>
    Task<Result<Guid>> PostAsync(
        JournalType type,
        IReadOnlyCollection<LedgerLine> lines,
        JournalReferences? references = null,
        string? description = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Số dư hiện tại (0 nếu tài khoản chưa được tạo); đọc không khoá.</summary>
    Task<decimal> GetBalanceAsync(
        LedgerAccountKey account,
        CancellationToken cancellationToken = default
    );
}
