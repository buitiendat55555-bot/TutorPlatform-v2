using System.Text.RegularExpressions;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Coupons;

/// <summary>
/// Mã giảm giá (aggregate root). Giảm trên tổng tiền lịch đặt (gross): học viên trả <c>gross − giảm</c>, gia sư vẫn nhận
/// theo gross, nền tảng chịu phần giảm (xem ADR 0016). Mã chuẩn hoá chữ hoa, duy nhất. Số lượt dùng được tăng/giảm
/// qua <see cref="Redeem"/>/<see cref="Release"/> trong giao dịch có khoá dòng (<c>FOR NO KEY UPDATE</c>) nên không vượt
/// <see cref="MaxRedemptions"/> khi song song. Mọi số tiền là VND nguyên (<c>decimal</c>).
/// </summary>
public sealed partial class Coupon : AuditableEntity
{
    public const int CodeMinLength = 3;
    public const int CodeMaxLength = 32;

    /// <summary>Số tiền học viên luôn phải trả tối thiểu (VND): giảm giá không đưa tổng thanh toán xuống dưới mức này.</summary>
    public const decimal MinPayableAmount = 10_000m;

    public const decimal MaxFixedValue = 100_000_000m;

    private Coupon() { }

    /// <summary>
    /// Tạo mã. Kiểm: mã 3–32 ký tự <c>A-Z0-9_-</c> (tự chuẩn hoá chữ hoa); Percent 1–100 nguyên (có thể kèm
    /// <paramref name="maxDiscount"/> &gt; 0); Fixed số nguyên &gt; 0 (không có trần); ValidFrom &lt; ValidUntil;
    /// <paramref name="perUserLimit"/> ≥ 1; <paramref name="maxRedemptions"/> ≥ 1 nếu có; <paramref name="minOrderAmount"/>
    /// nguyên ≥ 0 nếu có.
    /// </summary>
    public static Coupon Create(
        string? code,
        CouponKind kind,
        decimal value,
        DateTimeOffset validFrom,
        DateTimeOffset validUntil,
        decimal? maxDiscount = null,
        decimal? minOrderAmount = null,
        int? maxRedemptions = null,
        int perUserLimit = 1,
        bool isActive = true
    )
    {
        var coupon = new Coupon
        {
            Code = NormalizeCode(code),
            IsActive = isActive,
            RedeemedCount = 0,
        };
        if (!IsValidCode(coupon.Code))
        {
            throw new DomainException("coupon.invalid_code", DomainMessages.CouponInvalidCode);
        }

        coupon.SetDiscount(kind, value, maxDiscount);
        coupon.SetTerms(validFrom, validUntil, minOrderAmount, maxRedemptions, perUserLimit);
        return coupon;
    }

    /// <summary>Mã đã chuẩn hoá (chữ hoa, duy nhất).</summary>
    public string Code { get; private set; } = string.Empty;

    public CouponKind Kind { get; private set; }

    /// <summary>Percent: 1–100; Fixed: số tiền VND &gt; 0.</summary>
    public decimal Value { get; private set; }

    /// <summary>Trần giảm (VND) cho Percent; <c>null</c> = không trần.</summary>
    public decimal? MaxDiscount { get; private set; }

    /// <summary>Tổng tiền lịch đặt tối thiểu (VND) để dùng mã; <c>null</c> = không yêu cầu.</summary>
    public decimal? MinOrderAmount { get; private set; }

    public DateTimeOffset ValidFrom { get; private set; }

    public DateTimeOffset ValidUntil { get; private set; }

    /// <summary>Tổng số lượt dùng tối đa; <c>null</c> = không giới hạn.</summary>
    public int? MaxRedemptions { get; private set; }

    /// <summary>Số lượt tối đa của mỗi người dùng (lượt đã trả lại không tính).</summary>
    public int PerUserLimit { get; private set; } = 1;

    public bool IsActive { get; private set; }

    /// <summary>Số lượt đang giữ (lượt đã trả lại do lịch huỷ/hết hạn chưa thanh toán không tính).</summary>
    public int RedeemedCount { get; private set; }

