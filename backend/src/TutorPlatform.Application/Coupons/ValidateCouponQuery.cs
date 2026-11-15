using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Coupons;

namespace TutorPlatform.Application.Coupons;

/// <summary>
/// Học viên kiểm một mã (tuỳ chọn kèm tổng tiền để biết mức giảm). Mã không dùng được vẫn trả 200 với
/// <c>valid = false</c> và <c>reason</c> — chỉ đầu vào sai mới là 400. Không khoá, không ghi lượt dùng.
/// </summary>
public sealed record ValidateCouponQuery(string? Code, decimal? Amount)
    : IQuery<Result<CouponValidationDto>>;

public sealed class ValidateCouponQueryValidator : AbstractValidator<ValidateCouponQuery>
{
    public const int CodeInputMaxLength = 64;

    public ValidateCouponQueryValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage(Messages.CouponCodeRequired);
        RuleFor(x => x.Code)
            .MaximumLength(CodeInputMaxLength)
            .WithMessage(TutorValidation.Format(Messages.CouponCodeTooLong, CodeInputMaxLength));
        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .When(x => x.Amount is not null)
            .WithMessage(Messages.CouponAmountInvalid);
    }
}

public sealed class ValidateCouponQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider timeProvider
) : IQueryHandler<ValidateCouponQuery, Result<CouponValidationDto>>
{
    public async ValueTask<Result<CouponValidationDto>> Handle(
        ValidateCouponQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var code = Coupon.NormalizeCode(query.Code);
        // Số tiền lẻ/âm không có nghĩa với VND; làm tròn như tiền buổi học.
        var amount = query.Amount is { } a
            ? Math.Round(a, 0, MidpointRounding.AwayFromZero)
            : (decimal?)null;
        var coupon = Coupon.IsValidCode(code)
            ? await executor.FirstOrDefaultAsync(
                db.Coupons.Where(c => c.Code == code),
                cancellationToken
            )
            : null;
        if (coupon is null)
        {
            return Invalid(code, CouponErrors.NotFound);
        }

        var used = await executor.CountAsync(
            db.CouponRedemptions.Where(r =>
                r.CouponId == coupon.Id && r.UserId == userId && r.ReleasedAt == null
            ),
            cancellationToken
        );
        var rejection = coupon.Evaluate(timeProvider.GetUtcNow(), amount, used);
        if (CouponErrors.For(rejection) is { } error)
        {
            return Invalid(code, error);
        }

        var discount = amount is { } total ? coupon.CalculateDiscount(total) : (decimal?)null;
        return new CouponValidationDto(
            true,
            coupon.Code,
            coupon.Kind,
            coupon.Value,
            discount,
            amount - discount,
            null,
            null
        );
    }

    private static CouponValidationDto Invalid(string code, Error error) =>
        new(false, code, null, null, null, null, error.Code, error.Description);
}
