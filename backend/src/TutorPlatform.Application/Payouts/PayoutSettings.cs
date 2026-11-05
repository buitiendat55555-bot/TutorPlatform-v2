namespace TutorPlatform.Application.Payouts;

/// <summary>
/// Cấu hình giải ngân (singleton, P3/P4): phí nền tảng <c>Payments:PlatformFeePercent</c> (mặc định 10, 0–50) và số buổi
/// tối đa mỗi lần chạy job <c>Payments:ReleaseBatchSize</c> (mặc định 100, 1–1000). Infrastructure dựng từ cấu hình.
/// </summary>
public sealed class PayoutSettings
{
    public const decimal DefaultPlatformFeePercent = 10m;
    public const decimal MaxPlatformFeePercent = 50m;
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

    /// <summary>Phí nền tảng của một buổi: round(amount × % / 100) VND, AwayFromZero (P4).</summary>
    public decimal PlatformFee(decimal amount) =>
        Math.Round(amount * PlatformFeePercent / 100m, 0, MidpointRounding.AwayFromZero);
}
