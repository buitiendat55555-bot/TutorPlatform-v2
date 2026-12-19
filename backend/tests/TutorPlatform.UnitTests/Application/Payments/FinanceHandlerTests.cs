using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Admin.Finance;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Domain.Ledger;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Payments;

/// <summary>
/// Handler đối soát admin (GD3 Task 6): khoảng ngày giờ VN → khoảng UTC nửa mở, giới hạn 366 ngày, báo cáo toàn vẹn
/// (tên kiểm tra ổn định, mô tả tiếng Việt, liệt kê tài khoản lệch).
/// </summary>
public class FinanceHandlerTests
{
    private readonly Guid _userId = Guid.CreateVersion7();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FinanceSummary_DefaultRange_IsLast30VietnamDays_AsUtcHalfOpenRange()
    {
        var finance = Substitute.For<IFinanceReadService>();
        finance
            .GetTotalsAsync(
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(new FinanceTotals(1, 2, 3, 4, 5, 6, 7, 8, 9));
        // 2026-11-05 20:00 UTC = 2026-11-06 03:00 giờ VN.
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 11, 5, 20, 0, 0, TimeSpan.Zero));

        var result = await new GetFinanceSummaryQueryHandler(
            finance,
            BookingSettings.CreateDefault(),
            time
        ).Handle(new GetFinanceSummaryQuery(), Ct);

