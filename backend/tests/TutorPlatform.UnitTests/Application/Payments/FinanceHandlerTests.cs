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

    private static IntegrityFacts CleanFacts() =>
        new(0m, 0, [], 0, [], 0, [], 0, [], 300_000m, 300_000m);
}
