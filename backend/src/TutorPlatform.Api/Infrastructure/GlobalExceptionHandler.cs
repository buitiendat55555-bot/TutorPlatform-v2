using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TutorPlatform.Api.Resources;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Bắt mọi exception chưa xử lý và trả ProblemDetails. <see cref="DomainException"/> → 400 (<c>code</c> = mã miền,
/// <c>detail</c> = thông điệp), log Warning; xung đột ghi song song (<c>ConcurrencyConflictException</c>,
/// <c>TransientDatabaseConflictException</c>) → 409 <c>concurrency_conflict</c>; lỗi khác → 500. Ngoài Development không bao giờ lộ tên exception,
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
        if (exception is DomainException domain)
        {
            // Vi phạm bất biến miền (chốt chặn cuối sau validator): lỗi dữ liệu của client, không phải sự cố máy chủ.
            // Thông điệp là chuỗi tiếng Việt từ DomainMessages.resx, an toàn để trả cho người dùng.
            LogDomainViolation(logger, httpContext.Request.Path, domain.Code, domain.Message);
            problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = domain.Message,
                Extensions = { [ResultExtensions.CodeExtension] = domain.Code },
            };
        }
        else if (exception is ConcurrencyConflictException or TransientDatabaseConflictException)
        {
            // Lưới an toàn: handler chưa tự dịch xung đột ghi song song (xmin lệch, deadlock/serialization) thì vẫn là
            // 409 để client tải lại/thử lại, không phải 500.
            LogConcurrencyConflict(logger, httpContext.Request.Method, httpContext.Request.Path);
            problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Detail = ApiMessages.ConcurrencyConflict,
                Extensions = { [ResultExtensions.CodeExtension] = "concurrency_conflict" },
            };
        }
        else if (exception is BadHttpRequestException badRequest)
        {
            LogBadRequest(logger, httpContext.Request.Path, badRequest.Message);
            problem = new ProblemDetails
            {
                Status = badRequest.StatusCode,
                Detail = ApiMessages.BadRequest,
            };
        }
        else
        {
            LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
            problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Detail = ApiMessages.UnexpectedError,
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

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Vi phạm quy tắc miền tại {Path}: {DomainCode} - {Reason}"
    )]
    private static partial void LogDomainViolation(
        ILogger logger,
        PathString path,
        string domainCode,
        string reason
    );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Xung đột ghi song song chưa được xử lý tại {Method} {Path} → 409"
    )]
    private static partial void LogConcurrencyConflict(
        ILogger logger,
        string method,
        PathString path
    );

    [LoggerMessage(Level = LogLevel.Debug, Message = "Client huỷ yêu cầu {Path}")]
    private static partial void LogRequestAborted(ILogger logger, PathString path);
}
