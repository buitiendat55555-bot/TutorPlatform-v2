using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using TutorPlatform.Api.Resources;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>Giới hạn tần suất cho nhóm endpoint xác thực (mục <c>RateLimiting:Auth</c>).</summary>
public sealed class AuthRateLimitOptions
{
    public const string SectionName = "RateLimiting:Auth";

    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất cho dữ liệu công khai đọc nặng (tìm kiếm, hồ sơ gia sư — mục <c>RateLimiting:Public</c>): đủ rộng
/// cho người dùng thật, chặn thu thập dữ liệu hàng loạt.
/// </summary>
public sealed class PublicRateLimitOptions
{
    public const string SectionName = "RateLimiting:Public";

    public int PermitLimit { get; set; } = 120;

    public int WindowSeconds { get; set; } = 60;
}

public static class RateLimiting
{
    /// <summary>Policy cho đăng ký/đăng nhập/làm mới/gửi lại mail/xác nhận: fixed window theo IP.</summary>
    public const string AuthPolicy = "auth";

    /// <summary>Policy cho API công khai truy vấn CSDL (tìm/xem gia sư): fixed window theo IP, ngân sách riêng.</summary>
    public const string PublicPolicy = "public";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services
            .AddOptions<AuthRateLimitOptions>()
            .BindConfiguration(AuthRateLimitOptions.SectionName)
            .Validate(o => o.PermitLimit > 0 && o.WindowSeconds > 0, "RateLimiting:Auth phải > 0.")
            .ValidateOnStart();
        services
            .AddOptions<PublicRateLimitOptions>()
            .BindConfiguration(PublicRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:Public phải > 0."
            )
            .ValidateOnStart();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(
                AuthPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<AuthRateLimitOptions>>()
                        .Value;
                    return PerIp(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                PublicPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<PublicRateLimitOptions>>()
                        .Value;
                    return PerIp(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.OnRejected = WriteRejectionAsync;
        });

        return services;
    }

    private static RateLimitPartition<string> PerIp(
        HttpContext httpContext,
        int permitLimit,
        int windowSeconds
    )
    {
        // Sau reverse proxy (Render) cần UseForwardedHeaders để RemoteIpAddress là IP thật (giai đoạn 8).
        // Mỗi policy có tập partition riêng nên ngân sách "auth" và "public" không ảnh hưởng nhau.
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            ip,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueLimit = 0,
            }
        );
    }

    private static async ValueTask WriteRejectionAsync(
        OnRejectedContext context,
        CancellationToken cancellationToken
    )
    {
        var httpContext = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            httpContext.Response.Headers.RetryAfter = (
                (int)Math.Ceiling(retryAfter.TotalSeconds)
            ).ToString(CultureInfo.InvariantCulture);
        }

        var problems = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.WriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Detail = ApiMessages.RateLimited,
                    Extensions = { [ResultExtensions.CodeExtension] = "rate_limited" },
                },
            }
        );
    }
}
