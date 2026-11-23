using System.Diagnostics;
using System.Text.Json.Serialization;
using Serilog;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>Đăng ký các dịch vụ xuyên suốt của lớp Api (lỗi, OpenAPI, log, CORS, rate limit, health).</summary>
public static class ApiServiceCollectionExtensions
{
    public const string TestingEnvironment = "Testing";
    public const string CorsOriginsKey = "Cors:AllowedOrigins";

    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        ArgumentNullException.ThrowIfNull(configuration);

        // Serilog đăng ký qua DI, KHÔNG ghi đè Log.Logger tĩnh (preserveStaticLogger): mỗi host có logger riêng, nhiều
        // WebApplicationFactory trong test không đụng nhau. Middleware log request dùng logger này qua
        // UseApiRequestLogging (mặc định nó dùng Log tĩnh).
        services.AddSerilog(
            (sp, lc) =>
                lc
                    .ReadFrom.Configuration(configuration)
                    .ReadFrom.Services(sp)
                    .Enrich.FromLogContext(),
            preserveStaticLogger: true
        );

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = ctx =>
            {
                ctx.ProblemDetails.Instance ??= ctx.HttpContext.Request.Path;
                ctx.ProblemDetails.Extensions["traceId"] =
                    Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier;
            }
        );
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer<OpenApiBearerTransformer>();
            options.AddOperationTransformer<OpenApiSecurityRequirementTransformer>();
        });

        // Enum trong JSON là chuỗi (vd. "Online", "Pending", "Monday") — dễ đọc cho client web/mobile.
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter())
        );

        services.AddApiRateLimiting();

        services.AddRefreshCookie(configuration);

        var origins = configuration.GetSection(CorsOriginsKey).Get<string[]>() ?? [];
        // Cookie refresh token (opt-in, ADR 0017) cần Access-Control-Allow-Credentials. AllowCredentials chỉ đi với danh
        // sách origin cụ thể (WithOrigins; không bao giờ AllowAnyOrigin/"*" — validator của RefreshCookieOptions chặn).
        var allowCredentials = configuration.GetValue<bool>(
            $"{RefreshCookieOptions.SectionName}:Enabled"
        );
        services.AddCors(options =>
            options.AddDefaultPolicy(policy =>
            {
                policy
                    .WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    // Web đọc Retry-After của 429 để tạm ngừng refresh/thử lại (không phải header CORS-safelisted).
                    .WithExposedHeaders("Retry-After");
                if (allowCredentials)
                {
                    policy.AllowCredentials();
                }
            })
        );

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

        return services;
    }

    /// <summary>
    /// Log mỗi request (method, path, status, thời gian) bằng logger Serilog của host này. Đặt NGOÀI CÙNG pipeline
    /// để ghi mã trạng thái thật sau khi exception handler đã xử lý.
    /// </summary>
    public static IApplicationBuilder UseApiRequestLogging(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var logger = app.ApplicationServices.GetRequiredService<Serilog.ILogger>();
        return app.UseSerilogRequestLogging(options => options.Logger = logger);
    }

    public static bool IsDevelopmentOrTesting(this IHostEnvironment environment) =>
        environment.IsDevelopment() || environment.IsEnvironment(TestingEnvironment);
}
