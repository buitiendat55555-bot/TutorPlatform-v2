using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Coupons;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Coupons;

namespace TutorPlatform.UnitTests.Application.Coupons;

public class CouponErrorsAndValidatorTests
{
    [Theory]
    [InlineData(CouponRejection.Inactive, "coupon.not_found")]
    [InlineData(CouponRejection.NotStarted, "coupon.not_found")]
    [InlineData(CouponRejection.Expired, "coupon.expired")]
    [InlineData(CouponRejection.MinOrderNotMet, "coupon.min_order_not_met")]
    [InlineData(CouponRejection.Exhausted, "coupon.exhausted")]
    [InlineData(CouponRejection.UserLimitReached, "coupon.user_limit_reached")]
    [InlineData(CouponRejection.NoDiscount, "coupon.no_discount")]
    public void For_MapsEveryRejectionToStableCode(CouponRejection rejection, string code)
    {
        var error = CouponErrors.For(rejection);

        error.ShouldNotBeNull();
        error.Code.ShouldBe(code);
        error.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void For_None_IsNull() => CouponErrors.For(CouponRejection.None).ShouldBeNull();

    [Fact]
    public void NotFound_DoesNotRevealWhyCodeIsUnusable()
    {
        CouponErrors.For(CouponRejection.Inactive).ShouldBe(CouponErrors.NotFound);
        CouponErrors.For(CouponRejection.NotStarted).ShouldBe(CouponErrors.NotFound);
        CouponErrors.NotFound.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public void FromDomain_ImmutableAfterUse_IsConflict_OthersAreValidation()
    {
        CouponErrors
            .FromDomain(new DomainException("coupon.immutable_after_use", "x"))
            .Type.ShouldBe(ErrorType.Conflict);
        CouponErrors
            .FromDomain(new DomainException("coupon.invalid_code", "x"))
            .Type.ShouldBe(ErrorType.Validation);
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("", null, false)]
    [InlineData("ABC", null, true)]
    [InlineData("ABC", 100_000, true)]
    [InlineData("ABC", 0, false)]
    [InlineData("ABC", -1, false)]
    public void Validator_RequiresCode_AndPositiveAmountWhenGiven(
        string? code,
        int? amount,
        bool valid
    )
    {
        var result = new ValidateCouponQueryValidator().Validate(
            new ValidateCouponQuery(code, amount)
        );

        result.IsValid.ShouldBe(valid);
    }

    [Fact]
    public void Validator_RejectsOverlongCode() =>
        new ValidateCouponQueryValidator()
            .Validate(new ValidateCouponQuery(new string('A', 65), null))
            .IsValid.ShouldBeFalse();
}
