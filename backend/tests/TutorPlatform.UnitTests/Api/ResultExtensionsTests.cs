using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.UnitTests.Api;

public class ResultExtensionsTests
{
    public static TheoryData<string, int> NonValidationErrors =>
        new()
        {
            { nameof(ErrorType.NotFound), StatusCodes.Status404NotFound },
            { nameof(ErrorType.Conflict), StatusCodes.Status409Conflict },
            { nameof(ErrorType.Unauthorized), StatusCodes.Status401Unauthorized },
            { nameof(ErrorType.Forbidden), StatusCodes.Status403Forbidden },
            { nameof(ErrorType.Failure), StatusCodes.Status500InternalServerError },
            { nameof(ErrorType.TooManyRequests), StatusCodes.Status429TooManyRequests },
            { nameof(ErrorType.ServiceUnavailable), StatusCodes.Status503ServiceUnavailable },
        };

    [Theory]
    [MemberData(nameof(NonValidationErrors))]
    public void FailedResult_MapsErrorType_ToStatusCode_WithCodeAndDetail(
        string type,
        int expectedStatus
    )
    {
        var error = Create(Enum.Parse<ErrorType>(type), "some_code", "Mô tả lỗi.");

        var http = Result.Failure(error).ToHttpResult();

        var problem = http.ShouldBeOfType<ProblemHttpResult>();
        problem.StatusCode.ShouldBe(expectedStatus);
        problem.ProblemDetails.Status.ShouldBe(expectedStatus);
        problem.ProblemDetails.Detail.ShouldBe("Mô tả lỗi.");
        problem.ProblemDetails.Extensions["code"].ShouldBe("some_code");
    }

    [Theory]
    [MemberData(nameof(NonValidationErrors))]
    public void FailedGenericResult_MapsErrorType_ToStatusCode(string type, int expectedStatus)
    {
        var error = Create(Enum.Parse<ErrorType>(type), "x", "y");

        var http = Result<int>.Failure(error).ToHttpResult(v => TypedResults.Ok(v));

        http.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(expectedStatus);
    }

    [Fact]
    public void ValidationError_Returns400ValidationProblem_WithErrorsAndCode()
    {
        var error = Error.Validation(
            new Dictionary<string, string[]> { ["email"] = ["Email không hợp lệ."] }
        );

        var http = Result<string>.Failure(error).ToHttpResult();

        var problem = http.ShouldBeOfType<ValidationProblem>();
        problem.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        problem.ProblemDetails.Errors["email"].ShouldBe(["Email không hợp lệ."]);
        problem.ProblemDetails.Detail.ShouldBe(error.Description);
        problem.ProblemDetails.Extensions["code"].ShouldBe(Error.ValidationCode);
    }

    [Fact]
    public void SuccessResult_WithoutCallback_Returns204()
    {
        Result.Success().ToHttpResult().ShouldBeOfType<NoContent>();
    }

    [Fact]
    public void SuccessResult_WithCallback_UsesCallback()
    {
        var http = Result.Success().ToHttpResult(() => TypedResults.Accepted((string?)null));

        http.ShouldBeOfType<Accepted>();
    }

    [Fact]
    public void SuccessGenericResult_WithoutCallback_Returns200WithValue()
    {
        var http = Result<int>.Success(42).ToHttpResult();

        http.ShouldBeOfType<Ok<int>>().Value.ShouldBe(42);
    }

    [Fact]
    public void SuccessGenericResult_WithCallback_PassesValue()
    {
        var http = Result<int>
            .Success(7)
            .ToHttpResult(id => TypedResults.Created($"/api/x/{id}", id));

        http.ShouldBeOfType<Created<int>>().Location.ShouldBe("/api/x/7");
    }

    [Fact]
    public void FailedResult_DoesNotInvokeSuccessCallback()
    {
        var called = false;

        Result<int>
            .Failure(Error.NotFound("a", "b"))
            .ToHttpResult(v =>
            {
                called = true;
                return TypedResults.Ok(v);
            });

        called.ShouldBeFalse();
    }

    [Fact]
    public async Task ErrorWithRetryAfter_WritesRetryAfterHeader_AndProblemBody()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails();
        await using var provider = services.BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Response.Body = new MemoryStream();

        var http = Result
            .Failure(Error.ServiceUnavailable("ai.unavailable", "Tạm nghỉ.", 30))
            .ToHttpResult();
        await http.ExecuteAsync(context);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
        context.Response.Headers.RetryAfter.ToString().ShouldBe("30");
    }

    [Fact]
    public void ErrorWithoutRetryAfter_IsPlainProblemResult()
    {
        var http = Result.Failure(Error.ServiceUnavailable("ai.disabled", "Tắt.")).ToHttpResult();

        http.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(503);
    }

    private static Error Create(ErrorType type, string code, string description) =>
        type switch
        {
            ErrorType.NotFound => Error.NotFound(code, description),
            ErrorType.Conflict => Error.Conflict(code, description),
            ErrorType.Unauthorized => Error.Unauthorized(code, description),
            ErrorType.Forbidden => Error.Forbidden(code, description),
            ErrorType.Failure => Error.Failure(code, description),
            ErrorType.TooManyRequests => Error.TooManyRequests(code, description),
            ErrorType.ServiceUnavailable => Error.ServiceUnavailable(code, description),
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };
}
