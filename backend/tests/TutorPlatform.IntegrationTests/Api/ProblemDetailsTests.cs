using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Serilog.Events;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Api;

[Collection(DatabaseTestGroup.Name)]
public class ProblemDetailsTests(ApiFactory factory)
{
    private const string ProblemJson = "application/problem+json";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UnknownRoute_Anonymous_Returns401ProblemDetails()
    {
        // FallbackPolicy áp cả cho route không tồn tại: người chưa đăng nhập không dò được route nào có thật.
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/khong-ton-tai", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
    }

    [Fact]
    public async Task UnknownRoute_Returns404ProblemDetails_WithTraceIdAndInstance()
    {
        using var client = factory.CreateAuthenticatedClient();

        using var response = await client.GetAsync("/khong-ton-tai", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        using var json = await ReadJsonAsync(response);
        json.RootElement.GetProperty("status").GetInt32().ShouldBe(404);
        json.RootElement.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
        json.RootElement.GetProperty("instance").GetString().ShouldBe("/khong-ton-tai");
    }

    [Fact]
    public async Task WrongMethod_Returns405ProblemDetails()
    {
        using var client = factory.CreateAuthenticatedClient();

        using var response = await client.DeleteAsync($"{TestEndpoints.Prefix}/throw", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
    }

    [Fact]
    public async Task UnhandledException_Returns500ProblemDetails_WithoutInternalDetails()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{TestEndpoints.Prefix}/throw", Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        body.ShouldNotContain(TestEndpoints.SecretMessage);
        body.ShouldNotContain(nameof(InvalidOperationException));
        body.ShouldNotContain(" at ");
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("status").GetInt32().ShouldBe(500);
        json.RootElement.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
        json.RootElement.TryGetProperty("exception", out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("throw-concurrency")]
    [InlineData("throw-transient")]
    public async Task UnhandledWriteConflict_Returns409ProblemDetails_Not500(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{TestEndpoints.Prefix}/{path}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        using var json = await ReadJsonAsync(response);
        json.RootElement.GetProperty("code").GetString().ShouldBe("concurrency_conflict");
        json.RootElement.TryGetProperty("exception", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task DomainException_Returns400ProblemDetails_WithDomainCode_LoggedAsWarning()
    {
        factory.Logs.Clear();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{TestEndpoints.Prefix}/throw-domain", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        using var json = await ReadJsonAsync(response);
        json.RootElement.GetProperty("status").GetInt32().ShouldBe(400);
        json.RootElement.GetProperty("code").GetString().ShouldBe(TestEndpoints.DomainErrorCode);
        json.RootElement.GetProperty("detail")
            .GetString()
            .ShouldBe(TestEndpoints.DomainErrorMessage);
        json.RootElement.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
        json.RootElement.TryGetProperty("exception", out _).ShouldBeFalse();

        var handlerLogs = factory
            .Logs.Events.Where(e =>
                e.Properties.TryGetValue("SourceContext", out var source)
                && source.ToString().Contains("GlobalExceptionHandler", StringComparison.Ordinal)
            )
            .ToList();
        handlerLogs.ShouldContain(e => e.Level == LogEventLevel.Warning);
        handlerLogs.ShouldNotContain(e => e.Level >= LogEventLevel.Error);
    }

    [Fact]
    public async Task MalformedJsonBody_Returns400ProblemDetails()
    {
        using var client = factory.CreateClient();
        using var content = new StringContent("{ \"name\": ", Encoding.UTF8);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        using var response = await client.PostAsync($"{TestEndpoints.Prefix}/echo", content, Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        body.ShouldNotContain("JsonException");
        body.ShouldNotContain(" at ");
    }

    [Fact]
    public async Task FailedResult_NotFound_Returns404ProblemDetails_WithCode()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{TestEndpoints.Prefix}/result/not-found", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        using var json = await ReadJsonAsync(response);
        json.RootElement.GetProperty("code").GetString().ShouldBe("tutor_not_found");
        json.RootElement.GetProperty("detail").GetString().ShouldBe("Không tìm thấy gia sư.");
        json.RootElement.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task FailedResult_Validation_Returns400_WithErrors()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{TestEndpoints.Prefix}/result/validation", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        using var json = await ReadJsonAsync(response);
        json.RootElement.GetProperty("code").GetString().ShouldBe("validation_failed");
        json.RootElement.GetProperty("errors")
            .GetProperty("email")[0]
            .GetString()
            .ShouldBe("Email không hợp lệ.");
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
}
