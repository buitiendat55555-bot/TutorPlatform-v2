using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Events;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Api;

/// <summary>Log request của Serilog phải ghi đúng mã trạng thái thật trả cho client.</summary>
[Collection(DatabaseTestGroup.Name)]
public class RequestLoggingTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MalformedJson_WhenMinimalApiThrows_LoggedAs400_Not500()
    {
        // Development bật ThrowOnBadRequest: lỗi bind ném BadHttpRequestException và GlobalExceptionHandler trả 400.
        // Log request phải ghi 400 (trạng thái thật), không phải 500 (do thấy exception đi qua).
        await using var throwing = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true)
            )
        );
        factory.Logs.Clear();
        using var client = throwing.CreateClient();
        using var content = new StringContent("{ \"name\": ", Encoding.UTF8);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        using var response = await client.PostAsync($"{TestEndpoints.Prefix}/echo", content, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var logged = await WaitForRequestLogAsync($"{TestEndpoints.Prefix}/echo");
        StatusCodeOf(logged).ShouldBe(400);
        logged.Level.ShouldBe(LogEventLevel.Information);
    }

    [Fact]
    public async Task UnhandledException_LoggedAs500()
    {
        factory.Logs.Clear();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{TestEndpoints.Prefix}/throw", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        var logged = await WaitForRequestLogAsync($"{TestEndpoints.Prefix}/throw");
        StatusCodeOf(logged).ShouldBe(500);
        logged.Level.ShouldBe(LogEventLevel.Error);
    }

    [Fact]
    public async Task NotFound_LoggedAs404()
    {
        factory.Logs.Clear();
        using var client = factory.CreateAuthenticatedClient();

        using var response = await client.GetAsync("/khong-ton-tai-log", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        StatusCodeOf(await WaitForRequestLogAsync("/khong-ton-tai-log")).ShouldBe(404);
    }

    private static int StatusCodeOf(LogEvent logEvent) =>
        (int)((ScalarValue)logEvent.Properties["StatusCode"]).Value!;

    /// <summary>Middleware ghi log sau khi response đã gửi xong → chờ ngắn tới khi sự kiện xuất hiện.</summary>
    private async Task<LogEvent> WaitForRequestLogAsync(string path)
    {
        for (var i = 0; i < 50; i++)
        {
            var match = factory.Logs.Events.FirstOrDefault(e =>
                e.Properties.TryGetValue("RequestPath", out var p)
                && p is ScalarValue { Value: string value }
                && value == path
                && e.Properties.ContainsKey("StatusCode")
            );
            if (match is not null)
            {
                return match;
            }

            await Task.Delay(50, Ct);
        }

        throw new InvalidOperationException($"Không thấy log request cho {path}.");
    }
}
