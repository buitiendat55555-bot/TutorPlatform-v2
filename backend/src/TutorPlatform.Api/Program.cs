using Scalar.AspNetCore;
using Serilog;
using TutorPlatform.Api.Endpoints;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application;
using TutorPlatform.Infrastructure;
using TutorPlatform.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);
builder.Services.AddEndpointGroups(typeof(Program).Assembly);

var app = builder.Build();

// Development/Testing: tự áp dụng migration khi khởi động. Production để false, migrate bằng bước triển khai.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
}

// Thứ tự middleware: lỗi → status code pages → log request → routing → CORS → (xác thực, phân quyền) → endpoint.
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseRouting();
app.UseCors();

// Task 5: app.UseAuthentication(); app.UseAuthorization();

if (app.Environment.IsDevelopmentOrTesting())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapEndpointGroups();

await app.RunAsync();

public partial class Program;