    /// <summary>Chuẩn hoá mã: cắt khoảng trắng, chữ hoa (invariant). <c>null</c> thành rỗng.</summary>
    public static string NormalizeCode(string? code) =>
        (code ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>Mã đã chuẩn hoá có đúng 3–32 ký tự <c>A-Z0-9_-</c> không.</summary>
    public static bool IsValidCode(string? normalized) =>
        normalized is { Length: >= CodeMinLength and <= CodeMaxLength }
        && CodeRegex().IsMatch(normalized);

    /// <summary>
    /// Số tiền giảm cho tổng tiền <paramref name="gross"/>: Percent = round(gross × % / 100) (AwayFromZero) rồi cắt theo
    /// <see cref="MaxDiscount"/>; Fixed = <see cref="Value"/>. Luôn trong [0, gross − <see cref="MinPayableAmount"/>]
    /// (gross không vượt mức tối thiểu ⇒ 0).
    /// </summary>
    public decimal CalculateDiscount(decimal gross)
    {
        if (gross <= MinPayableAmount)
        {
            return 0m;
        }

        var raw =
            Kind == CouponKind.Percent
                ? Math.Round(gross * Value / 100m, 0, MidpointRounding.AwayFromZero)
                : Value;
        if (Kind == CouponKind.Percent && MaxDiscount is { } cap)
        {
            raw = Math.Min(raw, cap);
        }

        return Math.Max(0m, Math.Min(raw, gross - MinPayableAmount));
    }

    /// <summary>
    /// Kiểm mã dùng được lúc <paramref name="now"/> không. <paramref name="gross"/> = <c>null</c>: chưa biết tổng tiền
    /// (bỏ qua kiểm tiền tối thiểu và mức giảm). <paramref name="userActiveRedemptions"/>: số lượt đang giữ của người dùng.
    /// </summary>
    public CouponRejection Evaluate(DateTimeOffset now, decimal? gross, int userActiveRedemptions)
    {
        if (!IsActive)
        {
            return CouponRejection.Inactive;
        }

        if (now < ValidFrom)
        {
            return CouponRejection.NotStarted;
        }

        if (now >= ValidUntil)
        {
            return CouponRejection.Expired;
        }

        if (gross is { } total && MinOrderAmount is { } min && total < min)
        {
            return CouponRejection.MinOrderNotMet;
        }

        if (MaxRedemptions is { } max && RedeemedCount >= max)
        {
            return CouponRejection.Exhausted;
        }

        if (userActiveRedemptions >= PerUserLimit)
        {
            return CouponRejection.UserLimitReached;
        }

        if (gross is { } amount && CalculateDiscount(amount) <= 0m)
        {
            return CouponRejection.NoDiscount;
        }

        return CouponRejection.None;
    }

    /// <summary>Giữ một lượt (gọi trong giao dịch đã khoá dòng, sau <see cref="Evaluate"/> = None).</summary>
    public void Redeem()
    {
        if (MaxRedemptions is { } max && RedeemedCount >= max)
        {
            throw new DomainException("coupon.exhausted", DomainMessages.CouponExhausted);
        }

        RedeemedCount++;
    }

    /// <summary>Trả lại một lượt (lịch huỷ/hết hạn chưa thanh toán). Không xuống dưới 0.</summary>
    public void Release()
    {
        if (RedeemedCount > 0)
        {
            RedeemedCount--;
        }
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    /// <summary>
    /// Đổi mã/loại/giá trị/trần. Khi đã từng có lượt dùng (<paramref name="hasEverBeenRedeemed"/>) mọi thay đổi đều bị
    /// từ chối (<c>coupon.immutable_after_use</c>) vì lượt đã dùng ứng với mức giảm cũ; gửi lại đúng giá trị cũ thì hợp lệ.
    /// </summary>
    public void ChangeDiscount(
        string? code,
        CouponKind kind,
        decimal value,
        decimal? maxDiscount,
        bool hasEverBeenRedeemed
    )
    {
        var normalized = NormalizeCode(code);
        if (
            hasEverBeenRedeemed
            && (normalized != Code || kind != Kind || value != Value || maxDiscount != MaxDiscount)
        )
        {
            throw new DomainException(
                "coupon.immutable_after_use",
                DomainMessages.CouponImmutableAfterUse
            );
        }

        if (!IsValidCode(normalized))
        {
            throw new DomainException("coupon.invalid_code", DomainMessages.CouponInvalidCode);
        }

        SetDiscount(kind, value, maxDiscount);
        Code = normalized;
    }

    /// <summary>Đổi hạn, tiền tối thiểu, tổng lượt, lượt/người. Tổng lượt không được thấp hơn số lượt đang giữ.</summary>
    public void ChangeTerms(
        DateTimeOffset validFrom,
        DateTimeOffset validUntil,
        decimal? minOrderAmount,
        int? maxRedemptions,
        int perUserLimit
    )
    {
        if (maxRedemptions is { } max && max < RedeemedCount)
        {
            throw new DomainException(
                "coupon.invalid_max_redemptions",
                DomainMessages.CouponInvalidMaxRedemptions
            );
        }

        SetTerms(validFrom, validUntil, minOrderAmount, maxRedemptions, perUserLimit);
    }

    private void SetDiscount(CouponKind kind, decimal value, decimal? maxDiscount)
    {
        if (!Enum.IsDefined(kind) || value != decimal.Truncate(value))
        {
            throw new DomainException("coupon.invalid_value", DomainMessages.CouponInvalidValue);
        }

        if (kind == CouponKind.Percent)
        {
            if (value is < 1 or > 100)
            {
                throw new DomainException(
                    "coupon.invalid_value",
                    DomainMessages.CouponInvalidPercent
                );
            }

            if (maxDiscount is { } cap && (cap <= 0 || cap != decimal.Truncate(cap)))
            {
                throw new DomainException(
                    "coupon.invalid_max_discount",
                    DomainMessages.CouponInvalidMaxDiscount
                );
            }
        }
        else
        {
            if (value is <= 0 or > MaxFixedValue)
            {
                throw new DomainException(
                    "coupon.invalid_value",
                    DomainMessages.CouponInvalidFixed
                );
            }

            if (maxDiscount is not null)
            {
                throw new DomainException(
                    "coupon.invalid_max_discount",
                    DomainMessages.CouponMaxDiscountPercentOnly
                );
            }
        }

        Kind = kind;
        Value = value;
        MaxDiscount = maxDiscount;
    }

    private void SetTerms(
        DateTimeOffset validFrom,
        DateTimeOffset validUntil,
        decimal? minOrderAmount,
        int? maxRedemptions,
        int perUserLimit
    )
    {
        if (validUntil <= validFrom)
        {
            throw new DomainException("coupon.invalid_period", DomainMessages.CouponInvalidPeriod);
        }

        if (
            (minOrderAmount is { } min && (min < 0 || min != decimal.Truncate(min)))
            || maxRedemptions is < 1
            || perUserLimit < 1
        )
        {
            throw new DomainException("coupon.invalid_limits", DomainMessages.CouponInvalidLimits);
        }

        ValidFrom = validFrom.ToUniversalTime();
        ValidUntil = validUntil.ToUniversalTime();
        MinOrderAmount = minOrderAmount;
        MaxRedemptions = maxRedemptions;
        PerUserLimit = perUserLimit;
    }

    [GeneratedRegex("^[A-Z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex CodeRegex();
}
