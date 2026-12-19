using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Coupons;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Mã giảm giá qua API + job thật (ADR 0016): học viên trả <c>gross − giảm</c>, gia sư nhận đúng như không có mã, nền tảng
/// chịu phần giảm (journal Release ghi −giảm vào <c>PromotionExpense</c>). Mỗi kịch bản kiểm số dư từng tài khoản và bất
/// biến sổ cái (<see cref="LedgerAssertions"/>) + <c>/api/admin/finance/integrity</c>. Buổi 90 phút × 200.000đ = 300.000đ,
/// phí nền tảng 10%.
/// </summary>
public class CouponScenarioTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const decimal Amount = PaymentScenario.SessionAmount;
    private const decimal TutorShare = PaymentScenario.TutorShare;
    private const decimal Fee = PaymentScenario.Fee;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);
    private Guid _admin;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
        _admin = await _s.AdminAsync();
    }

    private string AdminToken => _s.AdminToken(_admin);

    // ---------- Luồng tiền ----------

    [Fact]
    public async Task PercentCoupon_IpnPayment_ReleaseKeepsTutorWhole_PlatformBearsDiscount()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxDiscount: 50_000));
        var student = await _s.StudentAsync();

        // Mã nhập chữ thường vẫn khớp (chuẩn hoá chữ hoa).
        var booking = await _s.BookAsync(student, couponCode: "chaoban10");

        var dto = await GetBookingAsync(student, booking);
        dto.GetProperty("totalAmount").GetDecimal().ShouldBe(Amount);
        dto.GetProperty("discountAmount").GetDecimal().ShouldBe(30_000m);
        dto.GetProperty("payableAmount").GetDecimal().ShouldBe(270_000m);
        dto.GetProperty("couponCode").GetString().ShouldBe("CHAOBAN10");
        var session = dto.GetProperty("sessions")[0];
        session.GetProperty("amount").GetDecimal().ShouldBe(Amount);
        session.GetProperty("discountAmount").GetDecimal().ShouldBe(30_000m);

        var txnRef = await Factory.MarkBookingPaidAsync(booking);

        var payment = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/payments/{txnRef}",
            _s.StudentToken(student)
        );
        payment.GetProperty("amount").GetDecimal().ShouldBe(270_000m);
        payment.GetProperty("discountAmount").GetDecimal().ShouldBe(30_000m);
        payment.GetProperty("couponCode").GetString().ShouldBe("CHAOBAN10");
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 270_000m),
            (LedgerAccountKey.GatewayClearing, -270_000m),
            (LedgerAccountKey.PromotionExpense, 0m)
        );
        await AssertIntegrityOkAsync();

        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);
        Factory.Time.Advance(TimeSpan.FromHours(25));
        (await _s.ReleaseAsync()).ShouldBe(1);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 0m),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee),
            (LedgerAccountKey.PromotionExpense, -30_000m),
            (LedgerAccountKey.GatewayClearing, -270_000m)
        );
        await AssertIntegrityOkAsync();

        var today = DateOnly.FromDateTime(Factory.Time.GetUtcNow().UtcDateTime);
        var summary = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/admin/finance/summary?from={today.AddDays(-3):yyyy-MM-dd}&to={today.AddDays(1):yyyy-MM-dd}",
            AdminToken
        );
        summary.GetProperty("promotionsFunded").GetDecimal().ShouldBe(30_000m);
        summary.GetProperty("gatewayInflow").GetDecimal().ShouldBe(270_000m);
        summary.GetProperty("platformFees").GetDecimal().ShouldBe(Fee);

        var list = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/bookings?as=student",
            _s.StudentToken(student)
        );
        var row = list.GetProperty("items")[0];
        row.GetProperty("discountAmount").GetDecimal().ShouldBe(30_000m);
        row.GetProperty("couponCode").GetString().ShouldBe("CHAOBAN10");
        row.GetProperty("payableAmount").GetDecimal().ShouldBe(270_000m);
    }

    [Fact]
    public async Task FixedCoupon_WalletPayment_EscrowHoldsOnlyPaidAmount_ThenReleases()
    {
        await CreateCouponAsync(Fixed("GIAM50K", 50_000, minOrder: 300_000));
        var student = await _s.StudentAsync();
        // Nạp ví: lịch đầu bị gia sư từ chối ⇒ hoàn 300.000 vào Available.
        var first = await _s.BookPaidAsync(student);
        await _s.RejectAsync(first);
        await Factory.ShouldHaveBalancesAsync((LedgerAccountKey.Available(student), Amount));

        var booking = await _s.BookPaidWithWalletAsync(
            student,
            _s.Start(days: 1),
            couponCode: "GIAM50K"
        );

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(student), 50_000m),
            (LedgerAccountKey.Escrow(student), 250_000m),
            (LedgerAccountKey.PromotionExpense, 0m)
        );
        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);
        Factory.Time.Advance(TimeSpan.FromHours(25));
        (await _s.ReleaseAsync()).ShouldBe(1);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 50_000m),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee),
            (LedgerAccountKey.PromotionExpense, -50_000m)
        );
        await AssertIntegrityOkAsync();
    }

    [Fact]
    public async Task TutorRejectsPaidBooking_RefundsExactlyWhatStudentPaid_AndReleasesRedemption()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxDiscount: 50_000));
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, couponCode: "CHAOBAN10");

        await _s.RejectAsync(booking);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 270_000m),
            (LedgerAccountKey.GatewayClearing, -270_000m),
            (LedgerAccountKey.PromotionExpense, 0m),
            (LedgerAccountKey.PlatformRevenue, 0m)
        );
        (await Factory.JournalCountAsync("Refund", booking)).ShouldBe(1);
        // Gia sư từ chối (hoàn 100%, lỗi phía gia sư): trả lượt dùng mã.
        (await CouponAsync("CHAOBAN10"))
            .GetProperty("redeemedCount")
            .GetInt32()
            .ShouldBe(0);
        await AssertIntegrityOkAsync();
    }

    [Fact]
    public async Task PaidBookingExpiresUnconfirmed_RefundsPaidAmount_AndReleasesRedemption()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxDiscount: 50_000));
        var student = await _s.StudentAsync();
        await _s.BookPaidAsync(student, couponCode: "CHAOBAN10");
        Factory.Time.Advance(TimeSpan.FromHours(49));

        (await SendAsync(new ExpirePendingBookingsCommand())).ShouldBe(1);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 270_000m)
        );
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(0);
        await AssertIntegrityOkAsync();
    }

    [Fact]
    public async Task StudentCancelsPaidBooking_KeepsRedemption()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxDiscount: 50_000));
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, couponCode: "CHAOBAN10");

        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/cancel",
                _s.StudentToken(student),
                new { }
            )
        );

        // Học viên tự huỷ lịch đã trả: hoàn tiền nhưng giữ lượt (không cho cày mã bằng đặt-huỷ).
        (await CouponAsync("CHAOBAN10"))
            .GetProperty("redeemedCount")
            .GetInt32()
            .ShouldBe(1);
        await AssertIntegrityOkAsync();
    }

    [Fact]
    public async Task TutorRejectsPaidBooking_FreesLastRedemptionForSomeoneElse()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxRedemptions: 1));
        var student = await _s.StudentAsync();
        var other = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, couponCode: "CHAOBAN10");
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.PostBookingAsync(other, _s.Start(days: 1), couponCode: "CHAOBAN10"),
            HttpStatusCode.BadRequest,
            "coupon.exhausted"
        );

        await _s.RejectAsync(booking);

        await _s.BookAsync(other, _s.Start(days: 1), couponCode: "CHAOBAN10");
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(1);
        await AssertIntegrityOkAsync();
    }

    [Fact]
    public async Task SecondUnpaidBookingWithCoupon_IsRejected_UntilFirstIsPaid()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", perUserLimit: 5));
        var student = await _s.StudentAsync();
        var tutor2 = await _s.TutorAsync(200_000m);
        var first = await _s.BookAsync(student, couponCode: "CHAOBAN10");

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.PostBookingAsync(
                student,
                _s.Start(days: 1),
                tutor: tutor2,
                couponCode: "CHAOBAN10"
            ),
            HttpStatusCode.Conflict,
            "coupon.pending_payment_exists"
        );
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(1);

        await Factory.MarkBookingPaidAsync(first);
        await _s.BookAsync(student, _s.Start(days: 1), tutor: tutor2, couponCode: "CHAOBAN10");
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task FirstUnpaidBookingPastPaymentTimeout_DoesNotBlockCoupon_BeforeExpiryJobRuns()
    {
        // Đợt 10 (rà luồng cũ #2): lịch đầu quá hạn giữ chỗ nhưng job chưa chạy ⇒ không còn chặn nhầm.
        await CreateCouponAsync(Percent("CHAOBAN10", perUserLimit: 5));
        var student = await _s.StudentAsync();
        var tutor2 = await _s.TutorAsync(200_000m);
        await _s.BookAsync(student, couponCode: "CHAOBAN10");
        Factory.Time.Advance(TimeSpan.FromMinutes(16));

        await _s.BookAsync(student, _s.Start(days: 1), tutor: tutor2, couponCode: "CHAOBAN10");
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task BookingWithCoupon_IsRateLimitedPerUser_AgainstCodeGuessing()
    {
        var student = await _s.StudentAsync();
        var other = await _s.StudentAsync();

        for (var i = 0; i < CouponAttemptLimiter.PermitLimit; i++)
        {
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.PostBookingAsync(student, couponCode: $"KHONGCO{i}"),
                HttpStatusCode.NotFound,
                "coupon.not_found"
            );
        }

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.PostBookingAsync(student, couponCode: "KHONGCO99"),
            HttpStatusCode.TooManyRequests,
            "coupon.rate_limited"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.PostBookingAsync(other, couponCode: "KHONGCO"),
            HttpStatusCode.NotFound,
            "coupon.not_found"
        );
        Factory.Time.Advance(CouponAttemptLimiter.Window + TimeSpan.FromSeconds(1));
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.PostBookingAsync(student, couponCode: "KHONGCO99"),
            HttpStatusCode.NotFound,
            "coupon.not_found"
        );
    }

    [Fact]
    public async Task Dispute_ResolvedAsRefund_ReturnsPaidAmountOnly()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxDiscount: 50_000));
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, couponCode: "CHAOBAN10");
        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/sessions/{session.Id}/dispute",
                _s.StudentToken(student),
                new { reason = "Không học" }
            )
        );
        var disputes = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/admin/disputes?status=Open&page=1&pageSize=10",
            AdminToken
        );
        var disputeId = disputes.GetProperty("items")[0].GetProperty("id").GetGuid();

        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/admin/disputes/{disputeId}/resolve",
                AdminToken,
                new { action = "refund", note = "Hoàn tiền" }
            )
        );

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 270_000m),
            (LedgerAccountKey.Available(_s.Tutor.UserId), 0m),
            (LedgerAccountKey.PlatformRevenue, 0m),
            (LedgerAccountKey.PromotionExpense, 0m)
        );
        await AssertIntegrityOkAsync();
    }

    [Fact]
    public async Task Dispute_ResolvedAsRelease_PaysTutorWholeAndPlatformBearsDiscount()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxDiscount: 50_000));
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, couponCode: "CHAOBAN10");
        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/sessions/{session.Id}/dispute",
                _s.StudentToken(student),
                new { reason = "Không hài lòng" }
            )
        );
        var disputes = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/admin/disputes?status=Open&page=1&pageSize=10",
            AdminToken
        );
        var disputeId = disputes.GetProperty("items")[0].GetProperty("id").GetGuid();

        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/admin/disputes/{disputeId}/resolve",
                AdminToken,
                new { action = "release", note = "Buổi học diễn ra" }
            )
        );

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 0m),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee),
            (LedgerAccountKey.PromotionExpense, -30_000m)
        );
        await AssertIntegrityOkAsync();
    }

    [Fact]
    public async Task Recurring_DiscountSplitPerSession_PartialReleaseThenCancelRefundsRemainingPaid()
    {
        await CreateCouponAsync(Fixed("GIAM50K", 50_000, minOrder: 300_000));
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, weeks: 4, couponCode: "GIAM50K");
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 4 * Amount - 50_000m),
            (LedgerAccountKey.GatewayClearing, -(4 * Amount - 50_000m))
        );
        await _s.ConfirmAsync(booking);
        var sessions = (await _s.BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).ToList();
        sessions.ShouldAllBe(s => s.DiscountAmount == 12_500m);
        var first = sessions[0];
        Factory.Time.Advance(first.EndsAt.AddMinutes(5) - Factory.Time.GetUtcNow());
        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/sessions/{first.Id}/complete",
                _s.TutorToken(),
                new { }
            )
        );
        Factory.Time.Advance(TimeSpan.FromHours(25));
        (await _s.ReleaseAsync()).ShouldBe(1);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 3 * (Amount - 12_500m)),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee),
            (LedgerAccountKey.PromotionExpense, -12_500m)
        );

        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/cancel",
                _s.StudentToken(student),
                new { }
            )
        );

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 3 * (Amount - 12_500m)),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee),
            (LedgerAccountKey.PromotionExpense, -12_500m)
        );
        await AssertIntegrityOkAsync();
    }

    [Fact]
    public async Task BookingWithoutCoupon_IsUnchanged()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);

        var dto = await GetBookingAsync(student, booking);
        dto.GetProperty("discountAmount").GetDecimal().ShouldBe(0m);
        dto.GetProperty("payableAmount").GetDecimal().ShouldBe(Amount);
        dto.GetProperty("couponCode").ValueKind.ShouldBe(JsonValueKind.Null);
        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);
        Factory.Time.Advance(TimeSpan.FromHours(25));
        await _s.ReleaseAsync();
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee),
            (LedgerAccountKey.PromotionExpense, 0m)
        );
    }

    // ---------- Trả lại lượt dùng ----------

    [Fact]
    public async Task StudentCancelsUnpaidBooking_ReleasesRedemption_AndCodeIsUsableAgain()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxRedemptions: 1));
        var student = await _s.StudentAsync();
        var booking = await _s.BookAsync(student, couponCode: "CHAOBAN10");
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(1);

        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/cancel",
                _s.StudentToken(student),
                new { }
            )
        );

        var coupon = await CouponAsync("CHAOBAN10");
        coupon.GetProperty("redeemedCount").GetInt32().ShouldBe(0);
        var redemptions = await RedemptionsAsync(coupon.GetProperty("id").GetGuid());
        redemptions.GetProperty("totalCount").GetInt32().ShouldBe(1);
        redemptions
            .GetProperty("items")[0]
            .GetProperty("releasedAt")
            .ValueKind.ShouldNotBe(JsonValueKind.Null);

        // Mã còn 1 lượt, học viên dùng lại được cho lịch khác.
        await _s.BookAsync(student, _s.Start(days: 1), couponCode: "CHAOBAN10");
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(1);
        await AssertIntegrityOkAsync();
    }

    [Fact]
    public async Task UnpaidBookingExpires_ReleasesRedemption()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxRedemptions: 1));
        var student = await _s.StudentAsync();
        await _s.BookAsync(student, couponCode: "CHAOBAN10");
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(1);
        Factory.Time.Advance(TimeSpan.FromMinutes(20));

        (await SendAsync(new ExpirePendingBookingsCommand())).ShouldBe(1);

        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(0);
        // Chạy lại không trả lượt lần hai.
        (await SendAsync(new ExpirePendingBookingsCommand())).ShouldBe(0);
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(0);
    }

    // ---------- Giới hạn ----------

    [Fact]
    public async Task ParallelBookings_NeverExceedMaxRedemptions()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", maxRedemptions: 2));
        var buyers = new List<(Guid Student, TutorProfile Tutor)>();
        for (var i = 0; i < 6; i++)
        {
            buyers.Add((await _s.StudentAsync(), await _s.TutorAsync(200_000m)));
        }

        var responses = await Task.WhenAll(
            buyers.Select(b =>
                _s.PostBookingAsync(b.Student, tutor: b.Tutor, couponCode: "CHAOBAN10")
            )
        );

        var created = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        created.ShouldBe(2);
        foreach (var response in responses.Where(r => r.StatusCode != HttpStatusCode.Created))
        {
            await PaymentScenario.ShouldBeProblemAsync(
                response,
                HttpStatusCode.BadRequest,
                "coupon.exhausted"
            );
        }

        foreach (var response in responses.Where(r => r.StatusCode == HttpStatusCode.Created))
        {
            response.Dispose();
        }

        var coupon = await CouponAsync("CHAOBAN10");
        coupon.GetProperty("redeemedCount").GetInt32().ShouldBe(2);
        (await RedemptionsAsync(coupon.GetProperty("id").GetGuid()))
            .GetProperty("totalCount")
            .GetInt32()
            .ShouldBe(2);
    }

    [Fact]
    public async Task PerUserLimit_SecondBookingWithSameCode_IsRejected_AndCreatesNothing()
    {
        await CreateCouponAsync(Percent("CHAOBAN10", perUserLimit: 1));
        var student = await _s.StudentAsync();
        var other = await _s.StudentAsync();
        var tutor2 = await _s.TutorAsync(200_000m);
        await _s.BookPaidAsync(student, couponCode: "CHAOBAN10");

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.PostBookingAsync(
                student,
                _s.Start(days: 1),
                tutor: tutor2,
                couponCode: "CHAOBAN10"
            ),
            HttpStatusCode.BadRequest,
            "coupon.user_limit_reached"
        );

        (await BookingCountAsync(student)).ShouldBe(1);
        (await CouponAsync("CHAOBAN10")).GetProperty("redeemedCount").GetInt32().ShouldBe(1);
        var verdict = await ValidateAsync(student, "CHAOBAN10", 300_000);
        verdict.GetProperty("valid").GetBoolean().ShouldBeFalse();
        verdict.GetProperty("reason").GetString().ShouldBe("coupon.user_limit_reached");
        (await ValidateAsync(other, "CHAOBAN10", 300_000))
            .GetProperty("valid")
            .GetBoolean()
            .ShouldBeTrue();
    }

    [Fact]
    public async Task UnusableCoupons_AreRejectedAtBooking_WithoutCreatingBooking()
    {
        var now = Factory.Time.GetUtcNow();
        await CreateCouponAsync(
            Percent("HETHAN", validFrom: now.AddDays(-10), validUntil: now.AddDays(-1))
        );
        await CreateCouponAsync(Percent("CHUABAT", validFrom: now.AddDays(1)));
        await CreateCouponAsync(Percent("DATTAT", isActive: false));
        await CreateCouponAsync(Percent("TOITHIEU", minOrder: 400_000));
        var student = await _s.StudentAsync();

        // Đặt lịch gộp hết hạn / chưa tới hạn / đã tắt / không tồn tại thành một lỗi chung (chống dò mã).
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.PostBookingAsync(student, couponCode: "HETHAN"),
            HttpStatusCode.NotFound,
            "coupon.not_found"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.PostBookingAsync(student, couponCode: "TOITHIEU"),
            HttpStatusCode.BadRequest,
            "coupon.min_order_not_met"
        );
        // Chưa tới hạn, đã tắt và không tồn tại cùng một lỗi (không lộ trạng thái nội bộ).
        foreach (var code in new[] { "CHUABAT", "DATTAT", "KHONGCO" })
        {
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.PostBookingAsync(student, couponCode: code),
                HttpStatusCode.NotFound,
                "coupon.not_found"
            );
        }

        (await BookingCountAsync(student)).ShouldBe(0);
        (await CouponAsync("HETHAN")).GetProperty("redeemedCount").GetInt32().ShouldBe(0);
    }

    [Fact]
    public async Task BlankCouponCode_IsIgnored_AndOverlongIsValidationError()
    {
        var student = await _s.StudentAsync();
        using var ok = await _s.PostBookingAsync(student, couponCode: "   ");
        ok.StatusCode.ShouldBe(HttpStatusCode.Created, await PaymentScenario.TextAsync(ok));

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.PostBookingAsync(
                student,
                _s.Start(days: 1),
                tutor: await _s.TutorAsync(200_000m),
                couponCode: new string('A', 65)
            ),
            HttpStatusCode.BadRequest,
            "validation_failed"
        );
    }

    // ---------- Kiểm mã (học viên) ----------

    [Fact]
    public async Task Validate_ReturnsDiscountAndFinalAmount_WithoutLeakingInternalLimits()
    {
        await CreateCouponAsync(
            Percent("CHAOBAN10", maxDiscount: 50_000, minOrder: 100_000, maxRedemptions: 7)
        );
        var student = await _s.StudentAsync();

        var withAmount = await ValidateAsync(student, " chaoban10 ", 300_000);
        withAmount.GetProperty("valid").GetBoolean().ShouldBeTrue();
        withAmount.GetProperty("code").GetString().ShouldBe("CHAOBAN10");
        withAmount.GetProperty("kind").GetString().ShouldBe("Percent");
        withAmount.GetProperty("value").GetDecimal().ShouldBe(10m);
        withAmount.GetProperty("discountAmount").GetDecimal().ShouldBe(30_000m);
        withAmount.GetProperty("finalAmount").GetDecimal().ShouldBe(270_000m);
        withAmount.GetProperty("reason").ValueKind.ShouldBe(JsonValueKind.Null);
        var names = withAmount.EnumerateObject().Select(p => p.Name).ToList();
        names.ShouldNotContain("maxDiscount");
        names.ShouldNotContain("minOrderAmount");
        names.ShouldNotContain("maxRedemptions");
        names.ShouldNotContain("redeemedCount");
        names.ShouldNotContain("perUserLimit");

        var capped = await ValidateAsync(student, "CHAOBAN10", 1_000_000);
        capped.GetProperty("discountAmount").GetDecimal().ShouldBe(50_000m);
        capped.GetProperty("finalAmount").GetDecimal().ShouldBe(950_000m);

        var noAmount = await ValidateAsync(student, "CHAOBAN10", null);
        noAmount.GetProperty("valid").GetBoolean().ShouldBeTrue();
        noAmount.GetProperty("discountAmount").ValueKind.ShouldBe(JsonValueKind.Null);
        noAmount.GetProperty("finalAmount").ValueKind.ShouldBe(JsonValueKind.Null);

        var below = await ValidateAsync(student, "CHAOBAN10", 99_999);
        below.GetProperty("valid").GetBoolean().ShouldBeFalse();
        below.GetProperty("reason").GetString().ShouldBe("coupon.min_order_not_met");
        below.GetProperty("message").GetString().ShouldNotBeNullOrWhiteSpace();
        below.GetProperty("kind").ValueKind.ShouldBe(JsonValueKind.Null);
        below.GetProperty("discountAmount").ValueKind.ShouldBe(JsonValueKind.Null);

        var unknown = await ValidateAsync(student, "KHONGCO", 300_000);
        unknown.GetProperty("valid").GetBoolean().ShouldBeFalse();
        unknown.GetProperty("reason").GetString().ShouldBe("coupon.not_found");
        // Không giữ lượt.
        (await CouponAsync("CHAOBAN10"))
            .GetProperty("redeemedCount")
            .GetInt32()
            .ShouldBe(0);
    }

    [Fact]
    public async Task Validate_InvalidInput_AndAuthorization()
    {
        var student = await _s.StudentAsync();
        foreach (
            var body in new object[]
            {
                new { code = "" },
                new { },
                new { code = "ABC", amount = 0 },
            }
        )
        {
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(
                    HttpMethod.Post,
                    "/api/coupons/validate",
                    _s.StudentToken(student),
                    body
                ),
                HttpStatusCode.BadRequest,
                "validation_failed"
            );
        }

        using var anonymous = await Factory
            .CreateClient()
            .PostAsJsonAsync("/api/coupons/validate", new { code = "ABC" }, Ct);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        foreach (var token in new[] { _s.TutorToken(), AdminToken })
        {
            using var response = await _s.SendAsync(
                HttpMethod.Post,
                "/api/coupons/validate",
                token,
                new { code = "ABC" }
            );
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact]
    public async Task Validate_OverUserLimit_Returns429_ThenOtherUserIsUnaffected()
    {
        await using var host = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:CouponValidate:PermitLimit", "2")
        );
        using var client = host.CreateClient();
        var student = await _s.StudentAsync();
        var other = await _s.StudentAsync();

        for (var i = 0; i < 2; i++)
        {
            using var ok = await SendAsync(client, student, "ABC123");
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        await PaymentScenario.ShouldBeProblemAsync(
            await SendAsync(client, student, "ABC123"),
            HttpStatusCode.TooManyRequests,
            "rate_limited"
        );
        using var fine = await SendAsync(client, other, "ABC123");
        fine.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // ---------- Quản trị ----------

    [Fact]
    public async Task Admin_CreateListUpdate_AndRulesAfterUse()
    {
        var created = await CreateCouponAsync(Percent("chaoban10", maxDiscount: 50_000));
        created.GetProperty("code").GetString().ShouldBe("CHAOBAN10");
        created.GetProperty("redeemedCount").GetInt32().ShouldBe(0);
        created.GetProperty("perUserLimit").GetInt32().ShouldBe(1);
        created.GetProperty("isActive").GetBoolean().ShouldBeTrue();
        var id = created.GetProperty("id").GetGuid();

        // Trùng mã (khác hoa thường) → 409; dữ liệu sai → 400.
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                "/api/admin/coupons",
                AdminToken,
                Percent("ChaoBan10")
            ),
            HttpStatusCode.Conflict,
            "coupon.code_taken"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, "/api/admin/coupons", AdminToken, Percent("a!")),
            HttpStatusCode.BadRequest,
            "coupon.invalid_code"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                "/api/admin/coupons",
                AdminToken,
                Percent("QUA100", value: 150)
            ),
            HttpStatusCode.BadRequest,
            "coupon.invalid_value"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                "/api/admin/coupons",
                AdminToken,
                Fixed("FIXMAX", 5_000, maxDiscount: 1_000)
            ),
            HttpStatusCode.BadRequest,
            "coupon.invalid_max_discount"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                "/api/admin/coupons",
                AdminToken,
                new
                {
                    code = "",
                    kind = "Percent",
                    value = 10,
                }
            ),
            HttpStatusCode.BadRequest,
            "validation_failed"
        );
        await CreateCouponAsync(Fixed("GIAM50K", 50_000, isActive: false));

        var list = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/admin/coupons?page=1&pageSize=1",
            AdminToken
        );
        list.GetProperty("totalCount").GetInt32().ShouldBe(2);
        list.GetProperty("items").GetArrayLength().ShouldBe(1);
        (await _s.SendOkAsync(HttpMethod.Get, "/api/admin/coupons?isActive=false", AdminToken))
            .GetProperty("totalCount")
            .GetInt32()
            .ShouldBe(1);
        (await _s.SendOkAsync(HttpMethod.Get, "/api/admin/coupons?search=ban", AdminToken))
            .GetProperty("items")[0]
            .GetProperty("code")
            .GetString()
            .ShouldBe("CHAOBAN10");

        // Chưa có lượt dùng: đổi tự do (kể cả loại/giá trị/mã).
        var changed = await _s.SendOkAsync(
            HttpMethod.Put,
            $"/api/admin/coupons/{id}",
            AdminToken,
            Percent("CHAOBAN20", value: 20, maxDiscount: 60_000)
        );
        changed.GetProperty("code").GetString().ShouldBe("CHAOBAN20");
        changed.GetProperty("value").GetDecimal().ShouldBe(20m);

        // Có lượt dùng: không đổi Code/Kind/Value/MaxDiscount; hạn/giới hạn/bật tắt đổi được.
        var student = await _s.StudentAsync();
        await _s.BookAsync(student, couponCode: "CHAOBAN20");
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Put,
                $"/api/admin/coupons/{id}",
                AdminToken,
                Percent("CHAOBAN20", value: 50, maxDiscount: 60_000)
            ),
            HttpStatusCode.Conflict,
            "coupon.immutable_after_use"
        );
        var tuned = await _s.SendOkAsync(
            HttpMethod.Put,
            $"/api/admin/coupons/{id}",
            AdminToken,
            Percent("CHAOBAN20", value: 20, maxDiscount: 60_000, maxRedemptions: 1, perUserLimit: 2)
        );
        tuned.GetProperty("maxRedemptions").GetInt32().ShouldBe(1);
        tuned.GetProperty("perUserLimit").GetInt32().ShouldBe(2);
        tuned.GetProperty("redeemedCount").GetInt32().ShouldBe(1);
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Put,
                $"/api/admin/coupons/{Guid.NewGuid()}",
                AdminToken,
                Percent("KHAC12")
            ),
            HttpStatusCode.NotFound,
            "coupon.not_found"
        );

        var off = await _s.SendOkAsync(
            HttpMethod.Put,
            $"/api/admin/coupons/{id}",
            AdminToken,
            Percent("CHAOBAN20", value: 20, maxDiscount: 60_000, isActive: false)
        );
        off.GetProperty("isActive").GetBoolean().ShouldBeFalse();
        var verdict = await ValidateAsync(student, "CHAOBAN20", 300_000);
        verdict.GetProperty("reason").GetString().ShouldBe("coupon.not_found");

        var redemptions = await RedemptionsAsync(id);
        redemptions.GetProperty("totalCount").GetInt32().ShouldBe(1);
        var item = redemptions.GetProperty("items")[0];
        item.GetProperty("userId").GetGuid().ShouldBe(student);
        item.GetProperty("userName").GetString().ShouldBe("Học viên");
        item.GetProperty("discountAmount").GetDecimal().ShouldBe(60_000m);
        item.GetProperty("releasedAt").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Admin_CannotLowerMaxRedemptionsBelowHeldCount()
    {
        var created = await CreateCouponAsync(
            Percent("CHAOBAN10", maxRedemptions: 5, perUserLimit: 3)
        );
        var id = created.GetProperty("id").GetGuid();
        var student = await _s.StudentAsync();
        await _s.BookPaidAsync(student, couponCode: "CHAOBAN10");
        await _s.BookAsync(
            student,
            _s.Start(days: 1),
            tutor: await _s.TutorAsync(200_000m),
            couponCode: "CHAOBAN10"
        );

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Put,
                $"/api/admin/coupons/{id}",
                AdminToken,
                Percent("CHAOBAN10", maxRedemptions: 1, perUserLimit: 3)
            ),
            HttpStatusCode.Conflict,
            "coupon.invalid_max_redemptions"
        );
    }

    [Theory]
    [InlineData("GET", "/api/admin/coupons")]
    [InlineData("POST", "/api/admin/coupons")]
    [InlineData("PUT", "/api/admin/coupons/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/api/admin/coupons/00000000-0000-0000-0000-000000000001/redemptions")]
    public async Task AdminEndpoints_Unauthenticated401_StudentAndTutor403(
        string method,
        string url
    )
    {
        var student = await _s.StudentAsync();
        var http = new HttpMethod(method);
        object body = Percent("CHAOBAN10");

        using var anonymous = await SendRawAsync(http, url, null, body);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        foreach (var token in new[] { _s.StudentToken(student), _s.TutorToken() })
        {
            using var response = await SendRawAsync(http, url, token, body);
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    // ---------- Hỗ trợ ----------

    private sealed record CouponBody(
        string Code,
        string Kind,
        decimal Value,
        decimal? MaxDiscount,
        decimal? MinOrderAmount,
        DateTimeOffset ValidFrom,
        DateTimeOffset ValidUntil,
        int? MaxRedemptions,
        int PerUserLimit,
        bool IsActive
    );

    private CouponBody Percent(
        string code,
        decimal value = 10,
        decimal? maxDiscount = null,
        decimal? minOrder = null,
        int? maxRedemptions = null,
        int perUserLimit = 1,
        DateTimeOffset? validFrom = null,
        DateTimeOffset? validUntil = null,
        bool isActive = true
    ) =>
        new(
            code,
            "Percent",
            value,
            maxDiscount,
            minOrder,
            validFrom ?? Factory.Time.GetUtcNow().AddDays(-1),
            validUntil ?? Factory.Time.GetUtcNow().AddDays(30),
            maxRedemptions,
            perUserLimit,
            isActive
        );

    private CouponBody Fixed(
        string code,
        decimal value,
        decimal? minOrder = null,
        decimal? maxDiscount = null,
        bool isActive = true
    ) =>
        new(
            code,
            "Fixed",
            value,
            maxDiscount,
            minOrder,
            Factory.Time.GetUtcNow().AddDays(-1),
            Factory.Time.GetUtcNow().AddDays(30),
            null,
            1,
            isActive
        );

    private Task<JsonElement> CreateCouponAsync(CouponBody body) =>
        _s.SendOkAsync(
            HttpMethod.Post,
            "/api/admin/coupons",
            AdminToken,
            body,
            HttpStatusCode.Created
        );

    private async Task<JsonElement> CouponAsync(string code)
    {
        var page = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/admin/coupons?search={code}",
            AdminToken
        );
        return page.GetProperty("items")[0];
    }

    private Task<JsonElement> RedemptionsAsync(Guid couponId) =>
        _s.SendOkAsync(HttpMethod.Get, $"/api/admin/coupons/{couponId}/redemptions", AdminToken);

    private Task<JsonElement> GetBookingAsync(Guid student, Guid booking) =>
        _s.SendOkAsync(HttpMethod.Get, $"/api/bookings/{booking}", _s.StudentToken(student));

    private async Task<int> BookingCountAsync(Guid student) =>
        (await _s.SendOkAsync(HttpMethod.Get, "/api/bookings?as=student", _s.StudentToken(student)))
            .GetProperty("totalCount")
            .GetInt32();

    private Task<JsonElement> ValidateAsync(Guid student, string code, decimal? amount) =>
        _s.SendOkAsync(
            HttpMethod.Post,
            "/api/coupons/validate",
            _s.StudentToken(student),
            new { code, amount }
        );

    private Task<HttpResponseMessage> SendAsync(HttpClient client, Guid student, string code)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/coupons/validate")
        {
            Content = JsonContent.Create(new { code }),
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer",
            _s.StudentToken(student)
        );
        return client.SendAsync(request, Ct);
    }

    private Task<HttpResponseMessage> SendRawAsync(
        HttpMethod method,
        string url,
        string? token,
        object body
    )
    {
        var request = new HttpRequestMessage(method, url)
        {
            Content = method == HttpMethod.Get ? null : JsonContent.Create(body),
        };
        if (token is not null)
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                token
            );
        }

        return Factory.CreateClient().SendAsync(request, Ct);
    }

    private async Task AssertIntegrityOkAsync()
    {
        var integrity = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/admin/finance/integrity",
            AdminToken
        );
        integrity.GetProperty("ok").GetBoolean().ShouldBeTrue(integrity.ToString());
    }

    private async Task<TResponse> SendAsync<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = Factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
    }
}
