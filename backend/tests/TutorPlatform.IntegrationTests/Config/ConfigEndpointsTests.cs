using System.Net;
using System.Net.Http.Json;
using TutorPlatform.Application.Config;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Config;

public class ConfigEndpointsTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetConfig_Anonymous_ReturnsPolicyConstants()
    {
        using var client = Factory.CreateClient();

        using var response = await client.GetAsync("/api/config", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var config = await response.Content.ReadFromJsonAsync<PublicConfigDto>(Ct);
        config.ShouldNotBeNull();
        config.PaymentTimeoutMinutes.ShouldBe(15);
        config.FreeCancellationHours.ShouldBe(24);
        config.DisputeWindowHours.ShouldBe(24);
        config.ClassroomJoinBeforeMinutes.ShouldBe(15);
        config.ClassroomJoinAfterMinutes.ShouldBe(30);
        config.TimeZone.ShouldBe("Asia/Ho_Chi_Minh");
        config.MinLeadTimeHours.ShouldBe(2);
        config.MaxAdvanceDays.ShouldBe(60);
    }
}
