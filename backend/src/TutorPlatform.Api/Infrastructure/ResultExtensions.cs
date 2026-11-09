using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Chuyển <see cref="Result"/> / <see cref="Result{T}"/> của Application thành <see cref="IResult"/>.
/// Lỗi → ProblemDetails (RFC 9457) với <c>code</c> = <see cref="Error.Code"/>, <c>detail</c> = mô tả tiếng Việt;
/// <c>traceId</c>/<c>instance</c> được thêm bởi <c>CustomizeProblemDetails</c> khi ghi response.
/// </summary>
public static class ResultExtensions
{
    public const string CodeExtension = "code";

    /// <summary>Thành công → 204 No Content.</summary>
    public static IResult ToHttpResult(this Result result) =>
        result.ToHttpResult(static () => TypedResults.NoContent());

    public static IResult ToHttpResult(this Result result, Func<IResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);
        return result.IsSuccess ? onSuccess() : result.Error.ToProblem();
    }

    /// <summary>Thành công → 200 OK kèm giá trị.</summary>
    public static IResult ToHttpResult<T>(this Result<T> result) =>
        result.ToHttpResult(static value => TypedResults.Ok(value));

    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);
        return result.IsSuccess ? onSuccess(result.Value) : result.Error.ToProblem();
    }

    /// <summary>Ánh xạ <see cref="Error"/> sang ProblemDetails theo <see cref="ErrorType"/>.</summary>
    public static IResult ToProblem(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var extensions = new Dictionary<string, object?> { [CodeExtension] = error.Code };

        IResult problem =
            error.Type == ErrorType.Validation
                ? TypedResults.ValidationProblem(
                    error.ValidationErrors ?? new Dictionary<string, string[]>(),
                    detail: error.Description,
                    extensions: extensions
                )
                : TypedResults.Problem(
                    detail: error.Description,
                    statusCode: StatusCodeFor(error.Type),
                    extensions: extensions
                );

        return error.RetryAfterSeconds is { } seconds
            ? new RetryAfterResult(problem, seconds)
            : problem;
    }

    /// <summary>Thêm header <c>Retry-After</c> (giây) vào một kết quả có sẵn.</summary>
    private sealed class RetryAfterResult(IResult inner, int seconds) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.Headers.RetryAfter = seconds.ToString(
                System.Globalization.CultureInfo.InvariantCulture
            );
            return inner.ExecuteAsync(httpContext);
        }
    }

    public static int StatusCodeFor(ErrorType type) =>
        type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            ErrorType.ServiceUnavailable => StatusCodes.Status503ServiceUnavailable,
            ErrorType.BadGateway => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status500InternalServerError,
        };
}
