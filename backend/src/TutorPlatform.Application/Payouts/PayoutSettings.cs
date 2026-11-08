using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Payouts;

/// <summary>
/// Cấu hình giải ngân (singleton, P3/P4): phí nền tảng <c>Payments:PlatformFeePercent</c> (mặc định 10, 0–50) và số buổi
/// tối đa mỗi lần chạy job <c>Payments:ReleaseBatchSize</c> (mặc định 100, 1–1000). Infrastructure dựng từ cấu hình.
/// </summary>
public sealed class PayoutSettings
{
    public const decimal DefaultPlatformFeePercent = BookingPolicy.DefaultPlatformFeePercent;
    public const decimal MaxPlatformFeePercent = BookingPolicy.MaxPlatformFeePercent;
    public const int DefaultReleaseBatchSize = 100;
    public const int MaxReleaseBatchSize = 1000;

    public PayoutSettings(
        decimal platformFeePercent = DefaultPlatformFeePercent,
        int releaseBatchSize = DefaultReleaseBatchSize
    )
    {
        if (!IsValidFeePercent(platformFeePercent))
        {
            throw new ArgumentOutOfRangeException(
                nameof(platformFeePercent),
                platformFeePercent,
                $"Phí nền tảng phải trong 0–{MaxPlatformFeePercent}%."
            );
        }

        if (!IsValidBatchSize(releaseBatchSize))
        {
            throw new ArgumentOutOfRangeException(
                nameof(releaseBatchSize),
                releaseBatchSize,
                $"Số buổi giải ngân mỗi lô phải trong 1–{MaxReleaseBatchSize}."
            );
        }

        PlatformFeePercent = platformFeePercent;
        ReleaseBatchSize = releaseBatchSize;
    }

    public static PayoutSettings Default { get; } = new();

    public decimal PlatformFeePercent { get; }

    public int ReleaseBatchSize { get; }

    public static bool IsValidFeePercent(decimal percent) =>
        percent is >= 0m and <= MaxPlatformFeePercent;

    public static bool IsValidBatchSize(int size) => size is >= 1 and <= MaxReleaseBatchSize;

    /// <summary>Phí nền tảng của một buổi theo % cấu hình hiện tại (P4).</summary>
    public decimal PlatformFee(decimal amount) => PlatformFee(amount, PlatformFeePercent);

    /// <summary>Phí nền tảng: round(amount × percent / 100) VND, AwayFromZero (P4).</summary>
    public static decimal PlatformFee(decimal amount, decimal percent) =>
        Math.Round(amount * percent / 100m, 0, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Công thức chia tiền một buổi dùng chung cho sổ cái (<c>EscrowLedger.ReleaseAsync</c>) và thông báo giải ngân: % phí
    /// chốt trên booking, thiếu (dữ liệu cũ) thì dùng % cấu hình hiện tại. Gia sư nhận <c>amount − phí</c>.
    /// </summary>
    public (decimal Fee, decimal TutorNet) Split(decimal amount, decimal? bookingFeePercent)
    {
        var fee = PlatformFee(amount, bookingFeePercent ?? PlatformFeePercent);
        return (fee, amount - fee);
    }
}
