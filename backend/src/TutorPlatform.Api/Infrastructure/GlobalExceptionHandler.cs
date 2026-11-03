using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Bắt mọi exception chưa xử lý và trả ProblemDetails. Ngoài Development không bao giờ lộ tên exception,
/// thông điệp hay stack trace — chỉ có <c>traceId</c> để đối chiếu với log.
/// </summary>
public sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        // Client tự huỷ request: không còn ai đọc response, không coi là lỗi máy chủ.
        if (
            exception is OperationCanceledException
            && httpContext.RequestAborted.IsCancellationRequested
        )
        {
            LogRequestAborted(logger, httpContext.Request.Path);
            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        ProblemDetails problem;
        if (exception is BadHttpRequestException badRequest)
        {
            LogBadRequest(logger, httpContext.Request.Path, badRequest.Message);
            problem = new ProblemDetails
            {
                Status = badRequest.StatusCode,
                Detail = "Yêu cầu không hợp lệ (dữ liệu hoặc định dạng gửi lên sai).",
            };
        }
        else
        {
            LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
            problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Detail = "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.",
            };
        }

        if (environment.IsDevelopment())
        {
            problem.Extensions["exception"] = new
            {
                type = exception.GetType().FullName,
                message = exception.Message,
                stackTrace = exception.StackTrace,
            };
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
                Exception = exception,
            }
        );
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Lỗi chưa xử lý tại {Method} {Path}")]
    private static partial void LogUnhandled(
        ILogger logger,
        Exception exception,
        string method,
        PathString path
    );

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Yêu cầu không hợp lệ tại {Path}: {Reason}"
    )]
    private static partial void LogBadRequest(ILogger logger, PathString path, string reason);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Client huỷ yêu cầu {Path}")]
    private static partial void LogRequestAborted(ILogger logger, PathString path);
}
