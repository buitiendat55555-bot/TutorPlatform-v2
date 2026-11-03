using System.Diagnostics;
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

        // Serilog đăng ký qua DI (không đặt Log.Logger tĩnh) để nhiều WebApplicationFactory trong test
        // không đụng nhau ("logger already frozen").
        services.AddSerilog(
            (sp, lc) =>
                lc
                    .ReadFrom.Configuration(configuration)
                    .ReadFrom.Services(sp)
                    .Enrich.FromLogContext()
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

        services.AddApiRateLimiting();

        var origins = configuration.GetSection(CorsOriginsKey).Get<string[]>() ?? [];
        services.AddCors(options =>
            options.AddDefaultPolicy(policy =>
                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()
            )
        );

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

        return services;
    }

    public static bool IsDevelopmentOrTesting(this IHostEnvironment environment) =>
        environment.IsDevelopment() || environment.IsEnvironment(TestingEnvironment);
}