        result.Value.To.ShouldBe(new DateOnly(2026, 11, 6));
        result.Value.From.ShouldBe(new DateOnly(2026, 10, 8));
        result.Value.Withdrawn.ShouldBe(7);
        await finance
            .Received(1)
            .GetTotalsAsync(
                new DateTimeOffset(2026, 10, 7, 17, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 11, 6, 17, 0, 0, TimeSpan.Zero),
                Arg.Any<CancellationToken>()
            );
    }

    [Theory]
    [InlineData(2026, 11, 6, 2026, 11, 5, false)]
    [InlineData(2025, 11, 5, 2026, 11, 5, true)]
    [InlineData(2025, 11, 4, 2026, 11, 5, false)]
    public void FinanceSummaryValidator_RangeAtMost366Days(
        int fy,
        int fm,
        int fd,
        int ty,
        int tm,
        int td,
        bool valid
    )
    {
        new GetFinanceSummaryQueryValidator()
            .Validate(
                new GetFinanceSummaryQuery(new DateOnly(fy, fm, fd), new DateOnly(ty, tm, td))
            )
            .IsValid.ShouldBe(valid);
    }

    [Fact]
    public void IntegrityReport_AllOk_WhenFactsClean()
    {
        var report = IntegrityReport.Build(CleanFacts(), Now);

        report.Ok.ShouldBeTrue();
        report.Checks.Count.ShouldBe(6);
        report.Checks.ShouldAllBe(c => c.Ok && c.Detail == "Đạt.");
    }

    [Fact]
    public void IntegrityReport_ListsMismatchedAccounts_AndOnlyFailsAffectedChecks()
    {
        var accountId = Guid.CreateVersion7();
        var facts = CleanFacts() with
        {
            TotalBalance = 1000m,
            MismatchedAccountCount = 1,
            MismatchedAccounts =
            [
                new AccountMismatch(
                    accountId,
                    _userId,
                    LedgerAccountType.Available,
                    201_000m,
                    200_000m
                ),
            ],
        };

        var report = IntegrityReport.Build(facts, Now);

        report.Ok.ShouldBeFalse();
        var byName = report.Checks.ToDictionary(c => c.Name);
        byName[IntegrityReport.TotalBalanceZero].Ok.ShouldBeFalse();
        byName[IntegrityReport.AccountBalancesMatchEntries]
            .Detail.ShouldBe(
                $"1 tài khoản có số dư khác tổng bút toán: {accountId} (Available): số dư 201.000đ, tổng bút toán 200.000đ"
            );
        byName[IntegrityReport.JournalsBalanced].Ok.ShouldBeTrue();
        byName[IntegrityReport.EscrowMatchesHeldSessions].Ok.ShouldBeTrue();
    }

    [Fact]
    public async Task FinanceTrend_GroupsByVietnamDay_FillsEmptyDaysWithZero()
    {
        var finance = Substitute.For<IFinanceReadService>();
        // 2026-11-05 18:30 UTC = 2026-11-06 01:30 giờ VN → thuộc ngày 06 dù UTC còn ngày 05.
        finance
            .ListMovementsAsync(
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(
                [
                    new FinanceMovement(
                        new DateTimeOffset(2026, 11, 5, 18, 30, 0, TimeSpan.Zero),
                        FinanceMovementKind.GatewayInflow,
                        300_000m
                    ),
                    new FinanceMovement(
                        new DateTimeOffset(2026, 11, 5, 16, 59, 0, TimeSpan.Zero),
                        FinanceMovementKind.GatewayInflow,
                        200_000m
                    ),
                    new FinanceMovement(
                        new DateTimeOffset(2026, 11, 6, 2, 0, 0, TimeSpan.Zero),
                        FinanceMovementKind.PlatformFees,
                        30_000m
                    ),
                    new FinanceMovement(
                        new DateTimeOffset(2026, 11, 6, 2, 0, 0, TimeSpan.Zero),
                        FinanceMovementKind.ReleasedToTutors,
                        270_000m
                    ),
                ]
            );
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 11, 6, 3, 0, 0, TimeSpan.Zero));

        var result = await new GetFinanceTrendQueryHandler(
            finance,
            BookingSettings.CreateDefault(),
            time
        ).Handle(new GetFinanceTrendQuery(new DateOnly(2026, 11, 3), new DateOnly(2026, 11, 7)), Ct);

        var days = result.Value.Days;
        days.Select(d => d.Date.Day).ShouldBe([3, 4, 5, 6, 7]);
        days[2].GatewayInflow.ShouldBe(200_000m); // 23:59 giờ VN ngày 05
        days[3].GatewayInflow.ShouldBe(300_000m);
        days[3].PlatformFees.ShouldBe(30_000m);
        days[3].ReleasedToTutors.ShouldBe(270_000m);
        days[0].ShouldBe(new FinanceTrendPointDto(new DateOnly(2026, 11, 3), 0m, 0m, 0m));
        days[4].GatewayInflow.ShouldBe(0m);
        await finance
            .Received(1)
            .ListMovementsAsync(
                new DateTimeOffset(2026, 11, 2, 17, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 11, 7, 17, 0, 0, TimeSpan.Zero),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task FinanceTrend_DefaultIs30Days_AndRangeOver90DaysIsRejected()
    {
        var finance = Substitute.For<IFinanceReadService>();
        finance
            .ListMovementsAsync(
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<CancellationToken>()
            )
            .Returns([]);
        var handler = new GetFinanceTrendQueryHandler(
            finance,
            BookingSettings.CreateDefault(),
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 5, 20, 0, 0, TimeSpan.Zero))
        );

        var def = await handler.Handle(new GetFinanceTrendQuery(), Ct);
        def.Value.Days.Count.ShouldBe(30);
        def.Value.To.ShouldBe(new DateOnly(2026, 11, 6));

        var tooLong = await handler.Handle(
            new GetFinanceTrendQuery(To: new DateOnly(2026, 11, 6), From: new DateOnly(2026, 8, 7)),
            Ct
        );
        tooLong.IsFailure.ShouldBeTrue();
        new GetFinanceTrendQueryValidator()
            .Validate(new GetFinanceTrendQuery(new DateOnly(2026, 8, 8), new DateOnly(2026, 11, 5)))
            .IsValid.ShouldBeTrue();
        new GetFinanceTrendQueryValidator()
            .Validate(new GetFinanceTrendQuery(new DateOnly(2026, 8, 7), new DateOnly(2026, 11, 5)))
            .IsValid.ShouldBeFalse();
    }

    private static IntegrityFacts CleanFacts() =>
        new(0m, 0, [], 0, [], 0, [], 0, [], 300_000m, 300_000m);
}
