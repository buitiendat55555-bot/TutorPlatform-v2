using TutorPlatform.Application.Admin.Ai;

namespace TutorPlatform.UnitTests.Application.Admin;

public class AiAdminOverviewTests
{
    private static readonly GetAiAdminOverviewQueryValidator Validator = new();

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(30)]
    public void Validator_DaysInRange_Passes(int days) =>
        Validator.Validate(new GetAiAdminOverviewQuery(days)).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(31)]
    public void Validator_DaysOutOfRange_Fails(int days) =>
        Validator.Validate(new GetAiAdminOverviewQuery(days)).IsValid.ShouldBeFalse();

    [Fact]
    public void Percentile_Empty_ReturnsNull() =>
        GetAiAdminOverviewQueryHandler.Percentile([], 0.5).ShouldBeNull();

    [Fact]
    public void Percentile_NearestRank()
    {
        long[] sorted = [100, 200, 300, 400, 500, 600, 700, 800, 900, 1000];

        GetAiAdminOverviewQueryHandler.Percentile(sorted, 0.50).ShouldBe(500);
        GetAiAdminOverviewQueryHandler.Percentile(sorted, 0.95).ShouldBe(1000);
        GetAiAdminOverviewQueryHandler.Percentile([42], 0.95).ShouldBe(42);
    }
}
