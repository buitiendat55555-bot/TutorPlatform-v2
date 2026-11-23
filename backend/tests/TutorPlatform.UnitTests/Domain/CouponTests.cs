using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Coupons;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

public class CouponTests
{
    private static readonly DateTimeOffset From = Now.AddDays(-1);
    private static readonly DateTimeOffset Until = Now.AddDays(30);

    private static Coupon Percent(
        decimal value = 10,
        decimal? maxDiscount = null,
        decimal? minOrder = null,
        int? maxRedemptions = null,
        int perUser = 1
    ) =>
        Coupon.Create(
            "chaoban10",
            CouponKind.Percent,
            value,
            From,
            Until,
            maxDiscount,
            minOrder,
            maxRedemptions,
            perUser
        );

    private static Coupon Fixed(decimal value = 50_000) =>
        Coupon.Create("GIAM50K", CouponKind.Fixed, value, From, Until);

    // ---------- Tạo / chuẩn hoá ----------

    [Fact]
    public void Create_NormalizesCodeToUpperCase_AndTrims()
    {
        var coupon = Coupon.Create("  chao_ban-10 ", CouponKind.Percent, 10, From, Until);

        coupon.Code.ShouldBe("CHAO_BAN-10");
        coupon.IsActive.ShouldBeTrue();
        coupon.RedeemedCount.ShouldBe(0);
        coupon.PerUserLimit.ShouldBe(1);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("ABCDE")] // 5 ký tự (< CodeMinLength = 6)
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("co khoang trang")]
    [InlineData("mã-tiếng-việt")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456")] // 33 ký tự
    [InlineData("A!B")]
    public void Create_InvalidCode_Throws(string code)
    {
        var ex = Should.Throw<DomainException>(() =>
            Coupon.Create(code, CouponKind.Percent, 10, From, Until)
        );
        ex.Code.ShouldBe("coupon.invalid_code");
    }

    [Fact]
    public void Create_CodeOf32Chars_IsAccepted()
    {
        Coupon
            .Create(new string('A', 32), CouponKind.Percent, 10, From, Until)
            .Code.Length.ShouldBe(32);
    }

    [Theory]
    [InlineData(CouponKind.Percent, 0)]
    [InlineData(CouponKind.Percent, 101)]
    [InlineData(CouponKind.Fixed, 0)]
    [InlineData(CouponKind.Fixed, -1)]
    [InlineData(CouponKind.Fixed, 100_000_001)]
    public void Create_InvalidValue_Throws(CouponKind kind, decimal value)
    {
        Should
            .Throw<DomainException>(() => Coupon.Create("MA12345", kind, value, From, Until))
            .Code.ShouldBe("coupon.invalid_value");
    }

    [Fact]
    public void Create_FractionalValue_Throws()
    {
        Should
            .Throw<DomainException>(() =>
                Coupon.Create("MA12345", CouponKind.Percent, 10.5m, From, Until)
            )
            .Code.ShouldBe("coupon.invalid_value");
        Should
            .Throw<DomainException>(() =>
                Coupon.Create("MA12345", CouponKind.Fixed, 1000.5m, From, Until)
            )
            .Code.ShouldBe("coupon.invalid_value");
    }

    [Fact]
    public void Create_MaxDiscountOnFixed_OrNonPositive_Throws()
    {
        Should
            .Throw<DomainException>(() =>
                Coupon.Create("MA12345", CouponKind.Fixed, 1000, From, Until, maxDiscount: 500)
            )
            .Code.ShouldBe("coupon.invalid_max_discount");
        Should
            .Throw<DomainException>(() =>
                Coupon.Create("MA12345", CouponKind.Percent, 10, From, Until, maxDiscount: 0)
            )
            .Code.ShouldBe("coupon.invalid_max_discount");
    }

    [Fact]
    public void Create_PeriodAndLimits_AreValidated()
    {
        Should
            .Throw<DomainException>(() =>
                Coupon.Create("MA12345", CouponKind.Percent, 10, Until, From)
            )
            .Code.ShouldBe("coupon.invalid_period");
        Should
            .Throw<DomainException>(() =>
                Coupon.Create("MA12345", CouponKind.Percent, 10, From, Until, perUserLimit: 0)
            )
            .Code.ShouldBe("coupon.invalid_limits");
        Should
            .Throw<DomainException>(() =>
                Coupon.Create("MA12345", CouponKind.Percent, 10, From, Until, maxRedemptions: 0)
            )
            .Code.ShouldBe("coupon.invalid_limits");
        Should
            .Throw<DomainException>(() =>
                Coupon.Create("MA12345", CouponKind.Percent, 10, From, Until, minOrderAmount: -1)
            )
            .Code.ShouldBe("coupon.invalid_limits");
    }

    // ---------- Tính giảm giá ----------

    [Theory]
    [InlineData(10, 300_000, 30_000)]
    [InlineData(10, 333_335, 33_334)] // 33.333,5 làm tròn xa 0
    [InlineData(15, 100_001, 15_000)] // 15.000,15 → 15.000
    [InlineData(100, 300_000, 290_000)] // không bao giờ vượt gross − 10.000
    [InlineData(50, 15_000, 5_000)] // 7.500 nhưng chỉ được giảm tới mức thanh toán tối thiểu
    public void CalculateDiscount_Percent_RoundsAndKeepsMinimumPayable(
        decimal percent,
        decimal gross,
        decimal expected
    )
    {
        Percent(percent).CalculateDiscount(gross).ShouldBe(expected);
    }

    [Fact]
    public void CalculateDiscount_Percent_IsCappedByMaxDiscount()
    {
        var coupon = Percent(10, maxDiscount: 50_000);

        coupon.CalculateDiscount(300_000).ShouldBe(30_000);
        coupon.CalculateDiscount(1_000_000).ShouldBe(50_000);
    }

    [Fact]
    public void CalculateDiscount_Fixed_IsCappedSoStudentStillPaysMinimum()
    {
        var coupon = Fixed(50_000);

        coupon.CalculateDiscount(300_000).ShouldBe(50_000);
        coupon.CalculateDiscount(40_000).ShouldBe(30_000); // Fixed > gross − 10.000
        coupon.CalculateDiscount(20_000).ShouldBe(10_000);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10_000)]
    [InlineData(9_999)]
    public void CalculateDiscount_GrossAtOrBelowMinimum_IsZero_NeverNegative(decimal gross)
    {
        Fixed().CalculateDiscount(gross).ShouldBe(0);
        Percent().CalculateDiscount(gross).ShouldBe(0);
    }

    // ---------- Hợp lệ / không hợp lệ ----------

    [Fact]
    public void Evaluate_ValidCoupon_ReturnsNone()
    {
        Percent().Evaluate(Now, 300_000, 0).ShouldBe(CouponRejection.None);
    }

    [Fact]
    public void Evaluate_Inactive()
    {
        var coupon = Percent();
        coupon.SetActive(false);

        coupon.Evaluate(Now, 300_000, 0).ShouldBe(CouponRejection.Inactive);
    }

    [Fact]
    public void Evaluate_NotStartedYet_AndExpired_AreSeparateReasons()
    {
        var coupon = Percent();

        coupon.Evaluate(From.AddSeconds(-1), 300_000, 0).ShouldBe(CouponRejection.NotStarted);
        coupon.Evaluate(Until, 300_000, 0).ShouldBe(CouponRejection.Expired);
        coupon.Evaluate(Until.AddDays(1), 300_000, 0).ShouldBe(CouponRejection.Expired);
        coupon.Evaluate(From, 300_000, 0).ShouldBe(CouponRejection.None);
    }

    [Fact]
    public void Evaluate_MinOrder_ComparesWithGross_AndIsSkippedWhenAmountUnknown()
    {
        var coupon = Percent(minOrder: 300_000);

        coupon.Evaluate(Now, 299_999, 0).ShouldBe(CouponRejection.MinOrderNotMet);
        coupon.Evaluate(Now, 300_000, 0).ShouldBe(CouponRejection.None);
        coupon.Evaluate(Now, null, 0).ShouldBe(CouponRejection.None);
    }

    [Fact]
    public void Evaluate_Exhausted_WhenRedeemedReachesMax()
    {
        var coupon = Percent(maxRedemptions: 2);
        coupon.Redeem();
        coupon.Evaluate(Now, 300_000, 0).ShouldBe(CouponRejection.None);
        coupon.Redeem();

        coupon.Evaluate(Now, 300_000, 0).ShouldBe(CouponRejection.Exhausted);
        Should.Throw<DomainException>(coupon.Redeem).Code.ShouldBe("coupon.exhausted");
    }

    [Fact]
    public void Evaluate_UserLimit_UsesActiveRedemptionsOfThatUser()
    {
        var coupon = Percent(perUser: 2);

        coupon.Evaluate(Now, 300_000, 1).ShouldBe(CouponRejection.None);
        coupon.Evaluate(Now, 300_000, 2).ShouldBe(CouponRejection.UserLimitReached);
    }

    [Fact]
    public void Evaluate_NoDiscount_WhenGrossTooSmall()
    {
        Fixed().Evaluate(Now, 10_000, 0).ShouldBe(CouponRejection.NoDiscount);
    }

    [Fact]
    public void Release_GivesBackOneRedemption_NeverBelowZero()
    {
        var coupon = Percent(maxRedemptions: 1);
        coupon.Redeem();
        coupon.Release();
        coupon.Release();

        coupon.RedeemedCount.ShouldBe(0);
        coupon.Evaluate(Now, 300_000, 0).ShouldBe(CouponRejection.None);
    }

    // ---------- Sửa ----------

    [Fact]
    public void ChangeDiscount_AfterUse_RejectsRealChange_ButAcceptsSameValues()
    {
        var coupon = Percent(10, maxDiscount: 50_000);

        coupon.ChangeDiscount(
            "CHAOBAN10",
            CouponKind.Percent,
            10,
            50_000,
            hasEverBeenRedeemed: true
        );
        Should
            .Throw<DomainException>(() =>
                coupon.ChangeDiscount("CHAOBAN10", CouponKind.Percent, 20, 50_000, true)
            )
            .Code.ShouldBe("coupon.immutable_after_use");
        Should
            .Throw<DomainException>(() =>
                coupon.ChangeDiscount("KHAC12", CouponKind.Percent, 10, 50_000, true)
            )
            .Code.ShouldBe("coupon.immutable_after_use");
        coupon.Value.ShouldBe(10);
    }

    [Fact]
    public void ChangeDiscount_BeforeAnyUse_Changes()
    {
        var coupon = Percent();

        coupon.ChangeDiscount("moimoi", CouponKind.Fixed, 20_000, null, hasEverBeenRedeemed: false);

        coupon.Code.ShouldBe("MOIMOI");
        coupon.Kind.ShouldBe(CouponKind.Fixed);
        coupon.Value.ShouldBe(20_000);
    }

    [Fact]
    public void ChangeTerms_MaxRedemptionsBelowHeldCount_IsRejected()
    {
        var coupon = Percent(maxRedemptions: 5);
        coupon.Redeem();
        coupon.Redeem();

        Should
            .Throw<DomainException>(() => coupon.ChangeTerms(From, Until, null, 1, 1))
            .Code.ShouldBe("coupon.invalid_max_redemptions");
        coupon.ChangeTerms(From, Until.AddDays(5), 100_000, 2, 3);
        coupon.MaxRedemptions.ShouldBe(2);
        coupon.PerUserLimit.ShouldBe(3);
    }

    // ---------- Áp lên lịch đặt ----------

    [Fact]
    public void Booking_ApplyCoupon_ReducesPayable_KeepsTotalAndSessionAmounts()
    {
        var booking = NewBooking(ApprovedTutor(hourlyRate: 200_000m), durationMinutes: 90);
        var couponId = Guid.CreateVersion7();

        booking.ApplyCoupon(couponId, "CHAOBAN10", 30_000);

        booking.TotalAmount.ShouldBe(300_000);
        booking.DiscountAmount.ShouldBe(30_000);
        booking.PayableAmount.ShouldBe(270_000);
        booking.CouponId.ShouldBe(couponId);
        booking.CouponCode.ShouldBe("CHAOBAN10");
        var session = booking.Sessions.Single();
        session.Amount.ShouldBe(300_000);
        session.DiscountAmount.ShouldBe(30_000);
        session.PayableAmount.ShouldBe(270_000);
    }

    [Fact]
    public void Booking_ApplyCoupon_AllocatesDiscountAcrossSessions_SummingExactly()
    {
        // 3 buổi × 150.000 (60 phút × 150.000đ); giảm 100.000 không chia hết cho 3.
        var booking = NewBooking(
            ApprovedTutor(hourlyRate: 150_000m),
            durationMinutes: 60,
            weeks: 3
        );

        booking.ApplyCoupon(Guid.CreateVersion7(), "MA12345", 100_000);

        booking.Sessions.Sum(s => s.DiscountAmount).ShouldBe(100_000);
        booking
            .Sessions.Select(s => s.DiscountAmount)
            .OrderDescending()
            .ToArray()
            .ShouldBe([33_334m, 33_333m, 33_333m]);
        booking.Sessions.All(s => s.DiscountAmount <= s.Amount).ShouldBeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(290_001)] // payable xuống dưới 10.000
    public void Booking_ApplyCoupon_InvalidDiscount_Throws(decimal discount)
    {
        var booking = NewBooking(ApprovedTutor(hourlyRate: 200_000m), durationMinutes: 90);

        Should
            .Throw<DomainException>(() =>
                booking.ApplyCoupon(Guid.CreateVersion7(), "MA12345", discount)
            )
            .Code.ShouldBe("booking.invalid_discount");
        booking.DiscountAmount.ShouldBe(0);
    }

    [Fact]
    public void Booking_ApplyCoupon_TwiceOrAfterPayment_Throws()
    {
        var booking = NewBooking(ApprovedTutor(hourlyRate: 200_000m), durationMinutes: 90);
        booking.ApplyCoupon(Guid.CreateVersion7(), "MA12345", 10_000);

        Should.Throw<DomainException>(() =>
            booking.ApplyCoupon(Guid.CreateVersion7(), "KHAC12", 5_000)
        );

        var paid = NewPaidBooking(ApprovedTutor(hourlyRate: 200_000m), durationMinutes: 90);
        Should
            .Throw<DomainException>(() =>
                paid.ApplyCoupon(Guid.CreateVersion7(), "MA12345", 10_000)
            )
            .Code.ShouldBe("booking.invalid_status");
    }

    [Fact]
    public void Booking_Reject_RefundsOnlyWhatStudentPaid()
    {
        var booking = NewBooking(ApprovedTutor(hourlyRate: 200_000m), durationMinutes: 90);
        booking.ApplyCoupon(Guid.CreateVersion7(), "MA12345", 30_000);
        booking.MarkPaid(Now);

        booking.Reject("bận").ShouldBe(270_000);
    }

    [Fact]
    public void Booking_Cancel_Recurring_RefundsPayableOfCancelledSessionsOnly()
    {
        var booking = NewBooking(
            ApprovedTutor(hourlyRate: 150_000m),
            durationMinutes: 60,
            weeks: 3
        );
        booking.ApplyCoupon(Guid.CreateVersion7(), "MA12345", 90_000);
        booking.MarkPaid(Now);

        // Huỷ cả lịch khi còn chờ xác nhận: hoàn đúng 450.000 − 90.000.
        booking.Cancel(BookingParty.Student, null, Now, BookingPolicy.Default).ShouldBe(360_000);
    }
}
